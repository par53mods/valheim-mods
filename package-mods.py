#!/usr/bin/env python3
"""Packages local mods as Thunderstore-style zips for Import local mod.

Name the mods to package, such as `package-mods.py CriticalPath`, or pass
--all for every one.
"""
import json
import sys
import struct
import zipfile
import zlib
from pathlib import Path

AUTHOR = "parallel53"
BEPINEX_PACK = "denikson-BepInExPack_Valheim-5.4.2360"
REPO = "https://github.com/par53mods/valheim-mods"
ROOT = Path(__file__).resolve().parent
OUTPUT = Path.home() / "Downloads"
ICON_SIZE = 256

# Each icon is a 16x16 drawing: "#" takes the mod's ink colour, "." its background.
MODS = [
    {
        "name": "CarelessWisp",
        "folder": "CarelessWisp",
        "version": "1.0.1",
        "description": "Lets you upgrade the Wisplight at the workbench. Each level clears mist farther around you and thins the Mistlands fog, and it works from your inventory without being equipped. All of it is configurable.",
        "readme": "The vanilla Wisplight can't be upgraded and clears mist 15 m around you. With this mod you can upgrade it at the workbench, up to level 5, and each level clears mist farther and thins more of the Mistlands fog, which still limits how far you see once the mist is gone. "
                  "From level 2, the cleared area stays centred on you rather than on the wandering wisp, and mist inside it fades out in about 1.5 seconds rather than lingering for up to 5.\n\n"
                  "The table shows the default settings; every number in it can be changed.\n\n| Level | Mist cleared | Mistlands fog left | Upgrade cost |\n|---|---|---|---|\n"
                  "| 1 | 15 m (vanilla) | 100% | the vanilla recipe |\n"
                  "| 2 | 30 m | 85% | 5 wisps, 20 silver |\n"
                  "| 3 | 70 m | 65% | 10 wisps, 30 silver, 10 soft tissue |\n"
                  "| 4 | 200 m | 30% | 15 wisps, 20 Eitr |\n"
                  "| 5 | 350 m | clear-weather fog | 30 wisps, 1 majestic carapace |\n\n"
                  "The Wisplight's tooltip shows what its level does and what the next level brings. Each upgrade needs a workbench of the level you're upgrading to. Level 5 needs a majestic carapace, so it waits until the Seeker Queen is beaten; she drops 5, and the artisan press extension needs 1. 350 m is the farthest the game draws mist from you.\n\n"
                  "A Wisplight anywhere in your inventory gives you its wisp without taking the utility slot, and the best one you carry sets the level. "
                  "Turn on `EquipRequired` to need it equipped as in vanilla. It also works alongside RossQoL's WisplightCarry. "
                  "Remove Better Wisps if you use it; both change the Wisplight's levels and radius.\n\n"
                  "As with the vanilla Wisplight, creatures can see you through the area your wisp clears, so at higher levels they can spot you from farther away. "
                  "Only your game changes; other players see your wisp clear its normal 15 m.\n\n"
                  "Settings are in `com.parallel53.carelesswisp.cfg`: `EquipRequired` (off), `UseLevels`, `MaxLevel`, `RadiusPerLevel`, `FogPerLevel`, `WispsPerLevel`, `SilverPerLevel`, `EitrPerLevel`, `SoftTissuePerLevel`, `MajesticCarapacePerLevel`, "
                  "`FastClear`, `ClearSeconds` (1.5; 0 clears at once), `PushStrength` (2, used only with `FastClear` off; vanilla 0.08), `ThinFog` and `FogDensity` (0.003; Mistlands weather uses 0.02 to 0.05). "
                  "Changes apply straight away.",
        "background": (24, 40, 70),
        "ink": (150, 230, 255),
        "icon": [
            "................",
            "..#.........#...",
            "................",
            "......####......",
            ".....######.....",
            "....########....",
            "#...########...#",
            "....########....",
            "....########....",
            ".....######.....",
            "......####......",
            "................",
            "..#.........#...",
            "................",
            "#......#.......#",
            "................",
        ],
    },
    {
        "name": "ChestSalvage",
        "folder": "ChestSalvage",
        "version": "1.0.2",
        "description": "Regret that pile of old troll leather? A Salvage button on chests breaks the gear inside back into materials, shows the haul first and asks before anything is destroyed.",
        "readme": "Adds a **Salvage** button to the chest panel. It counts the gear that qualifies, lists the materials you'd get back and asks before anything is broken down. By default you get back half the crafting cost and all of the upgrade costs, rounded up, and an item is only salvaged while you're near the kind of crafting station its recipe uses.\n\nSettings are in `com.parallel53.chestsalvage.cfg`: `BaseReturnRate`, `UpgradeReturnRate` and `RequireStation`.",
        "background": (120, 72, 28),
        "ink": (250, 205, 110),
        "icon": [
            "................",
            "................",
            "..############..",
            ".##############.",
            ".##..........##.",
            ".##############.",
            ".##############.",
            "................",
            ".######..######.",
            ".######..######.",
            ".######..######.",
            ".##############.",
            ".##############.",
            ".##############.",
            "................",
            "................",
        ],
    },
    {
        "name": "BrightBlueDeer",
        "folder": "BrightBlueDeer",
        "version": "1.0.3",
        "description": "Odin's paint bucket: deer turn electric blue, crows gold, boars pink, bears bright green, wolves turquoise, necks violet and trolls white. Only you see the makeover; every colour is yours to pick.",
        "readme": "Paints deer (alive or dead, plus deer hides and the deer rug), crows, boars, bears, wolves, necks and trolls, young and corpses included, along with leather scraps, wolf pelts, bear hides, neck tails, troll hides and the wolf and bear rugs. Only your game changes; other players see them as usual.\n\nSettings are in `com.parallel53.brightbluedeer.cfg`: `Enabled`, `Color` for deer, `BirdColor` for crows, `BoarColor`, `BearColor`, `WolfColor`, `NeckColor` and `TrollColor`, each as red, green, blue from 0 to 255. Restart the game after changing them.",
        "background": (12, 60, 140),
        "ink": (110, 190, 255),
        "icon": [
            "................",
            "..#..#....#..#..",
            "..#..#....#..#..",
            "..####....####..",
            "....#......#....",
            "....##....##....",
            ".....######.....",
            "....########....",
            "....#.####.#....",
            "....########....",
            ".....######.....",
            ".....######.....",
            "......####......",
            "......####......",
            "................",
            "................",
        ],
    },
    {
        "name": "QuickStackStore",
        "folder": "QuickStackStore",
        "version": "1.0.7",
        "description": "One button sends your materials into nearby chests that already hold them, and names anything that didn't fit. Cooked food, meads, equipped gear and your hotbar stay with you by default.",
        "readme": "Click **Quick Stack** on the inventory screen, or press the left stick on a controller, to move stackable items into nearby chests that already hold them. It then says what went in and which items had no room.\n\nEquipped items and single items such as gear always stay with you. By default so do cooked food, meads and your hotbar.\n\nSettings are in `com.parallel53.quickstackstore.cfg`:\n\n- `Radius`: how far away a chest can be, in metres (default 10)\n- `KeepHotbar`: leave your hotbar alone (default on)\n- `StackMaterials`: stack materials such as wood, ore and hides (default on)\n- `StackRawFood`: stack food eaten as found, such as berries, mushrooms and honey (default on)\n- `StackCookedFood`: stack food made at a cooking station, oven or cauldron (default off)\n- `StackMeads`: stack meads and other drinks (default off)\n\nOther stackables, such as arrows and trophies, are stacked unless a Keep setting below says otherwise.\n\nThe Keep settings are all off by default. When one holds something back, the message says so, and pressing Quick Stack again stacks those items too until you close the inventory. Items on your hotbar count towards what is kept.\n\n- `PreservePortalMats`: if you carry everything for a portal you've learned, keep that much with you\n- `PreserveBoatMats`: if you carry everything for a boat you've learned, keep that much for the best one you can build\n- `PreserveBossItems`: if you carry exactly the number of an item a boss altar takes, such as 10 withered bones or 3 bells, keep them. A single Sealbreaker counts too\n- `KeepOutpostKit`: if you carry everything for a workbench, campfire and bed, keep that much\n- `KeepCoins`: keep your coins\n- `KeepSpareAmmo`: keep arrows and bolts you haven't equipped\n- `KeepItems`: items to keep, e.g. `Wood:20, Resin:10, Coins:all`",
        "background": (70, 40, 110),
        "ink": (215, 180, 255),
        "icon": [
            "................",
            "......####......",
            "......####......",
            "......####......",
            "...##########...",
            "....########....",
            ".....######.....",
            "......####......",
            ".......##.......",
            "................",
            ".##############.",
            ".##############.",
            ".##..........##.",
            ".##############.",
            ".##############.",
            "................",
        ],
    },
    {
        "name": "CriticalPath",
        "folder": "CriticalPath",
        "version": "0.1.11",
        "description": "A pocket strategist for the inventory screen: suggests what to work towards for the next boss, and the key steps through each biome.",
        "readme": "Shows a panel under the inventory suggesting what to work on next:\n\n- Tools that open up new materials, such as the bronze axe for fine wood.\n- New food worth making, labelled health, stamina or eitr.\n- For the next boss: armor up to a level the mod sets for that boss (lower in mage armor, if that's what you wear), the resistance it calls for (mead or gear), weapons or arrows that hit its weaknesses, a shield where it helps, and the summoning offering once your armor is up to it.\n- The key steps through each biome, in order, such as the forge, smelter, Karve, cultivator, portal and cart in the Black Forest, the artisan table and black metal axe in the Plains. Mistlands: Wisplight, Black forge, Sap extractor, Eitr refinery, Galdr table, feather cape and ballista. Ashlands: the Ashlands longship, shield generator, stone portal, Black forge vise, flametal, battering ram, Ash cape and blackwood stakewall. Deep North: gold, the Black forge metal cutter and the Deep North cape.\n- When something waits on a material you haven't found yet, which one and where to look, from your current biome or an earlier one, or the trader who sells it.\n- Which tool a material needs, such as the black metal pickaxe for black marble or dynamite for gold veins, with any other source, such as shipwrecks for fine wood.\n- The latest trinket for how you fight (eitr trinkets if you wear mage armor), when it beats the one you have.\n- The strongest healing and stamina meads you can make, when you carry none as good.\n- Extra inventory space, when a trader has it for sale.\n- Crafting stations you know how to build but haven't, and their extensions, such as the last one a forge needs for its next level.\n- By default, the first time you pick up a material, what it's used for.\n- Once you're ready, it reminds you to find the boss's altar and says which kind of Vegvisir to look for. It never marks the altar or reveals where it is.\n\nOther upgrades and materials appear only as steps towards a goal. It reads your character's progress, so it works mid-game.\n\nSettings are in `com.parallel53.criticalpath.cfg`: `Suggestions`, `Notify` and `MaterialUses`.",
        "background": (96, 30, 30),
        "ink": (255, 190, 90),
        "icon": [
            "................",
            ".##.............",
            ".##.............",
            ".######.........",
            ".######.........",
            ".....##.........",
            ".....##.........",
            ".....######.....",
            ".....######.....",
            ".........##.....",
            ".........##.....",
            ".........#####..",
            ".........######.",
            ".........#####..",
            "................",
            "................",
        ],
    },
    {
        "name": "Ljosgjord",
        "folder": "Ljosgjord",
        "version": "1.0.1",
        "description": "Why carry a torch when your belt can glow? Wearing Megingjord gives you the Dverger Circlet's light, so your head is free for a proper helmet.",
        "readme": "Ljósgjörð (\"light-belt\"): wearing the Megingjord gives you the Dverger Circlet's light, so you can wear a real helmet and still see in the dark. Only you see the light.",
        "background": (60, 50, 20),
        "ink": (255, 225, 120),
        "icon": [
            "................",
            ".......##.......",
            "...#...##...#...",
            "....#......#....",
            "......####......",
            ".....######.....",
            "##...######...##",
            ".....######.....",
            "......####......",
            "....#......#....",
            "...#...##...#...",
            ".......##.......",
            "................",
            ".##############.",
            ".##############.",
            "................",
        ],
    },
    {
        "name": "MenuModList",
        "folder": "MenuModList",
        "version": "1.0.1",
        "description": "Shows every loaded mod and the BepInEx version on the main menu, so you know what's running before you sail off.",
        "readme": "Shows a panel on the main menu listing every loaded mod, this one included, with its version and the BepInEx version. The panel is never taller than half the screen; a longer list scrolls.",
        "background": (32, 74, 58),
        "ink": (170, 235, 190),
        "icon": [
            "................",
            "................",
            "..##..########..",
            "..##..########..",
            "................",
            "................",
            "..##..########..",
            "..##..########..",
            "................",
            "................",
            "..##..########..",
            "..##..########..",
            "................",
            "................",
            "................",
            "................",
        ],
    },
    {
        "name": "SpeedBoat",
        "folder": "SpeedBoat",
        "version": "0.1.1",
        "description": "Full sail not full enough? Two extra sail speeds above Full, a fast reverse for docking in a hurry, and rowing speed you can tune. A label by the speed indicator shows the level.",
        "readme": "Press forward at Full sail for **+1** and again for **+2**: by default twice and three times Full's sail force. "
                  "Press back at reverse for **fast** reverse: by default twice the reverse rowing force. A label beside the ship's "
                  "speed indicator shows which level you're at, and stopping clears it. The extra speeds still "
                  "depend on the wind like normal sailing.\n\n"
                  "Rowing forward and in reverse stay at the game's speed unless you change them.\n\n"
                  "Settings are in `com.parallel53.speedboat.cfg`: `FullPlusOne`, `FullPlusTwo`, `FastReverse`, "
                  "`RowForward` and `RowBackward`, each a multiple of the game's force. "
                  "The person at the helm needs the mod; other players don't.",
        "background": (10, 50, 80),
        "ink": (120, 220, 255),
        "icon": [
            "................",
            ".......#........",
            ".......##.......",
            ".......###......",
            ".......####.....",
            ".......#####....",
            ".......######...",
            ".......#........",
            "..############..",
            "...##########...",
            "....########....",
            "................",
            ".##..##..##..##.",
            "#..##..##..##..#",
            "................",
            "................",
        ],
    },
    {
        "name": "DudeWheresMySpear",
        "folder": "DudeWheresMySpear",
        "version": "0.1.3",
        "description": "Dropped your spear in the tall grass again? Makes the sparkles on dropped items brighter, more plentiful and wider spread, so loot is easier to spot. Items you choose to ignore never sparkle and are never auto-picked up.",
        "readme": "Items lying on the ground give off a few faint sparkles. By default this mod doubles how many there are and "
                  "how long they last, makes them 1.5 times as big and as bright, spreads them 1.5 times as wide, and halves how fast "
                  "they drift, so they rise about as high as the game's. Only your "
                  "game changes; other players see the usual sparkles.\n\n"
                  "**Ignoring items**\n\n"
                  "Items on the ignore list never sparkle, and auto-pickup leaves them alone. You can still pick them up yourself. "
                  "To add an item, or take it off again:\n\n"
                  "- **Keyboard:** look at it on the ground, or point at it in the inventory, and press Ctrl+I.\n"
                  "- **Controller, inventory:** select it and press the right stick.\n"
                  "- **Controller, on the ground:** look at it, hold the button that also toggles auto-pickup (LB or LT, depending on your layout) and press the right stick.\n\n"
                  "When you harvest something you ignore, it stays on the ground until you pick it up.\n\n"
                  "Settings are in `com.parallel53.dudewheresmyspear.cfg`: `Count` (2), `Size` (1.5), `Lifetime` (2), "
                  "`Intensity` (1.5), `Spread` (1.5) and `Drift` (0.5), each a multiple of the game's. Changes take effect as soon as "
                  "you save the file, even mid-game, including on items already on the ground.\n\n"
                  "- `IgnoredItems`: the ignore list, separated by commas, such as `Bukeperries, Resin`. Use the names the game shows, or prefab names\n"
                  "- `ToggleKey`: the key that adds or removes an item (`I + LeftControl`)\n"
                  "- `ControllerToggle`: use the right stick for the same (on)",
        "background": (60, 40, 10),
        "ink": (255, 220, 90),
        "icon": [
            "................",
            ".......#........",
            ".......#........",
            "......###.......",
            "..#.#######.#...",
            "......###.......",
            ".......#........",
            "...#...#....#...",
            "..###......###..",
            "...#........#...",
            "................",
            ".....######.....",
            "....########....",
            "...##########...",
            "................",
            "................",
        ],
    },
    {
        "name": "ShutupPortal",
        "folder": "ShutupPortal",
        "version": "1.0.0",
        "description": "Silences portals by default: the sound when one activates and the hum while it's active. Both volumes are settings.",
        "readme": "Portals make a loud sound when they activate and hum while they're active. By default this mod silences both. "
                  "Only your game changes; other players still hear their portals as usual.\n\n"
                  "Settings are in `com.parallel53.shutupportal.cfg`: `ActivationVolume` (0) and `HumVolume` (0), each from "
                  "0 (silent) to 1 (the game's normal volume). A new `HumVolume` applies to portals that load after you change it.",
        "background": (40, 20, 60),
        "ink": (200, 150, 255),
        "icon": [
            "................",
            "................",
            "....#...........",
            "...##...........",
            "..###...........",
            "####....#....#..",
            "####.....#..#...",
            "####......##....",
            "####......##....",
            "####.....#..#...",
            "####....#....#..",
            "..###...........",
            "...##...........",
            "....#...........",
            "................",
            "................",
        ],
    },
    {
        "name": "BlueFlame",
        "folder": "BlueFlame",
        "version": "1.0.0",
        "description": "Campfires, hearths, torches, braziers, portals and crafting stations burn blue like the Standing Blue-burning Iron Torch by default, blue light included, and the teleport swirl turns blue too.",
        "readme": "By default, fires burn blue like the Standing Blue-burning Iron Torch, and their light turns the same blue. "
                  "Flames that use the game's colour-graded fire take the blue torch's own colours; other flames, sparks and glows "
                  "are tinted blue. Only your game changes; other players see their fires as usual.\n\n"
                  "Settings are in `com.parallel53.blueflame.cfg`, all on by default: `Fires` (campfires, hearths, bonfires, "
                  "standing and wall torches, braziers and other fires you refuel), `HeldTorch`, `Portals`, `TeleportScreen` (the swirl you see while teleporting) and `CraftingStations` "
                  "(forges, smelters, kilns, blast furnaces, ovens, cauldrons and other crafting and cooking stations). "
                  "The flashes and bursts of fire when you add fuel, craft or smelt turn blue as well; fireworks keep their colours. Restart the game after changing a setting. "
                  "Fire arrows, burning, enemy fire and lava are left alone.",
        "background": (15, 25, 60),
        "ink": (110, 190, 255),
        "icon": [
            "................",
            ".......#........",
            "......##........",
            "......###.......",
            ".....####..#....",
            "....#####.##....",
            "...##########...",
            "...####..####...",
            "..####....####..",
            "..###......###..",
            "..###......###..",
            "...###....###...",
            "....########....",
            "......####......",
            "................",
            "................",
        ],
    },
    {
        "name": "PincessBride",
        "folder": "PincessBride",
        "version": "0.1.2",
        "description": "Map pins for only what matters: dungeons, your portals, your boats, unlooted chests, boss runestones and a few ores. Dungeons you have been inside since they last reset turn grey.",
        "readme": "Pins things on your map as you come within 60 m of them (`Radius`). It pins only a short list, and each kind has its own switch:\n\n"
                  "- **Dungeons**: burial chambers, troll caves, sunken crypts, frost caves, infested mines and other dungeon entrances. "
                  "A dungeon is white until you go inside, then grey. If you use RossQoL with `DungeonRespawn` on, it turns white again once RossQoL's `RespawnDays` have passed since your visit and the boss of its biome is dead, which is when RossQoL rebuilds it. RossQoL never rebuilds a dungeon with something built inside, but this mod still turns it white.\n"
                  "- **Portals** you built, named with their tag. Renaming a portal renames its pin, and the pin goes when the portal does.\n"
                  "- **Chests** the world placed, not ones you built. The pin goes once the chest is empty. Chests inside dungeons (`ChestsInsideDungeons`) and buried chests (`BuriedChests`) are off by default.\n"
                  "- **Copper, silver, flametal, surtling fire holes, tar pits, leviathans and Mistlands giant skulls.** Ore pins go once the deposit is mined out. Silver only gets a pin when you have the Wishbone equipped and it reacts to that vein, or when you hit one yourself (`SilverNeedsWishbone`).\n"
                  "- **Mysterious rocks**, the ones that make a pet rock. The pin goes once you pick it up.\n"
                  "- **Vegvisirs**, the runestones that show you where a boss is, named with the boss, such as `Moder Vegvisir`. Ones inside dungeons get a pin too, once you come near them inside.\n"
                  "- **Boats** you have been aboard, where you left them. This works for every boat, and each one gets its own pin. The pin is hidden while you are on the boat, and goes if the boat is destroyed. If you delete it, it comes back the next time you use that boat.\n\n"
                  "Each kind has its own white symbol in its own colour, and the names use the game's own pin labels, so they look like pins you place yourself. Delete one with right-click and it stays deleted. "
                  "The pins are not written into your map data. The mod keeps a short list in your character save, one entry per world, so the pins follow your character to any computer and removing the mod removes them.\n\n"
                  "Settings are in `com.parallel53.pincessbride.cfg`: `Radius` (60), `ChestsInsideDungeons` (off), `BuriedChests` (off), `SilverNeedsWishbone` (on), one switch per kind under `Pins` (all on) and one colour per kind under `Colors`, plus `VisitedDungeon` (grey).\n\n"
                  "On a server, portal pins are checked against what your game has loaded.",
        "background": (60, 40, 20),
        "ink": (250, 220, 150),
        "icon": [
            "................",
            ".##############.",
            ".#............#.",
            ".#..#.....#...#.",
            ".#...#...#....#.",
            ".#....#.#.....#.",
            ".#.....#......#.",
            ".#....#.#.....#.",
            ".#...#...#....#.",
            ".#..#.....#...#.",
            ".#............#.",
            ".#.#.#.#.#.#..#.",
            ".#............#.",
            ".##############.",
            "................",
            "................",
        ],
    },
    {
        "name": "AreWeTameYet",
        "folder": "AreWeTameYet",
        "version": "0.1.2",
        "description": "Shows progress on the name plate for taming, such as Wolf (45%), young animals growing up, and breeding. Choose percent, time left or both, and see it from much farther away. Tame animals also stop pushing their heads through fences.",
        "readme": "Adds progress to the name plate of any creature being tamed, such as `Wolf (45%)`, and of young animals growing up. Aim at a creature to bring up its name plate, from up to 200 m away.\n\n"
                  "Taming progress appears once the creature has been fed. The time left allows for taming buffs on nearby players, and it stands still while the creature is hungry or alerted, because taming does too. An egg on the ground doesn't show its progress.\n\n"
                  "Tame animals show breeding in square brackets. `Wolf [1/3]` means one heart out of the three it needs, and `Wolf [45%]` means it's pregnant and 45% of the way there. For animals that lay eggs, that's the time until the egg.\n\n"
                  "Tame animals also stop pushing their heads through fences and walls. The game sends a wandering animal to a random spot, even one outside its pen, so it ends up with its head in the fence. "
                  "With this mod it picks a spot it can walk to and stops short of anything solid. Hanging banners count as walls, and it won't wander up stairs or ramps. Following, eating and fighting work as usual, so an animal can still go through a banner or up stairs to follow you or reach food.\n\n"
                  "Other players don't need the mod. In multiplayer, each animal is run by one player's game, so the wandering change only applies to animals run by someone who has the mod.\n\n"
                  "Settings are in `com.parallel53.arewetameyet.cfg`:\n\n"
                  "- `Enabled` (on)\n"
                  "- `Display`: `Percent` (default), `TimeLeft` or `Both`, such as `Wolf (45% 16:30)`\n"
                  "- `ShowGrowth`: show how close young animals are to full grown (on)\n"
                  "- `ShowBreeding`: show hearts and pregnancy on tame animals (on)\n"
                  "- `MaxDistance`: how far away you can see it, in metres, from 10 to 500 (default 200). The game only loads creatures in the area around you, so very high values gain nothing\n"
                  "- `AvoidWalls`: keep wandering tame animals away from fences, walls, banners and stairs (on)\n"
                  "- `PreferOutdoors`: tame animals prefer to be outside (on). Outside, they don't wander in under a roof. Inside, they walk out one at a time if there's an open way, such as an open door, so shut the door or gate if you don't want them out. Ones told to stay keep near their spot. Needs `AvoidWalls`",
        "background": (40, 60, 35),
        "ink": (245, 215, 140),
        "icon": [
            "................",
            "................",
            "....##....##....",
            "...####..####...",
            "...####..####...",
            ".#..##....##..#.",
            "###..........###",
            "###...####...###",
            ".#...######...#.",
            "....########....",
            "...##########...",
            "...##########...",
            "....###..###....",
            "................",
            "................",
            "................",
        ],
    },
]


def png_chunk(kind, data):
    return (struct.pack(">I", len(data)) + kind + data +
            struct.pack(">I", zlib.crc32(kind + data)))


def icon_png(mod):
    scale = ICON_SIZE // len(mod["icon"])
    rows = bytearray()
    for line in mod["icon"]:
        row = bytearray([0])
        for cell in line:
            row += bytes(mod["ink"] if cell == "#" else mod["background"]) * scale
        rows += bytes(row) * scale

    header = struct.pack(">IIBBBBB", ICON_SIZE, ICON_SIZE, 8, 2, 0, 0, 0)
    return (b"\x89PNG\r\n\x1a\n" + png_chunk(b"IHDR", header) +
            png_chunk(b"IDAT", zlib.compress(bytes(rows), 9)) + png_chunk(b"IEND", b""))


def changelog(mod):
    """The mod's CHANGELOG.md, which must have an entry for the version being packaged."""
    path = ROOT / mod["folder"] / "CHANGELOG.md"
    if not path.is_file():
        raise SystemExit("{} has no CHANGELOG.md".format(mod["name"]))
    text = path.read_text(encoding="utf-8")
    heading = "## {} (".format(mod["version"])
    if not any(line.startswith(heading) for line in text.splitlines()):
        raise SystemExit("{}'s CHANGELOG.md has no entry for {}".format(mod["name"], mod["version"]))
    return text


def package(mod):
    dll = ROOT / mod["folder"] / "bin" / (mod["name"] + ".dll")
    changes = changelog(mod)
    manifest = {
        "name": mod["name"],
        "version_number": mod["version"],
        "website_url": REPO + "/tree/main/" + mod["folder"],
        "description": mod["description"],
        "dependencies": [BEPINEX_PACK],
    }

    path = OUTPUT / "{}-{}-{}.zip".format(AUTHOR, mod["name"], mod["version"])
    with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED) as archive:
        archive.writestr("manifest.json", json.dumps(manifest, indent=2) + "\n")
        archive.writestr("README.md", "# {}\n\n{}\n".format(mod["name"], mod["readme"]))
        archive.writestr("CHANGELOG.md", changes)
        archive.writestr("icon.png", icon_png(mod))
        archive.write(dll, dll.name)

    print(path)


if __name__ == "__main__":
    names = sys.argv[1:]
    known = {mod["name"] for mod in MODS}
    if not names or any(name not in known and name != "--all" for name in names):
        sys.exit("Usage: package-mods.py <mod> [<mod> ...] | --all\nMods: " + ", ".join(sorted(known)))
    for mod in MODS:
        if "--all" in names or mod["name"] in names:
            package(mod)
