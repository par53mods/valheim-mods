using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

[assembly: AssemblyTitle("AreWeTameYet")]
[assembly: AssemblyVersion("0.1.2.0")]

namespace AreWeTameYet
{
    public enum DisplayMode { Percent, TimeLeft, Both }

    [BepInPlugin(Guid, "AreWeTameYet", "0.1.2")]
    public class AreWeTameYetPlugin : BaseUnityPlugin
    {
        public const string Guid = "com.parallel53.arewetameyet";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> ModEnabled;
        internal static ConfigEntry<DisplayMode> Display;
        internal static ConfigEntry<bool> ShowGrowth;
        internal static ConfigEntry<bool> ShowBreeding;
        internal static ConfigEntry<float> MaxDistance;
        internal static ConfigEntry<bool> AvoidWalls;
        internal static ConfigEntry<bool> PreferOutdoors;

        private void Awake()
        {
            Log = Logger;
            ModEnabled = Config.Bind("General", "Enabled", true,
                "Show progress on the name plate of creatures being tamed or growing up.");
            Display = Config.Bind("General", "Display", DisplayMode.Percent,
                "Percent: Wolf (45%). TimeLeft: Wolf (16:30). Both: Wolf (45% 16:30). " +
                "Time allows for taming buffs on nearby players, and stands still while the creature is hungry or alerted.");
            ShowGrowth = Config.Bind("General", "ShowGrowth", true,
                "Also show how far along young animals are to full grown.");
            ShowBreeding = Config.Bind("General", "ShowBreeding", true,
                "Also show breeding on tame animals. Wolf [1/3]: hearts so far, out of the number needed. Wolf [45%]: how far along the pregnancy is, or the time left, as set by Display.");
            MaxDistance = Config.Bind("General", "MaxDistance", 200f,
                new ConfigDescription("How far away, in metres, the name plate of a creature being tamed, growing up or breeding can be seen. " +
                    "The game only loads creatures in the zones around you, so very high values gain nothing.",
                    new AcceptableValueRange<float>(10f, 500f)));

            AvoidWalls = Config.Bind("Behaviour", "AvoidWalls", true,
                "Tame animals wander to spots inside their pen, instead of pushing their heads through fences and walls. Banners count as walls, and they don't wander up stairs.");
            PreferOutdoors = Config.Bind("Behaviour", "PreferOutdoors", true,
                "Tame animals prefer to be outside. Outside, they don't wander in under a roof. Inside, they walk out one at a time if there's an open way. Needs AvoidWalls.");

            new Harmony(Guid).PatchAll(typeof(AreWeTameYetPlugin).Assembly);
        }
    }

    internal static class Taming
    {
        private static readonly Func<Tameable, float> RemainingTime =
            AccessTools.MethodDelegate<Func<Tameable, float>>(AccessTools.Method(typeof(Tameable), "GetRemainingTime"));

        private static readonly List<Player> Nearby = new List<Player>();

        // Untamed, and either has progress already or has been fed.
        internal static bool InProgress(Character c, out Tameable tameable, out float remaining)
        {
            tameable = null;
            remaining = 0f;
            if (!c || c.IsPlayer() || c.IsTamed()) return false;
            tameable = c.GetComponent<Tameable>();
            if (!tameable || tameable.m_tamingTime <= 0f) return false;
            remaining = RemainingTime(tameable);
            if (remaining <= 0f) return false;
            return remaining < tameable.m_tamingTime || !tameable.IsHungry();
        }

        // Young animals grow on world time, from the moment they were born.
        internal static bool Growing(Character c, out Growup young, out float remaining)
        {
            young = null;
            remaining = 0f;
            if (!AreWeTameYetPlugin.ShowGrowth.Value || !c || c.IsPlayer()) return false;
            young = c.GetComponent<Growup>();
            if (!young || young.m_growTime <= 0f) return false;
            BaseAI ai = c.GetBaseAI();
            if (!ai) return false;
            remaining = Mathf.Clamp(young.m_growTime - (float)ai.GetTimeSinceSpawned().TotalSeconds, 0f, young.m_growTime);
            return true;
        }

        // Hearts build up first, one at a time. With enough of them it's pregnant, and that runs on world time.
        internal static bool Breeding(Character c, out Procreation parent, out int hearts, out float remaining)
        {
            parent = null;
            hearts = 0;
            remaining = 0f;
            if (!AreWeTameYetPlugin.ShowBreeding.Value || !c || c.IsPlayer() || !c.IsTamed()) return false;
            parent = c.GetComponent<Procreation>();
            ZNetView view = c.GetComponent<ZNetView>();
            if (!parent || !view || !view.IsValid() || !ZNet.instance) return false;
            long since = view.GetZDO().GetLong(ZDOVars.s_pregnant, 0L);
            if (since == 0L)
            {
                hearts = view.GetZDO().GetInt(ZDOVars.s_lovePoints, 0);
                return hearts > 0;
            }
            if (parent.m_pregnancyDuration <= 0f) return false;
            float passed = (float)(ZNet.instance.GetTime() - new DateTime(since)).TotalSeconds;
            remaining = Mathf.Clamp(parent.m_pregnancyDuration - passed, 0f, parent.m_pregnancyDuration);
            return true;
        }

        internal static bool HasProgress(Character c)
        {
            Growup g;
            Tameable t;
            Procreation p;
            int hearts;
            float remaining;
            return Growing(c, out g, out remaining) || InProgress(c, out t, out remaining) || Breeding(c, out p, out hearts, out remaining);
        }

        // Called from EnemyHud.UpdateHuds in place of Character.GetHoverName.
        public static string PlateName(Character c)
        {
            string name = c.GetHoverName();
            if (!AreWeTameYetPlugin.ModEnabled.Value) return name;

            Growup g;
            Tameable t;
            float remaining;
            if (Growing(c, out g, out remaining))
                return name + " (" + Progress(remaining, g.m_growTime, 1f) + ")";
            if (InProgress(c, out t, out remaining))
                return name + " (" + Progress(remaining, t.m_tamingTime, Speed(t)) + ")";
            Procreation p;
            int hearts;
            if (Breeding(c, out p, out hearts, out remaining))
                return name + " [" + (hearts > 0 ? hearts + "/" + p.m_requiredLovePoints : Progress(remaining, p.m_pregnancyDuration, 1f)) + "]";
            return name;
        }

        private static string Progress(float remaining, float total, float speed)
        {
            // Same rounding as the game's own hover text.
            int percent = (int)((1f - Mathf.Clamp01(remaining / total)) * 100f);
            int s = Mathf.CeilToInt(remaining / Mathf.Max(speed, 0.01f));
            string clock = (s / 60) + ":" + (s % 60).ToString("00");
            switch (AreWeTameYetPlugin.Display.Value)
            {
                case DisplayMode.TimeLeft: return clock;
                case DisplayMode.Both: return percent + "% " + clock;
                default: return percent + "%";
            }
        }

        // Mirrors Tameable.DecreaseRemainingTime: every buffed player in range multiplies the speed.
        private static float Speed(Tameable t)
        {
            float speed = 1f;
            Nearby.Clear();
            Player.GetPlayersInRange(t.transform.position, t.m_tamingSpeedMultiplierRange, Nearby);
            foreach (Player p in Nearby)
                if (p.GetSEMan().HaveStatusAttribute(StatusEffect.StatusAttribute.TamingBoost))
                    speed *= t.m_tamingBoostMultiplier;
            Nearby.Clear();
            return speed;
        }
    }

    [HarmonyPatch(typeof(EnemyHud), "UpdateHuds")]
    internal static class PlateNamePatch
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code)
        {
            MethodInfo from = AccessTools.Method(typeof(Character), "GetHoverName");
            MethodInfo to = AccessTools.Method(typeof(Taming), "PlateName");
            int hits = 0;
            foreach (CodeInstruction i in code)
            {
                if (i.Calls(from))
                {
                    i.opcode = OpCodes.Call;
                    i.operand = to;
                    hits++;
                }
                yield return i;
            }
            if (hits == 0)
                AreWeTameYetPlugin.Log.LogError("Name plate code not found; this Valheim version needs a mod update.");
        }
    }

    // Keep plates alive past the vanilla distance, for creatures with progress to show only.
    [HarmonyPatch(typeof(EnemyHud), "TestShow")]
    internal static class PlateDistancePatch
    {
        private static void Postfix(Character c, Vector3 ___m_refPoint, ref bool __result)
        {
            if (__result || !AreWeTameYetPlugin.ModEnabled.Value) return;
            float max = AreWeTameYetPlugin.MaxDistance.Value;
            if ((c.transform.position - ___m_refPoint).sqrMagnitude >= max * max) return;
            __result = Taming.HasProgress(c);
        }
    }

    // Vanilla looks 50 m along the crosshair. Look further, for creatures with progress to show only.
    [HarmonyPatch(typeof(Player), "FindHoverObject")]
    internal static class AimDistancePatch
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[64];

        private static void Postfix(Player __instance, int ___m_interactMask, ref Character hoverCreature)
        {
            if (hoverCreature || !AreWeTameYetPlugin.ModEnabled.Value || !GameCamera.instance) return;

            Transform cam = GameCamera.instance.transform;
            int count = Physics.RaycastNonAlloc(cam.position, cam.forward, Hits,
                AreWeTameYetPlugin.MaxDistance.Value, ___m_interactMask);

            // Nearest thing under the crosshair that isn't the player.
            Character found = null;
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (Hits[i].distance >= best) continue;
                Collider col = Hits[i].collider;
                Rigidbody body = col.attachedRigidbody;
                if (body && body.gameObject == __instance.gameObject) continue;
                best = Hits[i].distance;
                found = body ? body.GetComponent<Character>() : col.GetComponent<Character>();
            }

            if (!found || !Taming.HasProgress(found)) return;
            // Like vanilla, a sleeping creature shows no name plate.
            BaseAI ai = found.GetBaseAI();
            if (ai && ai.IsSleeping()) return;
            if (ParticleMist.IsMistBlocked(__instance.GetCenterPoint(), found.GetCenterPoint())) return;
            hoverCreature = found;
        }
    }
}
