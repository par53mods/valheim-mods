using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace PincessBride
{
    // Pins the few things worth finding again: dungeons, your portals, world
    // chests and a short list of resources. Pins are not saved into the game's
    // map data. The mod keeps its own record per world and character, in
    // BepInEx/config/PincessBride, and draws pins from it each time a world loads.
    [BepInPlugin("com.parallel53.pincessbride", "PincessBride", "0.1.2")]
    public class PincessBridePlugin : BaseUnityPlugin
    {
        internal static BepInEx.Logging.ManualLogSource Log;
        internal static PincessBridePlugin Instance;

        internal static ConfigEntry<float> Radius;
        internal static ConfigEntry<Color> VisitedColor;
        internal static readonly Dictionary<Kind, ConfigEntry<Color>> Colors = new Dictionary<Kind, ConfigEntry<Color>>();
        internal static ConfigEntry<bool> ChestsInsideDungeons;
        internal static ConfigEntry<bool> BuriedChests;
        internal static ConfigEntry<bool> SilverNeedsWishbone;
        internal static readonly Dictionary<Kind, ConfigEntry<bool>> Switches = new Dictionary<Kind, ConfigEntry<bool>>();

        private void Awake()
        {
            Log = Logger;
            Instance = this;
            Radius = Config.Bind("General", "Radius", 60f, new ConfigDescription(
                "How close, in metres, you need to come to something before it gets a pin. Past about 100 m the game may not have it loaded yet.",
                new AcceptableValueRange<float>(10f, 150f)));
            VisitedColor = Config.Bind("Colors", "VisitedDungeon", new Color(0.5f, 0.5f, 0.5f, 1f),
                "Colour of a dungeon you have been inside since it last reset.");
            ChestsInsideDungeons = Config.Bind("General", "ChestsInsideDungeons", false,
                "Also pin chests inside dungeons. Off by default, since the dungeon already has a pin.");
            BuriedChests = Config.Bind("General", "BuriedChests", false,
                "Also pin buried chests. Off by default.");
            SilverNeedsWishbone = Config.Bind("General", "SilverNeedsWishbone", true,
                "Only pin a silver vein when you have the Wishbone equipped and it reacts to that vein, or when you hit one yourself. Silver already on your map stays there.");

            Bind(Kind.Dungeon, "Dungeons", "Dungeon and cave entrances: burial chambers, troll caves, sunken crypts, frost caves, infested mines and the rest.");
            Bind(Kind.Portal, "Portals", "Portals you built, named with their tag. A pin goes when its portal does.");
            Bind(Kind.Chest, "Chests", "Chests the world placed. A pin goes once the chest is empty.");
            Bind(Kind.Copper, "Copper", "Copper deposits.");
            Bind(Kind.Silver, "Silver", "Silver veins.");
            Bind(Kind.Flametal, "Flametal", "Flametal ore.");
            Bind(Kind.FireHole, "SurtlingFireHoles", "Swamp fire holes that spawn surtlings.");
            Bind(Kind.TarPit, "TarPits", "Tar pits.");
            Bind(Kind.Leviathan, "Leviathans", "Leviathans, mined for chitin.");
            Bind(Kind.GiantSkull, "GiantSkulls", "Giant skulls in the Mistlands.");
            Bind(Kind.MysteriousRock, "MysteriousRocks", "Mysterious rocks you can pick up and turn into a pet rock. A pin goes once it is picked up.");
            Bind(Kind.Vegvisir, "Vegvisirs", "Vegvisirs, the runestones that show you where a boss is. Named with the boss. Includes ones inside dungeons.");
            Bind(Kind.Boat, "Boats", "Where you left each boat you have been aboard. The pin is hidden while you are on the boat, and goes when the boat is destroyed.");

            Paint(Kind.Dungeon, "Dungeon", 1f, 1f, 1f);
            Paint(Kind.Portal, "Portal", 0.45f, 0.85f, 1f);
            Paint(Kind.Chest, "Chest", 1f, 0.8f, 0.3f);
            Paint(Kind.Copper, "Copper", 0.85f, 0.5f, 0.3f);
            Paint(Kind.Silver, "Silver", 0.82f, 0.88f, 1f);
            Paint(Kind.Flametal, "Flametal", 1f, 0.88f, 0.35f);
            Paint(Kind.FireHole, "SurtlingFireHole", 1f, 0.3f, 0.25f);
            Paint(Kind.TarPit, "TarPit", 0.75f, 0.55f, 0.95f);
            Paint(Kind.Leviathan, "Leviathan", 0.45f, 0.95f, 0.75f);
            Paint(Kind.GiantSkull, "GiantSkull", 1f, 0.72f, 0.82f);
            Paint(Kind.MysteriousRock, "MysteriousRock", 0.7f, 1f, 0.35f);
            Paint(Kind.Vegvisir, "Vegvisir", 1f, 0.35f, 0.85f);
            Paint(Kind.Boat, "Boat", 0.4f, 0.6f, 1f);

            Config.SettingChanged += (s, e) => Pins.SettingsChanged();
            new Harmony("com.parallel53.pincessbride").PatchAll(typeof(Patches));
        }

        private void Paint(Kind kind, string key, float r, float g, float b)
        {
            string what = kind == Kind.Dungeon ? "a dungeon you have not been inside, or one that has reset" : key + " pins";
            Colors[kind] = Config.Bind("Colors", key, new Color(r, g, b, 1f), "Colour of " + what + ".");
        }

        private void Bind(Kind kind, string key, string text)
        {
            Switches[kind] = Config.Bind("Pins", key, true, text);
        }

        private void Update()
        {
            Pins.Tick();
        }

        private void OnApplicationQuit()
        {
            Pins.Save();
        }

        internal static bool On(Kind kind)
        {
            ConfigEntry<bool> entry;
            return Switches.TryGetValue(kind, out entry) && entry.Value;
        }
    }

    internal enum Kind { Dungeon, Portal, Chest, Copper, Silver, Flametal, FireHole, TarPit, Leviathan, GiantSkull, MysteriousRock, Vegvisir, Boat }

    internal class Record
    {
        public string Key;
        public Kind Kind;
        public Vector3 Pos;
        public string Name;
        public int Biome;
        public int VisitDay = -1;
        public bool Dismissed;
        public int Missing;
        public int EmptyScans;
        public Minimap.PinData Pin;
        public string PinName;
        public ZDOID Boat;    // which boat this is, known once it has loaded
        public bool Aboard;   // you are on it, so its pin is hidden
        public int Ashore;    // scans since you were last on it
    }

    internal static class Patches
    {
        [HarmonyPatch(typeof(Minimap), "UpdatePins")]
        [HarmonyPostfix]
        private static void UpdatePinsPostfix()
        {
            Pins.Recolour();
        }

        // These run on the game of whoever swings, before the hit is dealt:
        // the first hit swaps a buried vein for one that breaks apart.
        [HarmonyPatch(typeof(Destructible), "Damage")]
        [HarmonyPrefix]
        private static void VeinHitPrefix(Destructible __instance, HitData hit)
        {
            Pins.Hit(__instance, hit);
        }

        [HarmonyPatch(typeof(MineRock5), "Damage")]
        [HarmonyPrefix]
        private static void BrokenVeinHitPrefix(MineRock5 __instance, HitData hit)
        {
            Pins.Hit(__instance, hit);
        }

        // A pin you delete on the map stays deleted.
        [HarmonyPatch(typeof(Minimap), "RemovePin", new[] { typeof(Minimap.PinData) })]
        [HarmonyPrefix]
        private static void RemovePinPrefix(Minimap.PinData pin)
        {
            Pins.PinRemoved(pin);
        }
    }

    internal static class Pins
    {
        private const float ScanInterval = 1f;
        private const float PortalInterval = 3f;
        private const float VegvisirInterval = 5f;

        private static readonly AccessTools.FieldRef<ZNetScene, Dictionary<ZDO, ZNetView>> SceneInstances =
            AccessTools.FieldRefAccess<ZNetScene, Dictionary<ZDO, ZNetView>>("m_instances");
        private static readonly AccessTools.FieldRef<List<Location>> AllLocations =
            AccessTools.StaticFieldRefAccess<List<Location>>(AccessTools.Field(typeof(Location), "s_allLocations"));
        private static readonly AccessTools.FieldRef<Minimap, List<Minimap.PinData>> MapPins =
            AccessTools.FieldRefAccess<Minimap, List<Minimap.PinData>>("m_pins");

        private static readonly Dictionary<string, Record> records = new Dictionary<string, Record>();
        private static readonly Dictionary<Minimap.PinData, Record> byPin = new Dictionary<Minimap.PinData, Record>();
        private static readonly Dictionary<int, Kind> kindByPrefab = new Dictionary<int, Kind>();
        private static readonly HashSet<int> portalPrefabs = new HashSet<int>();
            private static readonly Dictionary<Kind, Sprite> icons = new Dictionary<Kind, Sprite>();
        private static readonly List<ZDO> zdoBuffer = new List<ZDO>();

        private static Minimap boundMinimap;
        private static string session;
        private static string dataKey;
        private static Player boundPlayer;
        private static bool dirty;
        private static bool removingOurs;
        private static bool settingsChanged;
        private static int boatCount;
        private static float nextScan, nextPortals, nextVegvisirs, nextBoats, nextRossRead;

        private static bool rossRespawn;
        private static int rossDays;

        internal static void SettingsChanged()
        {
            settingsChanged = true;
        }

        internal static void Tick()
        {
            Player player = Player.m_localPlayer;
            if (player == null || Minimap.instance == null || ZNet.instance == null || ZNetScene.instance == null ||
                ZoneSystem.instance == null || ZDOMan.instance == null || EnvMan.instance == null || Game.instance == null)
            {
                return;
            }

            string key = ZNet.instance.GetWorldName() + "_" + Game.instance.GetPlayerProfile().GetPlayerID();
            if (Minimap.instance != boundMinimap || key != session)
            {
                Save();
                Begin(key, player);
            }
            if (player != boundPlayer)
            {
                // A new body after dying: hand it the list.
                boundPlayer = player;
                dirty = true;
            }

            float now = Time.time;
            if (now >= nextRossRead)
            {
                nextRossRead = now + 30f;
                ReadRossQoL();
            }
            if (now >= nextScan)
            {
                nextScan = now + ScanInterval;
                try
                {
                    Scan(player);
                }
                catch (Exception e)
                {
                    PincessBridePlugin.Log.LogError("Scan failed: " + e);
                }
            }
            if (now >= nextBoats)
            {
                nextBoats = now + ScanInterval;
                try
                {
                    ScanBoats();
                }
                catch (Exception e)
                {
                    PincessBridePlugin.Log.LogError("Boat scan failed: " + e);
                }
            }
            if (now >= nextPortals)
            {
                nextPortals = now + PortalInterval;
                try
                {
                    ScanPortals(player);
                }
                catch (Exception e)
                {
                    PincessBridePlugin.Log.LogError("Portal scan failed: " + e);
                }
            }
            if (now >= nextVegvisirs)
            {
                nextVegvisirs = now + VegvisirInterval;
                try
                {
                    ScanVegvisirs(player);
                }
                catch (Exception e)
                {
                    PincessBridePlugin.Log.LogError("Vegvisir scan failed: " + e);
                }
            }
            if (settingsChanged)
            {
                settingsChanged = false;
                foreach (Record r in records.Values)
                {
                    Refresh(r);
                }
            }
            if (dirty)
            {
                Save();
            }
        }

        // ---- Session ----

        private static void Begin(string key, Player player)
        {
            boundMinimap = Minimap.instance;
            boundPlayer = player;
            session = key;
            dataKey = "PincessBride." + ZNet.instance.GetWorldName();
            records.Clear();
            byPin.Clear();
            BuildPrefabKinds();
            BuildIcons();
            dirty = false;

            string saved;
            if (player.m_customData.TryGetValue(dataKey, out saved))
            {
                foreach (Saved p in Store.Decode(saved))
                {
                    Restore(p);
                }
            }
            ImportFile(key);
            foreach (Record r in records.Values)
            {
                Refresh(r);
            }
            PincessBridePlugin.Log.LogInfo("Loaded " + records.Count + " pins for this world from your character");
        }

        private static readonly string[] dungeonNames =
        {
            "Burial Chamber", "Troll Cave", "Sunken Crypt", "Frost Cave", "Infested Mine",
            "Queen's Lair", "Putrid Hole", "Smouldering Tomb", "Howling Cavern", "Dungeon",
        };

        // How to tell which boss a Vegvisir is for, from the names of the stone
        // and of the location it shows, and what to call it.
        // Saved by position in this list, so only add to the end.
        private static readonly string[][] bossWords =
        {
            new string[0], new[] { "eikthyr" }, new[] { "gdking" }, new[] { "bonemass" }, new[] { "dragonqueen" },
            new[] { "goblinking" }, new[] { "seekerqueen", "dvergrboss" }, new[] { "fader" }, new[] { "dnboss", "frozenking" },
        };
        private static readonly string[] bossNames =
        {
            "Vegvisir", "Eikthyr Vegvisir", "Elder Vegvisir", "Bonemass Vegvisir", "Moder Vegvisir",
            "Yagluth Vegvisir", "Queen Vegvisir", "Fader Vegvisir", "Frozen King Vegvisir",
        };

        // The game's own boats, by the names of their prefabs, and what to call
        // them. Any other boat uses the name the game gives it.
        // Saved by position in this list, so only add to the end.
        private static readonly string[] boatPrefabs = { "", "raft", "karve", "vikingship", "vikingship_ashlands" };
        private static readonly string[] boatNames = { "Boat", "Raft", "Karve", "Longship", "Drakkar" };

        private static void Restore(Saved p)
        {
            Vector3 pos = new Vector3(p.X, p.Y, p.Z);
            Record r = new Record { Kind = p.Kind, Pos = pos, VisitDay = p.Visit, Dismissed = p.Dismissed };
            switch (p.Kind)
            {
                case Kind.Dungeon:
                    r.Name = dungeonNames[Math.Max(0, Math.Min(dungeonNames.Length - 1, p.Sub))];
                    r.Biome = WorldGenerator.instance != null ? (int)WorldGenerator.instance.GetBiome(pos) : 0;
                    break;
                case Kind.Portal:
                    r.Name = "Portal";
                    break;
                case Kind.Vegvisir:
                    r.Name = bossNames[Math.Max(0, Math.Min(bossNames.Length - 1, p.Sub))];
                    break;
                case Kind.Boat:
                    r.Name = boatNames[Math.Max(0, Math.Min(boatNames.Length - 1, p.Sub))];
                    break;
                default:
                    string plain;
                    r.Name = plainNames.TryGetValue(p.Kind, out plain) ? plain : p.Kind.ToString();
                    break;
            }
            bool place = p.Kind == Kind.Dungeon || p.Kind == Kind.TarPit || p.Kind == Kind.FireHole;
            r.Key = p.Kind == Kind.Boat ? BoatKey() : place ? LocationKey(pos) : ObjectKey(p.Kind, pos);
            Record twin = FindNear(p.Kind, pos, place ? 5f : SamePlace);
            if (twin != null)
            {
                twin.Dismissed |= r.Dismissed;
                twin.VisitDay = Math.Max(twin.VisitDay, r.VisitDay);
                return;
            }
            records[r.Key] = r;
        }

        private static string LocationKey(Vector3 pos)
        {
            return "L:" + Mathf.RoundToInt(pos.x) + "," + Mathf.RoundToInt(pos.z);
        }

        // Earlier test builds kept the list in a file on each machine. Brings
        // it into your character the first time, then renames the file.
        private static void ImportFile(string key)
        {
            string path = Path.Combine(Path.Combine(Paths.ConfigPath, "PincessBride"), Sanitize(key) + ".txt");
            if (!File.Exists(path))
            {
                return;
            }
            int before = records.Count;
            try
            {
                foreach (string line in File.ReadAllLines(path))
                {
                    string[] f = line.Split('\t');
                    if (f.Length < 10)
                    {
                        continue;
                    }
                    Kind kind = (Kind)Enum.Parse(typeof(Kind), f[1]);
                    if (kind == Kind.Portal && f[7] != "1")
                    {
                        continue;
                    }
                    int sub = Array.IndexOf(dungeonNames, f[9]);
                    Restore(new Saved
                    {
                        Kind = kind,
                        Sub = sub < 0 ? dungeonNames.Length - 1 : sub,
                        X = Mathf.RoundToInt(F(f[2])),
                        Y = Mathf.RoundToInt(F(f[3])),
                        Z = Mathf.RoundToInt(F(f[4])),
                        Visit = int.Parse(f[6], CultureInfo.InvariantCulture),
                        Dismissed = f[7] == "1",
                    });
                }
                File.Move(path, path + ".imported");
                dirty = true;
                PincessBridePlugin.Log.LogInfo("Imported " + (records.Count - before) + " pins from " + Path.GetFileName(path) + " into your character");
            }
            catch (Exception e)
            {
                PincessBridePlugin.Log.LogWarning("Could not import " + path + ": " + e.Message);
            }
        }

        private static string Sanitize(string s)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in s)
            {
                sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_');
            }
            return sb.ToString();
        }

        private static float F(string s)
        {
            return float.Parse(s, CultureInfo.InvariantCulture);
        }

        // Writes the list into your character, which the game saves with
        // everything else about you. Portals are only kept if you deleted
        // their pin; the rest come back from the world each time.
        internal static void Save()
        {
            Player player = Player.m_localPlayer;
            if (!dirty || dataKey == null || player == null)
            {
                return;
            }
            List<Saved> pins = new List<Saved>();
            foreach (Record r in records.Values)
            {
                if (r.Kind == Kind.Portal && !r.Dismissed)
                {
                    continue;
                }
                pins.Add(new Saved
                {
                    Kind = r.Kind,
                    Sub = r.Kind == Kind.Dungeon ? Math.Max(0, Array.IndexOf(dungeonNames, r.Name))
                        : r.Kind == Kind.Vegvisir ? Math.Max(0, Array.IndexOf(bossNames, r.Name))
                        : r.Kind == Kind.Boat ? Math.Max(0, Array.IndexOf(boatNames, r.Name)) : 0,
                    X = Mathf.RoundToInt(r.Pos.x),
                    Y = Mathf.RoundToInt(r.Pos.y),
                    Z = Mathf.RoundToInt(r.Pos.z),
                    Visit = r.Kind == Kind.Dungeon ? r.VisitDay : -1,
                    Dismissed = r.Dismissed,
                });
            }
            if (pins.Count == 0)
            {
                player.m_customData.Remove(dataKey);
            }
            else
            {
                player.m_customData[dataKey] = Store.Encode(pins);
            }
            dirty = false;
        }

        // ---- What counts as what ----

        private static void BuildPrefabKinds()
        {
            kindByPrefab.Clear();
            portalPrefabs.Clear();
            List<string> found = new List<string>();
            foreach (GameObject go in ZNetScene.instance.m_prefabs)
            {
                if (go == null)
                {
                    continue;
                }
                string n = go.name.ToLowerInvariant();
                if (go.GetComponent<TeleportWorld>() != null)
                {
                    portalPrefabs.Add(go.name.GetStableHashCode());
                    found.Add("Portal: " + go.name);
                    continue;
                }
                if (go.GetComponent<ItemDrop>() != null)
                {
                    continue;
                }
                Pickable pickable = go.GetComponent<Pickable>();
                if (pickable != null)
                {
                    // The rock that becomes a pet rock. Not the ones a pet
                    // rock leaves behind.
                    string item = pickable.m_itemPrefab != null ? pickable.m_itemPrefab.name.ToLowerInvariant() : "";
                    if ((item == "hardrock" || n == "pickable_stonerock") && !n.Contains("offspring"))
                    {
                        kindByPrefab[go.name.GetStableHashCode()] = Kind.MysteriousRock;
                        found.Add(Kind.MysteriousRock + ": " + go.name + " (gives " + item + ")");
                    }
                    continue;
                }
                bool mineable = go.GetComponent<MineRock5>() != null || go.GetComponent<MineRock>() != null || go.GetComponent<Destructible>() != null;
                Kind kind;
                if (go.GetComponent<Container>() != null && n.Contains("chest"))
                {
                    kind = Kind.Chest;
                }
                else if (n.StartsWith("leviathan") && !n.Contains("lava"))
                {
                    kind = Kind.Leviathan;
                }
                else if (n.Contains("giant") && n.Contains("skull"))
                {
                    kind = Kind.GiantSkull;
                }
                else if (n.Contains("silvervein") || (mineable && Drops(go, "silverore")))
                {
                    kind = Kind.Silver;
                }
                else if (mineable && (n.Contains("copper") || Drops(go, "copperore")))
                {
                    kind = Kind.Copper;
                }
                else if (mineable && (n.Contains("flametal") || n.Contains("meteorite") || Drops(go, "flametal")))
                {
                    kind = Kind.Flametal;
                }
                else
                {
                    continue;
                }
                kindByPrefab[go.name.GetStableHashCode()] = kind;
                found.Add(kind + ": " + go.name);
            }
            PincessBridePlugin.Log.LogInfo("Pinning these objects: " + string.Join(", ", found.ToArray()));
        }

        // True if mining it drops an item whose name contains the text, looking
        // through what a deposit turns into when first hit.
        private static bool Drops(GameObject go, string item)
        {
            for (int depth = 0; go != null && depth < 3; depth++)
            {
                MineRock5 rock5 = go.GetComponent<MineRock5>();
                MineRock rock = go.GetComponent<MineRock>();
                DropTable table = rock5 != null ? rock5.m_dropItems : rock != null ? rock.m_dropItems : null;
                if (table != null && table.m_drops != null)
                {
                    foreach (DropTable.DropData drop in table.m_drops)
                    {
                        if (drop.m_item != null && drop.m_item.name.ToLowerInvariant().Contains(item))
                        {
                            return true;
                        }
                    }
                }
                Destructible destructible = go.GetComponent<Destructible>();
                go = destructible != null ? destructible.m_spawnWhenDestroyed : null;
            }
            return false;
        }

        private static string DungeonName(string prefab)
        {
            string n = prefab.ToLowerInvariant();
            if (n.Contains("sunkencrypt")) return "Sunken Crypt";
            if (n.Contains("hildir_crypt")) return "Smouldering Tomb";
            if (n.Contains("hildir_cave")) return "Howling Cavern";
            if (n.Contains("crypt")) return "Burial Chamber";
            if (n.Contains("trollcave")) return "Troll Cave";
            if (n.Contains("mountaincave")) return "Frost Cave";
            if (n.Contains("dvergrtownentrance")) return "Infested Mine";
            if (n.Contains("dvergrbossentrance")) return "Queen's Lair";
            if (n.Contains("morgen")) return "Putrid Hole";
            return null;
        }

        private static readonly Dictionary<Kind, string> plainNames = new Dictionary<Kind, string>
        {
            { Kind.Chest, "Chest" },
            { Kind.Copper, "Copper" },
            { Kind.Silver, "Silver" },
            { Kind.Flametal, "Flametal" },
            { Kind.FireHole, "Fire hole" },
            { Kind.TarPit, "Tar pit" },
            { Kind.Leviathan, "Leviathan" },
            { Kind.GiantSkull, "Giant skull" },
            { Kind.MysteriousRock, "Mysterious rock" },
        };

        // Within this many metres, a second one of the same kind shares the first one's pin.
        private static float Spacing(Kind kind)
        {
            switch (kind)
            {
                case Kind.Copper:
                case Kind.Silver:
                case Kind.Flametal:
                    return 20f;
                case Kind.FireHole:
                    return 10f;
                case Kind.MysteriousRock:
                    return 15f;
                case Kind.Leviathan:
                case Kind.GiantSkull:
                    return 30f;
                default:
                    return 0f;
            }
        }

        // ---- Scanning ----

        // Loading your map, and some console commands, clear the pin list
        // without going through RemovePin. Puts back any of ours that went.
        private static void RestoreClearedPins()
        {
            List<Minimap.PinData> live = MapPins(Minimap.instance);
            if (live == null)
            {
                return;
            }
            HashSet<Minimap.PinData> present = new HashSet<Minimap.PinData>(live);
            foreach (Record r in records.Values)
            {
                if (r.Pin != null && !present.Contains(r.Pin))
                {
                    byPin.Remove(r.Pin);
                    r.Pin = null;
                    Refresh(r);
                }
            }
        }

        private static void Scan(Player player)
        {
            RestoreClearedPins();
            Vector3 me = player.transform.position;
            float radius = PincessBridePlugin.Radius.Value;
            int today = EnvMan.instance.GetDay();

            // Inside a dungeon: stamp the nearest dungeon as visited today.
            if (player.InInterior())
            {
                Record nearest = null;
                float best = 300f;
                foreach (Record r in records.Values)
                {
                    if (r.Kind != Kind.Dungeon) continue;
                    float d = FlatDistance(r.Pos, me);
                    if (d < best)
                    {
                        best = d;
                        nearest = r;
                    }
                }
                if (nearest != null && nearest.VisitDay != today)
                {
                    nearest.VisitDay = today;
                    dirty = true;
                }
            }

            // Dungeons, tar pits and fire holes, from the locations your game has loaded.
            // Works the same on your own world and on a server.
            List<Location> locations = AllLocations();
            if (locations != null && !player.InInterior())
            {
                foreach (Location loc in locations)
                {
                    if (loc == null)
                    {
                        continue;
                    }
                    Vector3 pos = loc.transform.position;
                    if (FlatDistance(pos, me) > radius)
                    {
                        continue;
                    }
                    string prefab = Utils.GetPrefabName(loc.gameObject);
                    Kind kind;
                    string name;
                    if (prefab.ToLowerInvariant().Contains("tarpit"))
                    {
                        kind = Kind.TarPit;
                        name = plainNames[Kind.TarPit];
                    }
                    else if (prefab.ToLowerInvariant().Contains("firehole"))
                    {
                        kind = Kind.FireHole;
                        name = plainNames[Kind.FireHole];
                    }
                    else if (loc.m_hasInterior || DungeonName(prefab) != null)
                    {
                        kind = Kind.Dungeon;
                        name = DungeonName(prefab) ?? "Dungeon";
                    }
                    else
                    {
                        continue;
                    }
                    if (NearLocation(kind, pos))
                    {
                        continue;
                    }
                    string key = LocationKey(pos);
                    int biome = WorldGenerator.instance != null ? (int)WorldGenerator.instance.GetBiome(pos) : 0;
                    Add(new Record { Key = key, Kind = kind, Pos = pos, Name = name, Biome = biome });
                }
            }

            // Loaded objects: chests and resources. The game gives objects new
            // IDs every time a world loads, so they are matched by position.
            Dictionary<ZDO, ZNetView> instances = SceneInstances(ZNetScene.instance);
            if (instances == null)
            {
                return;
            }
            // The Wishbone reacts to the closest hidden thing in range, so ask the game what that is.
            bool wishboneOnly = PincessBridePlugin.SilverNeedsWishbone.Value;
            Beacon sensed = wishboneOnly && WearingWishbone(player) ? Beacon.FindClosestBeaconInRange(me) : null;
            List<KeyValuePair<Kind, Vector3>> present = new List<KeyValuePair<Kind, Vector3>>();
            foreach (KeyValuePair<ZDO, ZNetView> pair in instances)
            {
                ZDO zdo = pair.Key;
                Kind kind;
                if (zdo == null || pair.Value == null || !kindByPrefab.TryGetValue(zdo.GetPrefab(), out kind))
                {
                    continue;
                }
                Vector3 pos = zdo.GetPosition();
                float distance = Vector3.Distance(pos, me);
                if (kind == Kind.MysteriousRock && zdo.GetBool(ZDOVars.s_picked, false))
                {
                    // Picked up: as good as gone.
                    Record picked = FindNear(kind, pos, SamePlace);
                    if (picked != null)
                    {
                        Forget(picked, "picked up");
                    }
                    continue;
                }
                if (distance <= MissingCheckRange + 5f)
                {
                    present.Add(new KeyValuePair<Kind, Vector3>(kind, pos));
                }
                if (distance > radius)
                {
                    continue;
                }

                if (kind == Kind.Chest)
                {
                    if (zdo.GetLong(ZDOVars.s_creator, 0L) != 0L)
                    {
                        if (distance < 10f && !chestStates.ContainsKey(Where(pos)))
                        {
                            chestStates[Where(pos)] = "built";
                            PincessBridePlugin.Log.LogInfo("Chest " + Utils.GetPrefabName(pair.Value.gameObject) + " at " + Where(pos) + " was built by a player, so it is not pinned");
                        }
                        continue;
                    }
                    if (pos.y > 3000f && !PincessBridePlugin.ChestsInsideDungeons.Value)
                    {
                        continue;
                    }
                    Record existing = FindNear(kind, pos, SamePlace);
                    if (!PincessBridePlugin.BuriedChests.Value && Utils.GetPrefabName(pair.Value.gameObject).ToLowerInvariant().EndsWith("_buried"))
                    {
                        if (existing != null)
                        {
                            Forget(existing, "buried chests are off");
                        }
                        continue;
                    }
                    Container container = pair.Value.GetComponent<Container>();
                    if (distance < 10f)
                    {
                        string state = "Chest " + Utils.GetPrefabName(pair.Value.gameObject) + " at " + Where(pos)
                            + ": container " + (container == null ? "missing" : container.GetInventory() == null ? "has no inventory" : container.GetInventory().NrOfItems() + " items")
                            + ", loot added " + zdo.GetBool(ZDOVars.s_addedDefaultItems, false)
                            + ", pinned " + (existing != null);
                        string last;
                        string place = Where(pos);
                        if (!chestStates.TryGetValue(place, out last) || last != state)
                        {
                            chestStates[place] = state;
                            PincessBridePlugin.Log.LogInfo(state);
                        }
                    }
                    if (container == null || container.GetInventory() == null)
                    {
                        continue;
                    }
                    bool empty = container.GetInventory().NrOfItems() == 0;
                    if (existing != null)
                    {
                        // It was pinned because it held items, so empty now
                        // means looted. Two scans in a row, to be sure.
                        if (!empty)
                        {
                            existing.EmptyScans = 0;
                        }
                        else if (++existing.EmptyScans >= 2)
                        {
                            Forget(existing, "chest is empty");
                        }
                    }
                    else if (!empty)
                    {
                        Add(new Record { Key = ObjectKey(kind, pos), Kind = kind, Pos = pos, Name = plainNames[kind] });
                    }
                    continue;
                }

                if (kind == Kind.Silver && wishboneOnly && (sensed == null || sensed.GetComponentInParent<ZNetView>() != pair.Value))
                {
                    continue;
                }
                if (FindNear(kind, pos, Math.Max(SamePlace, Spacing(kind))) != null)
                {
                    continue;
                }
                Add(new Record { Key = ObjectKey(kind, pos), Kind = kind, Pos = pos, Name = plainNames[kind] });
            }

            // Objects that are gone: mined out, broken or destroyed. Only checked
            // close by, where the game is sure to have them loaded, and only
            // after a few scans in a row, so a slow load is not mistaken for one.
            List<Record> gone = null;
            foreach (Record r in records.Values)
            {
                if (!r.Key.StartsWith("O:") || Vector3.Distance(r.Pos, me) > MissingCheckRange)
                {
                    continue;
                }
                bool there = false;
                foreach (KeyValuePair<Kind, Vector3> p in present)
                {
                    if (p.Key == r.Kind && Vector3.Distance(p.Value, r.Pos) < SamePlace)
                    {
                        there = true;
                        break;
                    }
                }
                if (there)
                {
                    r.Missing = 0;
                    continue;
                }
                if (++r.Missing >= 3)
                {
                    (gone = gone ?? new List<Record>()).Add(r);
                }
            }
            if (gone != null)
            {
                foreach (Record r in gone)
                {
                    Forget(r, r.Kind == Kind.Portal ? "portal is gone" : "no longer there");
                }
            }
        }

        // Silver you have hit is silver you have found, Wishbone or not.
        internal static void Hit(Component target, HitData hit)
        {
            Player player = Player.m_localPlayer;
            if (session == null || player == null || target == null || hit == null || hit.m_attacker != player.GetZDOID())
            {
                return;
            }
            ZNetView view = target.GetComponent<ZNetView>();
            ZDO zdo = view != null && view.IsValid() ? view.GetZDO() : null;
            Kind kind;
            if (zdo == null || !kindByPrefab.TryGetValue(zdo.GetPrefab(), out kind) || kind != Kind.Silver)
            {
                return;
            }
            Vector3 pos = zdo.GetPosition();
            if (FindNear(kind, pos, Math.Max(SamePlace, Spacing(kind))) == null)
            {
                Add(new Record { Key = ObjectKey(kind, pos), Kind = kind, Pos = pos, Name = plainNames[kind] });
            }
        }

        private static bool WearingWishbone(Player player)
        {
            foreach (ItemDrop.ItemData item in player.GetInventory().GetAllItems())
            {
                if (item.m_equipped && item.m_dropPrefab != null && item.m_dropPrefab.name == "Wishbone")
                {
                    return true;
                }
            }
            return false;
        }

        private static readonly Dictionary<string, string> chestStates = new Dictionary<string, string>();
        private const float SamePlace = 1.5f;
        private const float MissingCheckRange = 40f;
        // How far a boat can be from where it was last saved: one under sail
        // moves a few metres between saves.
        private const float SameBoat = 15f;

        private static string ObjectKey(Kind kind, Vector3 pos)
        {
            return (kind == Kind.Portal ? "P:" : kind == Kind.Vegvisir ? "V:" : "O:") + kind + ":" + pos.x.ToString("F1", CultureInfo.InvariantCulture) + ","
                + pos.y.ToString("F1", CultureInfo.InvariantCulture) + "," + pos.z.ToString("F1", CultureInfo.InvariantCulture);
        }

        private static Record FindNear(Kind kind, Vector3 pos, float within)
        {
            Record best = null;
            float bestDistance = within;
            foreach (Record r in records.Values)
            {
                if (r.Kind != kind)
                {
                    continue;
                }
                float d = Vector3.Distance(r.Pos, pos);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = r;
                }
            }
            return best;
        }

        // Boats you have been aboard. A boat's ID lasts until the world is
        // loaded again, so after that each one is found by where you left it.
        private static void ScanBoats()
        {
            Vector3 me = Player.m_localPlayer.transform.position;
            Dictionary<ZDOID, Ship> loaded = new Dictionary<ZDOID, Ship>();
            foreach (IMonoUpdater updater in Ship.Instances)
            {
                Ship ship = updater as Ship;
                ZNetView view = ship != null ? ship.GetComponent<ZNetView>() : null;
                if (view != null && view.IsValid())
                {
                    loaded[view.GetZDO().m_uid] = ship;
                }
            }

            Dictionary<ZDOID, Record> known = new Dictionary<ZDOID, Record>();
            List<Record> unmatched = new List<Record>();
            foreach (Record r in records.Values)
            {
                if (r.Kind != Kind.Boat) continue;
                if (r.Boat.IsNone()) unmatched.Add(r);
                else known[r.Boat] = r;
            }
            // Closest pair first, so boats moored side by side don't swap.
            while (unmatched.Count > 0)
            {
                Record record = null;
                ZDOID id = ZDOID.None;
                float best = SameBoat;
                foreach (Record r in unmatched)
                {
                    foreach (KeyValuePair<ZDOID, Ship> pair in loaded)
                    {
                        float d = FlatDistance(r.Pos, pair.Value.transform.position);
                        if (d < best && !known.ContainsKey(pair.Key))
                        {
                            best = d;
                            record = r;
                            id = pair.Key;
                        }
                    }
                }
                if (record == null) break;
                record.Boat = id;
                known[id] = record;
                unmatched.Remove(record);
            }

            Ship mine = Ship.GetLocalShip();
            if (mine != null && !mine.IsPlayerInBoat(Player.m_localPlayer))
            {
                // Died on deck: the game can still count your old body.
                mine = null;
            }
            ZDOID aboard = ZDOID.None;
            foreach (KeyValuePair<ZDOID, Ship> pair in loaded)
            {
                if (pair.Value != mine) continue;
                aboard = pair.Key;
                if (!known.ContainsKey(aboard))
                {
                    Record r = new Record { Key = BoatKey(), Kind = Kind.Boat, Pos = mine.transform.position, Name = BoatName(mine), Boat = aboard };
                    records[r.Key] = r;
                    known[aboard] = r;
                    dirty = true;
                }
            }

            List<Record> gone = null;
            foreach (Record r in records.Values)
            {
                if (r.Kind != Kind.Boat) continue;

                // Kept up to date while you sail, in case you log out on board.
                Ship ship;
                bool here = loaded.TryGetValue(r.Boat, out ship);
                // Not loaded, but the game may still know where it is, such as
                // after someone else sails it away.
                ZDO zdo = here || r.Boat.IsNone() ? null : ZDOMan.instance.GetZDO(r.Boat);
                if (here || zdo != null)
                {
                    r.Missing = 0;
                    string name = here ? BoatName(ship) : r.Name;
                    Vector3 pos = here ? ship.transform.position : zdo.GetPosition();
                    if (r.Name != name || FlatDistance(r.Pos, pos) > 2f)
                    {
                        r.Name = name;
                        r.Pos = pos;
                        dirty = true;
                        Refresh(r);
                    }
                }
                // Only when everything around it has loaded, so a slow load is
                // not mistaken for a lost boat.
                else if (Vector3.Distance(r.Pos, me) < MissingCheckRange && ZNetScene.instance.IsAreaReady(r.Pos) && ++r.Missing >= 3)
                {
                    (gone = gone ?? new List<Record>()).Add(r);
                    continue;
                }

                if (here && r.Boat == aboard)
                {
                    r.Ashore = 0;
                    if (!r.Aboard)
                    {
                        // Sailing again, so a pin you deleted can come back.
                        r.Aboard = true;
                        dirty |= r.Dismissed;
                        r.Dismissed = false;
                        Refresh(r);
                    }
                }
                else if (r.Aboard && ++r.Ashore >= 3)
                {
                    // A few seconds, so jumping on deck does not count.
                    r.Aboard = false;
                    dirty = true;
                    PincessBridePlugin.Log.LogInfo("You left your " + r.Name + " at " + Where(r.Pos));
                    Refresh(r);
                }
            }
            if (gone != null)
            {
                foreach (Record r in gone)
                {
                    Forget(r, "boat is gone");
                }
            }
        }

        private static string BoatKey()
        {
            return "B:" + boatCount++;
        }

        private static string BoatName(Ship ship)
        {
            int known = Array.IndexOf(boatPrefabs, Utils.GetPrefabName(ship.gameObject).ToLowerInvariant());
            if (known > 0)
            {
                return boatNames[known];
            }
            Piece piece = ship.GetComponent<Piece>();
            return piece != null && !string.IsNullOrEmpty(piece.m_name) ? Localization.instance.Localize(piece.m_name) : boatNames[0];
        }

        // Boss runestones. Some stand in the open and some are part of a
        // dungeon's rooms, so this asks the game for every one it has loaded.
        private static void ScanVegvisirs(Player player)
        {
            Vector3 me = player.transform.position;
            float radius = PincessBridePlugin.Radius.Value;
            foreach (Vegvisir stone in UnityEngine.Object.FindObjectsByType<Vegvisir>(FindObjectsSortMode.None))
            {
                Vector3 pos = stone.transform.position;
                if (Vector3.Distance(pos, me) > radius)
                {
                    continue;
                }
                string name = VegvisirName(stone);
                if (name == null)
                {
                    continue;
                }
                Record existing = FindNear(Kind.Vegvisir, pos, SamePlace);
                if (existing == null)
                {
                    Add(new Record { Key = ObjectKey(Kind.Vegvisir, pos), Kind = Kind.Vegvisir, Pos = pos, Name = name });
                }
                else if (existing.Name != name)
                {
                    existing.Name = name;
                    dirty = true;
                    Refresh(existing);
                }
            }
        }

        // Null if it doesn't lead to a boss: Hildir's maps and the "place of mystery"
        // stones are Vegvisirs too.
        private static string VegvisirName(Vegvisir stone)
        {
            string own = stone.name.ToLowerInvariant();
            if (stone.m_locations == null || own.Contains("mystery"))
            {
                return null;
            }
            foreach (Vegvisir.VegvisrLocation place in stone.m_locations)
            {
                string words = own + " " + (place.m_locationName ?? "").ToLowerInvariant();
                for (int i = 1; i < bossWords.Length; i++)
                {
                    foreach (string word in bossWords[i])
                    {
                        if (words.Contains(word))
                        {
                            return bossNames[i];
                        }
                    }
                }
                if (place.m_pinType == Minimap.PinType.Boss)
                {
                    return bossNames[0];
                }
            }
            return null;
        }

        // Your portals, from the game's list of every portal in the world,
        // which servers send to every player.
        private static void ScanPortals(Player player)
        {
            long me = Game.instance.GetPlayerProfile().GetPlayerID();
            HashSet<Record> seen = new HashSet<Record>();
            zdoBuffer.Clear();
            foreach (List<ZDO> sector in ZDOMan.instance.GetPortals().Values)
            {
                zdoBuffer.AddRange(sector);
            }
            {
                foreach (ZDO zdo in zdoBuffer)
                {
                    if (zdo == null || !portalPrefabs.Contains(zdo.GetPrefab()) || zdo.GetLong(ZDOVars.s_creator, 0L) != me)
                    {
                        continue;
                    }
                    Vector3 pos = zdo.GetPosition();
                    string tag = zdo.GetString(ZDOVars.s_tag, "");
                    string name = string.IsNullOrEmpty(tag) ? "Portal" : tag;
                    Record r = FindNear(Kind.Portal, pos, SamePlace);
                    if (r == null)
                    {
                        r = new Record { Key = ObjectKey(Kind.Portal, pos), Kind = Kind.Portal, Pos = pos, Name = name };
                        Add(r);
                    }
                    else if (r.Name != name || (r.Pos - zdo.GetPosition()).sqrMagnitude > 1f)
                    {
                        r.Name = name;
                        r.Pos = zdo.GetPosition();
                        dirty = true;
                        Refresh(r);
                    }
                    seen.Add(r);
                }
            }

            List<Record> gone = null;
            Vector3 mine = player.transform.position;
            foreach (Record r in records.Values)
            {
                if (r.Kind != Kind.Portal || seen.Contains(r))
                {
                    continue;
                }
                // The world's portal list is complete on your own world. On a
                // server, only drop a pin once you are close enough to be sure.
                if (ZNet.instance.IsServer() || Vector3.Distance(r.Pos, mine) < 40f)
                {
                    (gone = gone ?? new List<Record>()).Add(r);
                }
            }
            if (gone != null)
            {
                foreach (Record r in gone)
                {
                    Forget(r, r.Kind == Kind.Portal ? "portal is gone" : "no longer there");
                }
            }
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static bool NearLocation(Kind kind, Vector3 pos)
        {
            foreach (Record r in records.Values)
            {
                if (r.Kind == kind && r.Key.StartsWith("L:") && FlatDistance(r.Pos, pos) < 5f)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool NearSameKind(Kind kind, Vector3 pos)
        {
            float spacing = Spacing(kind);
            if (spacing <= 0f)
            {
                return false;
            }
            foreach (Record r in records.Values)
            {
                if (r.Kind == kind && Vector3.Distance(r.Pos, pos) < spacing)
                {
                    return true;
                }
            }
            return false;
        }

        // ---- Records and pins ----

        private static string Where(Vector3 p)
        {
            return Mathf.RoundToInt(p.x) + "," + Mathf.RoundToInt(p.z) + (p.y > 3000f ? " (in a dungeon)" : "");
        }

        private static void Add(Record r)
        {
            PincessBridePlugin.Log.LogInfo("Pinned " + r.Kind + " \"" + r.Name + "\" at " + Where(r.Pos));
            records[r.Key] = r;
            dirty = true;
            Refresh(r);
        }

        private static void Forget(Record r, string why)
        {
            PincessBridePlugin.Log.LogInfo("Removed " + r.Kind + " pin at " + Where(r.Pos) + ": " + why);
            DropPin(r);
            records.Remove(r.Key);
            dirty = true;
        }

        // Makes the map match the record: a pin if its kind is switched on and
        // you have not deleted it, with the record's current name.
        private static void Refresh(Record r)
        {
            bool want = !r.Dismissed && !r.Aboard && PincessBridePlugin.On(r.Kind);
            if (!want)
            {
                DropPin(r);
                return;
            }
            if (r.Pin != null && (r.PinName != r.Name || (r.Pin.m_pos - r.Pos).sqrMagnitude > 1f))
            {
                DropPin(r);
            }
            if (r.Pin == null && Minimap.instance != null)
            {
                Minimap.PinData pin = Minimap.instance.AddPin(r.Pos, Minimap.PinType.Icon3, r.Name, false, false, 0L);
                Sprite icon;
                if (icons.TryGetValue(r.Kind, out icon) && icon != null)
                {
                    pin.m_icon = icon;
                }
                r.Pin = pin;
                r.PinName = r.Name;
                byPin[pin] = r;
            }
        }

        private static void DropPin(Record r)
        {
            if (r.Pin == null)
            {
                return;
            }
            byPin.Remove(r.Pin);
            if (Minimap.instance != null)
            {
                removingOurs = true;
                try
                {
                    Minimap.instance.RemovePin(r.Pin);
                }
                finally
                {
                    removingOurs = false;
                }
            }
            r.Pin = null;
        }

        internal static void PinRemoved(Minimap.PinData pin)
        {
            Record r;
            if (removingOurs || pin == null || !byPin.TryGetValue(pin, out r))
            {
                return;
            }
            PincessBridePlugin.Log.LogInfo("You deleted the " + r.Kind + " pin at " + Where(r.Pos) + "; it stays deleted");
            byPin.Remove(pin);
            r.Pin = null;
            r.Dismissed = true;
            dirty = true;
        }

        // ---- Colour ----

        internal static void Recolour()
        {
            if (byPin.Count == 0 || EnvMan.instance == null)
            {
                return;
            }
            int today = EnvMan.instance.GetDay();
            foreach (KeyValuePair<Minimap.PinData, Record> pair in byPin)
            {
                Record r = pair.Value;
                bool visited = r.Kind == Kind.Dungeon && Visited(r, today);
                ConfigEntry<Color> entry;
                Color c = visited ? PincessBridePlugin.VisitedColor.Value
                    : PincessBridePlugin.Colors.TryGetValue(r.Kind, out entry) ? entry.Value : Color.white;
                Minimap.PinData pin = pair.Key;
                if (pin.m_iconElement != null && pin.m_iconElement.color != c)
                {
                    pin.m_iconElement.color = c;
                }
                // Names stay white like your own pins, except a visited dungeon's.
                Color label = visited ? c : Color.white;
                if (pin.m_NamePinData != null && pin.m_NamePinData.PinNameText != null && pin.m_NamePinData.PinNameText.color != label)
                {
                    pin.m_NamePinData.PinNameText.color = label;
                }
            }
        }

        // Visited: you have been inside, and it has not reset since. RossQoL
        // resets a dungeon RespawnDays after your last visit, once the boss of
        // its biome is dead. Without RossQoL a dungeon never resets.
        private static bool Visited(Record r, int today)
        {
            if (r.VisitDay < 0)
            {
                return false;
            }
            if (!rossRespawn || rossDays <= 0)
            {
                return true;
            }
            string boss = BossKey((Heightmap.Biome)r.Biome);
            if (boss == null || ZoneSystem.instance == null || !ZoneSystem.instance.GetGlobalKey(boss))
            {
                return true;
            }
            return today - r.VisitDay < rossDays;
        }

        private static string BossKey(Heightmap.Biome biome)
        {
            if ((biome & Heightmap.Biome.Mistlands) != 0) return "defeated_queen";
            if ((biome & Heightmap.Biome.Mountain) != 0) return "defeated_dragon";
            if ((biome & Heightmap.Biome.Swamp) != 0) return "defeated_bonemass";
            if ((biome & Heightmap.Biome.BlackForest) != 0) return "defeated_gdking";
            return null;
        }

        private static void ReadRossQoL()
        {
            rossRespawn = false;
            rossDays = 0;
            string path = Path.Combine(Paths.ConfigPath, "com.rossdwest.rossqol.cfg");
            if (!File.Exists(path) || !RossQoLLoaded())
            {
                return;
            }
            try
            {
                foreach (string raw in File.ReadAllLines(path))
                {
                    string line = raw.Trim();
                    if (line.StartsWith("DungeonRespawn ="))
                    {
                        rossRespawn = line.Substring("DungeonRespawn =".Length).Trim().Equals("true", StringComparison.OrdinalIgnoreCase);
                    }
                    else if (line.StartsWith("RespawnDays ="))
                    {
                        int.TryParse(line.Substring("RespawnDays =".Length).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out rossDays);
                    }
                }
            }
            catch (Exception e)
            {
                PincessBridePlugin.Log.LogWarning("Could not read RossQoL's settings: " + e.Message);
            }
        }

        private static bool RossQoLLoaded()
        {
            foreach (BepInEx.PluginInfo info in BepInEx.Bootstrap.Chainloader.PluginInfos.Values)
            {
                if (info.Metadata.Name != null && info.Metadata.Name.IndexOf("RossQoL", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        // ---- Icons ----

        private static void BuildIcons()
        {
            if (icons.Count > 0)
            {
                return;
            }
            foreach (Kind kind in Enum.GetValues(typeof(Kind)))
            {
                icons[kind] = GlyphSprite(kind);
            }
        }

        private static Sprite GlyphSprite(Kind kind)
        {
            float[] alpha = Glyphs.Render(kind);
            int size = Glyphs.Size;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color(1f, 1f, 1f, alpha[i]);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            UnityEngine.Object.DontDestroyOnLoad(tex);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
