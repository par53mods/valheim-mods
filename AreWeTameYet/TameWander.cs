using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AreWeTameYet
{
    // A tame animal with nothing to do walks to a random spot, and the game doesn't
    // check for walls when it picks one. If the spot is outside the pen, the animal
    // gets as close as it can and stands there with its head through the fence.
    // This picks a spot it can walk straight to, stopping short of anything solid.
    // Hanging banners count as walls, though the game lets animals through them, and
    // so do stairs, ramps and other built steps up.
    // Only idle wandering changes: following, eating, fighting and fleeing are the game's own.
    [HarmonyPatch(typeof(BaseAI), "IdleMovement")]
    internal static class TameWander
    {
        private const int Tries = 12;

        // Less than this isn't worth walking; the game counts half a metre as arrived.
        private const float ShortestWalk = 0.8f;

        // Room for the snout, past the eyes.
        private const float Snout = 0.5f;
        private const float RayRadius = 0.1f;
        private const float DeepestStep = 3f;

        // How often to check the ground ahead, and how far built ground may rise.
        private const float GroundStep = 0.4f;
        private const float HighestStep = 0.3f;

        // Banners hang above low animals, so look for them this far over the head too.
        private const float BannerHeight = 1f;
        private static readonly string[] Banners = { "banner", "curtain", "cloth_hanging" };

        private static readonly int Ground = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
        private static readonly int Pieces = LayerMask.GetMask("piece", "piece_nonsolid");
        private static readonly RaycastHit[] Hits = new RaycastHit[32];

        private delegate bool PatrolPoint(BaseAI ai, out Vector3 point);

        private static readonly PatrolPoint GetPatrolPoint =
            AccessTools.MethodDelegate<PatrolPoint>(AccessTools.Method(typeof(BaseAI), "GetPatrolPoint"));
        private static readonly Func<BaseAI, Vector3, bool> IsValidPoint =
            AccessTools.MethodDelegate<Func<BaseAI, Vector3, bool>>(AccessTools.Method(typeof(BaseAI), "IsValidRandomMovePoint"));

        private static readonly HashSet<string> Logged = new HashSet<string>();

        private static void Prefix(BaseAI __instance, Character ___m_character, ref Vector3 ___m_randomMoveTarget,
            ref float ___m_randomMoveUpdateTimer, ref bool ___m_reachedRandomMoveTarget)
        {
            // Above zero, it's still busy with the last spot.
            if (___m_randomMoveUpdateTimer > 0f || !AreWeTameYetPlugin.ModEnabled.Value || !AreWeTameYetPlugin.AvoidWalls.Value) return;
            Character c = ___m_character;
            if (!c || !c.IsTamed() || c.IsFlying() || c.IsSwimming() || __instance.IsAlerted()) return;

            // Told to stay somewhere, it wanders around that place. Too far away, the game walks it back.
            float range = __instance.m_randomMoveRange;
            Vector3 position = c.transform.position;
            Vector3 home;
            if (!GetPatrolPoint(__instance, out home)) home = position;
            if (Utils.DistanceXZ(home, position) > range * 2f) return;

            Vector3 center = c.GetCenterPoint();
            Vector3 head = new Vector3(center.x, c.m_eye ? Mathf.Max(c.m_eye.position.y, center.y) : center.y, center.z);
            float clearance = Clearance(c);

            Vector3 best = position;
            float bestWalk = 0f;
            for (int i = 0; i < Tries; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward;
                float reach = range + clearance;
                float open = Mathf.Min(__instance.Raycast(center, dir, reach, RayRadius), __instance.Raycast(head, dir, reach, RayRadius));
                if (open - clearance < ShortestWalk) continue;
                open = BannerAhead(center, dir, open);
                open = BannerAhead(head, dir, open);
                open = BannerAhead(head + Vector3.up * BannerHeight, dir, open);
                open = StepAhead(center, dir, open);
                float walk = (open - clearance) * UnityEngine.Random.Range(0.5f, 1f);
                if (walk < ShortestWalk || walk <= bestWalk) continue;

                Vector3 spot = position + dir * walk;
                if (Utils.DistanceXZ(home, spot) > range && Utils.DistanceXZ(home, spot) > Utils.DistanceXZ(home, position)) continue;

                // Ground under it, so not off a ledge.
                Vector3 above = new Vector3(spot.x, center.y, spot.z);
                float drop = __instance.Raycast(above, Vector3.down, DeepestStep, 0f);
                if (drop >= DeepestStep) continue;
                spot.y = above.y - drop;
                if (!IsValidPoint(__instance, spot)) continue;

                best = spot;
                bestWalk = walk;
                // A decent stroll will do; otherwise keep looking for more room.
                if (walk >= range * 0.4f) break;
            }

            // With no room anywhere, it stays put until next time.
            ___m_randomMoveTarget = best;
            ___m_reachedRandomMoveTarget = bestWalk <= 0f;
            ___m_randomMoveUpdateTimer = Mathf.Max(1f, UnityEngine.Random.Range(__instance.m_randomMoveInterval, __instance.m_randomMoveInterval * 1.5f));

            string name = Utils.GetPrefabName(c.gameObject);
            if (Logged.Add(name))
                AreWeTameYetPlugin.Log.LogInfo(name + " wanders up to " + range.ToString("0.0") + " m and stops " + clearance.ToString("0.0") +
                    " m short of walls (body radius " + c.GetRadius().ToString("0.0") + " m)");
        }

        // Distance to the first hanging banner, or open if there's none before that.
        private static float BannerAhead(Vector3 from, Vector3 dir, float open)
        {
            int count = Physics.SphereCastNonAlloc(from, RayRadius, dir, Hits, open, Pieces, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                // Zero means it's already standing in it, so let it walk out.
                if (Hits[i].distance <= 0f || Hits[i].distance >= open) continue;
                Piece piece = Hits[i].collider.GetComponentInParent<Piece>();
                if (piece && IsBanner(piece.name)) open = Hits[i].distance;
            }
            return open;
        }

        private static bool IsBanner(string name)
        {
            foreach (string banner in Banners)
                if (name.IndexOf(banner, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        // Distance to where something built leads up, or open. Hills and steps down are fine.
        private static float StepAhead(Vector3 center, Vector3 dir, float open)
        {
            RaycastHit hit;
            if (!Physics.Raycast(center, Vector3.down, out hit, DeepestStep, Ground)) return open;
            float level = hit.point.y;
            for (float d = GroundStep; d < open; d += GroundStep)
            {
                if (!Physics.Raycast(center + dir * d, Vector3.down, out hit, DeepestStep, Ground)) return open;
                if (hit.point.y > level + HighestStep && hit.collider.GetComponentInParent<Piece>()) return d;
            }
            return open;
        }

        // How far the head reaches past the middle of the body.
        private static float Clearance(Character c)
        {
            float reach = c.GetRadius();
            if (c.m_eye)
            {
                Vector3 eye = c.m_eye.position - c.transform.position;
                eye.y = 0f;
                reach = Mathf.Max(reach, eye.magnitude);
            }
            return reach + Snout * Mathf.Clamp(c.transform.localScale.y, 0.3f, 1.5f);
        }
    }
}
