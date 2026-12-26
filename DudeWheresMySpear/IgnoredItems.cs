using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace DudeWheresMySpear
{
    // Items that never sparkle and are never picked up automatically. The list is
    // a setting, and a key or controller button adds or removes the item you're
    // looking at, on the ground or in the inventory.
    internal static class IgnoredItems
    {
        // The game crouches a moment after the button press, so put that right a little later.
        private const float CrouchDelay = 0.15f;

        private static ConfigEntry<string> list;
        private static ConfigEntry<KeyboardShortcut> key;
        private static ConfigEntry<bool> controller;

        // Internal item names, such as $item_wood.
        private static HashSet<string> ignored = new HashSet<string>();

        private static readonly Func<Player, bool> TakeInput =
            AccessTools.MethodDelegate<Func<Player, bool>>(AccessTools.Method(typeof(Player), "TakeInput"));
        private static readonly AccessTools.FieldRef<Player, bool> Crouching =
            AccessTools.FieldRefAccess<Player, bool>("m_crouchToggled");
        private static readonly AccessTools.FieldRef<InventoryGui, InventoryGrid> ContainerGrid =
            AccessTools.FieldRefAccess<InventoryGui, InventoryGrid>("m_containerGrid");

        private static bool crouchBefore;
        private static float restoreCrouchAt;

        internal static void Bind(ConfigFile config, Action changed)
        {
            list = config.Bind("Ignore", "IgnoredItems", "",
                "Items that never sparkle and that auto-pickup leaves alone, separated by commas, e.g. Bukeperries, Resin. " +
                "Use the name the game shows, or the item's prefab name. You can still pick them up yourself. Takes effect as soon as the file is saved.");
            key = config.Bind("Ignore", "ToggleKey", new KeyboardShortcut(KeyCode.I, KeyCode.LeftControl),
                "Adds the item you're looking at to IgnoredItems, or takes it off. Works on items on the ground and under the mouse in the inventory.");
            controller = config.Bind("Ignore", "ControllerToggle", true,
                "Do the same with the right stick press: on its own for the selected item in the inventory, or while holding " +
                "the button that also toggles auto-pickup (LB or LT, depending on your layout) for an item on the ground.");
            list.SettingChanged += (sender, args) => changed();
        }

        internal static bool Contains(string name)
        {
            return ignored.Contains(name);
        }

        // Works out which items the list means.
        internal static void Resolve(bool warn)
        {
            if (ObjectDB.instance == null || ObjectDB.instance.m_items.Count == 0)
            {
                return;
            }

            HashSet<string> found = new HashSet<string>();
            foreach (string entry in Entries())
            {
                string name = Find(entry);
                if (name != null)
                {
                    found.Add(name);
                }
                else if (warn)
                {
                    DudeWheresMySpearPlugin.Log.LogWarning("IgnoredItems: no item called \"" + entry + "\"");
                }
            }

            ignored = found;
        }

        private static List<string> Entries()
        {
            return list.Value.Split(',').Select(entry => entry.Trim()).Where(entry => entry.Length > 0).ToList();
        }

        // An item's internal name from its prefab name or the name the game shows.
        private static string Find(string entry)
        {
            string shown = null;
            foreach (GameObject item in ObjectDB.instance.m_items)
            {
                ItemDrop drop = item != null ? item.GetComponent<ItemDrop>() : null;
                if (drop == null)
                {
                    continue;
                }

                string name = drop.m_itemData.m_shared.m_name;
                if (item.name.Equals(entry, StringComparison.OrdinalIgnoreCase))
                {
                    return name;
                }

                if (shown == null && Shown(name).Equals(entry, StringComparison.OrdinalIgnoreCase))
                {
                    shown = name;
                }
            }

            return shown;
        }

        private static string Shown(string name)
        {
            return Localization.instance.Localize(name).Trim();
        }

        internal static void Update()
        {
            Player player = Player.m_localPlayer;
            if (player == null)
            {
                restoreCrouchAt = 0f;
                return;
            }

            if (restoreCrouchAt > 0f && Time.time >= restoreCrouchAt)
            {
                restoreCrouchAt = 0f;
                Crouching(player) = crouchBefore;
            }

            bool alt = ZInput.GetButton("JoyAltKeys");
            if (restoreCrouchAt == 0f && !alt && !ZInput.GetButton("JoyRStick") &&
                !key.Value.Modifiers.Any(modifier => ZInput.GetKey(modifier, false)))
            {
                crouchBefore = Crouching(player);
            }

            bool pressed = key.Value.MainKey != KeyCode.None && ZInput.GetKeyDown(key.Value.MainKey, false) &&
                key.Value.Modifiers.All(modifier => ZInput.GetKey(modifier, false));
            bool stick = controller.Value && ZInput.IsGamepadActive() && ZInput.GetButtonDown("JoyRStick");
            if (!pressed && !stick)
            {
                return;
            }

            if (InventoryGui.IsVisible())
            {
                if (!Typing())
                {
                    Toggle(player, InventoryItem(stick), null);
                }
            }
            else if (TakeInput(player) && !player.InPlaceMode() && !Hud.InRadial() && (pressed || alt))
            {
                GameObject hovered = player.GetHoverObject();
                ItemDrop drop = hovered != null ? hovered.GetComponentInParent<ItemDrop>() : null;
                if (drop != null)
                {
                    Toggle(player, drop.m_itemData, drop.gameObject);
                    // Left Ctrl and the right stick can also be the crouch button.
                    restoreCrouchAt = Time.time + CrouchDelay;
                }
            }
        }

        private static bool Typing()
        {
            return (Chat.instance != null && Chat.instance.HasFocus()) || Console.IsVisible() || TextInput.IsVisible();
        }

        private static ItemDrop.ItemData InventoryItem(bool stick)
        {
            InventoryGui gui = InventoryGui.instance;
            Vector3 pointer = ZInput.pointerPosition;
            foreach (InventoryGrid grid in new[] { gui.m_playerGrid, ContainerGrid(gui) })
            {
                if (grid == null || !grid.gameObject.activeInHierarchy || grid.GetInventory() == null)
                {
                    continue;
                }

                ItemDrop.ItemData item = stick
                    ? grid.GetGamepadSelectedItem()
                    : grid.GetItem(new Vector2i(Mathf.RoundToInt(pointer.x), Mathf.RoundToInt(pointer.y)));
                if (item != null)
                {
                    return item;
                }
            }

            return null;
        }

        private static void Toggle(Player player, ItemDrop.ItemData item, GameObject dropped)
        {
            if (item == null)
            {
                return;
            }

            string name = item.m_shared.m_name;
            string shown = Shown(name);
            List<string> entries = Entries();
            bool ignore = !Contains(name);
            if (ignore)
            {
                // The shown name reads best, unless it means another item or would split in two.
                GameObject prefab = item.m_dropPrefab != null ? item.m_dropPrefab : dropped;
                bool clear = !shown.Contains(",") && Find(shown) == name;
                entries.Add(clear || prefab == null ? shown : Utils.GetPrefabName(prefab));
            }
            else
            {
                entries.RemoveAll(entry => Find(entry) == name);
            }

            // Saves the file, and updates the sparkles through SettingChanged.
            list.Value = string.Join(", ", entries.ToArray());
            player.Message(MessageHud.MessageType.Center, ignore ? "Ignoring " + shown : "No longer ignoring " + shown);
        }

        public static bool WantsPickup(ItemDrop drop)
        {
            return drop.m_autoPickup && !Contains(drop.m_itemData.m_shared.m_name);
        }

        [HarmonyTranspiler]
        [HarmonyPatch(typeof(Player), "AutoPickup")]
        private static IEnumerable<CodeInstruction> SkipIgnored(IEnumerable<CodeInstruction> code)
        {
            FieldInfo wanted = AccessTools.Field(typeof(ItemDrop), "m_autoPickup");
            int hits = 0;
            foreach (CodeInstruction instruction in code)
            {
                if (instruction.LoadsField(wanted))
                {
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = AccessTools.Method(typeof(IgnoredItems), "WantsPickup");
                    hits++;
                }

                yield return instruction;
            }

            if (hits == 0)
            {
                DudeWheresMySpearPlugin.Log.LogError("Auto-pickup code not found, so ignored items are still picked up. This Valheim version needs a mod update.");
            }
        }
    }
}
