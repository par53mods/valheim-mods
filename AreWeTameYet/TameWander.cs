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
    // With PreferOutdoors, animals outside stay out from under roofs, and animals inside
    // walk out if there's an open way, one at a time so they don't jam the doorway.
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

        // Low enough to meet a fence that a tall animal's body and head are above.
        private const float FenceHeight = 0.5f;

        // Banners hang above low animals, so look for them this far over the head too.
        private const float BannerHeight = 1f;
        private static readonly string[] Banners = { "banner", "curtain", "cloth_hanging" };

        private static readonly int Ground = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
        private static readonly int Pieces = LayerMask.GetMask("piece", "piece_nonsolid");
        private static readonly RaycastHit[] Hits = new RaycastHit[32];

        // How far to look for a way out from under a roof, and how many routes to try each time.
        private const float WayOutRange = 20f;
        private const int WayOutSpots = 24;
        private const int WayOutRoutes = 6;
        private static readonly List<Vector3> Route = new List<Vector3>();

        // Open ground it must cross at the end, so it doesn't stop right outside the door.
        private const float PastTheDoor = 2f;

        // Animals on their way out, and when each should have made it.
        private static readonly Dictionary<BaseAI, float> Leaving = new Dictionary<BaseAI, float>();
        // Ones that didn't make it, and when they may try again.
        private static readonly Dictionary<BaseAI, float> RetryAt = new Dictionary<BaseAI, float>();
        private static readonly List<BaseAI> Done = new List<BaseAI>();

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

            bool preferOutdoors = AreWeTameYetPlugin.PreferOutdoors.Value && !c.InInterior();
            bool indoors = preferOutdoors && UnderRoof(position);
            Vector3 outside;
            float length;
            if (indoors && MayLeave(__instance, position) &&
                FindWayOut(__instance, c, home, center.y - position.y, head.y - position.y, out outside, out length))
            {
                ___m_randomMoveTarget = outside;
                ___m_reachedRandomMoveTarget = false;
                // Long enough to get there before it picks another spot.
                ___m_randomMoveUpdateTimer = Mathf.Max(__instance.m_randomMoveInterval, length / Mathf.Max(c.m_walkSpeed, 0.5f) * 1.5f + 2f);
                Leaving[__instance] = Time.time + ___m_randomMoveUpdateTimer;
                if (Logged.Add("outside " + Utils.GetPrefabName(c.gameObject)))
                    AreWeTameYetPlugin.Log.LogInfo(Utils.GetPrefabName(c.gameObject) + " is under a roof and found a way out, " + length.ToString("0.0") + " m");
                return;
            }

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
                open = StepAhead(center, center.y - position.y, dir, open);
                float walk = (open - clearance) * UnityEngine.Random.Range(0.5f, 1f);
                if (walk < ShortestWalk || walk <= bestWalk) continue;

                Vector3 spot = position + dir * walk;
                if (Utils.DistanceXZ(home, spot) > range && Utils.DistanceXZ(home, spot) > Utils.DistanceXZ(home, position)) continue;

                // Ground under it, so not off a ledge.
                Vector3 above = new Vector3(spot.x, center.y, spot.z);
                float drop = __instance.Raycast(above, Vector3.down, center.y - position.y + DeepestStep, 0f);
                if (drop >= center.y - position.y + DeepestStep) continue;
                spot.y = above.y - drop;
                if (!IsValidPoint(__instance, spot)) continue;
                // Already outside, so stay out.
                if (preferOutdoors && !indoors && UnderRoof(spot)) continue;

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
                    " m short of walls (body radius " + BodyRadius(c).ToString("0.0") + " m)");
        }

        // The game's own roof check, the same one it uses for players.
        private static bool UnderRoof(Vector3 feet)
        {
            return Cover.IsUnderRoof(feet + Vector3.up * 0.5f);
        }

        // False while another animal nearby is on its way out, or for a while after a try that failed.
        private static bool MayLeave(BaseAI ai, Vector3 position)
        {
            // Choosing again while still inside means the last try didn't work.
            if (Leaving.Remove(ai)) RetryAt[ai] = Time.time + UnityEngine.Random.Range(60f, 120f);

            Done.Clear();
            bool wait = false;
            foreach (KeyValuePair<BaseAI, float> other in Leaving)
            {
                if (!other.Key || Time.time > other.Value || !UnderRoof(other.Key.transform.position)) Done.Add(other.Key);
                else if (Utils.DistanceXZ(other.Key.transform.position, position) < WayOutRange) wait = true;
            }
            foreach (BaseAI done in Done) Leaving.Remove(done);

            Done.Clear();
            foreach (KeyValuePair<BaseAI, float> other in RetryAt)
                if (!other.Key || Time.time > other.Value) Done.Add(other.Key);
            foreach (BaseAI done in Done) RetryAt.Remove(done);

            return !wait && !RetryAt.ContainsKey(ai);
        }

        // A spot in the open that it can walk all the way to, without going through banners or up stairs.
        private static bool FindWayOut(BaseAI ai, Character c, Vector3 home, float centerHeight, float headHeight, out Vector3 outside, out float length)
        {
            outside = Vector3.zero;
            length = 0f;
            if (!Pathfinding.instance) return false;

            Vector3 position = c.transform.position;
            // One told to stay keeps to its place.
            Vector3 patrol;
            bool stays = GetPatrolPoint(ai, out patrol);
            int routes = 0;
            for (int i = 0; i < WayOutSpots && routes < WayOutRoutes; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward;
                Vector3 spot = position + dir * UnityEngine.Random.Range(2f, WayOutRange);
                if (stays && Utils.DistanceXZ(home, spot) > ai.m_randomMoveRange) continue;

                // From above, so a roof is hit before the floor under it.
                RaycastHit hit;
                if (!Physics.Raycast(spot + Vector3.up * 10f, Vector3.down, out hit, 20f, Ground)) continue;
                if (hit.point.y > position.y + HighestStep && hit.collider.GetComponentInParent<Piece>()) continue;
                spot = hit.point;
                if (UnderRoof(spot) || !IsValidPoint(ai, spot)) continue;

                routes++;
                Route.Clear();
                if (!Pathfinding.instance.GetPath(position, spot, Route, ai.m_pathAgentType, true, true, false) || Route.Count == 0) continue;
                // The route can end a little way off, so check where it really ends.
                Vector3 end = Route[Route.Count - 1];
                if (Utils.DistanceXZ(end, spot) > 1f || UnderRoof(end)) continue;
                if (!RouteClear(position, centerHeight, headHeight, out length)) continue;
                Vector3 last = end - (Route.Count > 1 ? Route[Route.Count - 2] : position);
                last.y = 0f;
                if (UnderRoof(end - last.normalized * PastTheDoor)) continue;
                float clearance = Clearance(c);
                if (last.sqrMagnitude > 0.0001f &&
                    ai.Raycast(end + Vector3.up * centerHeight, last.normalized, clearance, RayRadius) < clearance) continue;
                outside = end;
                return true;
            }
            return false;
        }

        private static bool RouteClear(Vector3 from, float centerHeight, float headHeight, out float length)
        {
            length = 0f;
            float level = from.y;
            foreach (Vector3 to in Route)
            {
                Vector3 step = to - from;
                float distance = step.magnitude;
                if (distance > 0.05f)
                {
                    Vector3 dir = step / distance;
                    // The game may start the route on the far side of a thin fence, or not know a door has shut.
                    if (BuiltAhead(from + Vector3.up * FenceHeight, dir, distance) ||
                        BuiltAhead(from + Vector3.up * centerHeight, dir, distance) ||
                        BuiltAhead(from + Vector3.up * headHeight, dir, distance)) return false;
                    if (BannerAhead(from + Vector3.up * centerHeight, dir, distance) < distance ||
                        BannerAhead(from + Vector3.up * headHeight, dir, distance) < distance ||
                        BannerAhead(from + Vector3.up * (headHeight + BannerHeight), dir, distance) < distance) return false;
                    for (float d = 0f; d < distance; d += GroundStep)
                    {
                        RaycastHit hit;
                        if (Physics.Raycast(from + dir * d + Vector3.up * centerHeight, Vector3.down, out hit, centerHeight + DeepestStep, Ground) &&
                            hit.point.y > level + HighestStep && hit.collider.GetComponentInParent<Piece>()) return false;
                    }
                    length += distance;
                }
                from = to;
            }
            return true;
        }

        private static bool BuiltAhead(Vector3 from, Vector3 dir, float distance)
        {
            int count = Physics.SphereCastNonAlloc(from, RayRadius, dir, Hits, distance, Ground, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (Hits[i].collider.GetComponentInParent<Piece>()) return true;
            return false;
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

        // Distance to a low fence or where something built leads up, or open. Hills and steps down are fine.
        private static float StepAhead(Vector3 center, float centerHeight, Vector3 dir, float open)
        {
            RaycastHit hit;
            float down = centerHeight + DeepestStep;
            if (!Physics.Raycast(center, Vector3.down, out hit, down, Ground)) return open;
            float level = hit.point.y;
            Vector3 low = hit.point + Vector3.up * FenceHeight;
            for (float d = GroundStep; d < open; d += GroundStep)
            {
                if (!Physics.Raycast(center + dir * d, Vector3.down, out hit, down, Ground)) return open;
                if (hit.point.y > level + HighestStep && hit.collider.GetComponentInParent<Piece>()) return d;
                // Follows the ground, so it meets fences on slopes too.
                Vector3 next = hit.point + Vector3.up * FenceHeight;
                Vector3 step = next - low;
                if (BuiltAhead(low, step.normalized, step.magnitude)) return d - GroundStep;
                low = next;
            }
            return open;
        }

        // Character.GetRadius comes out about 1.7 times too big for animals.
        private static float BodyRadius(Character c)
        {
            CapsuleCollider body = c.GetComponent<CapsuleCollider>();
            if (!body) return c.GetRadius();
            Vector3 scale = c.transform.lossyScale;
            return body.radius * Mathf.Max(scale.x, scale.z);
        }

        // How far the head reaches past the middle of the body.
        private static float Clearance(Character c)
        {
            float reach = BodyRadius(c);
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
