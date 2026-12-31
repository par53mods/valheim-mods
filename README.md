# parallel53's Valheim mods

BepInEx mods for Valheim, published on Thunderstore under `parallel53`.

| Mod | What it does |
|---|---|
| [ChestSalvage](ChestSalvage) | Regret that pile of old troll leather? A Salvage button on chests breaks the gear inside back into materials, shows the haul first and asks before anything is destroyed. |
| [BrightBlueDeer](BrightBlueDeer) | Odin's paint bucket: deer turn electric blue, crows gold, boars pink, bears bright green, wolves turquoise and necks violet. Only you see the makeover; every colour is yours to pick. |
| [QuickStackStore](QuickStackStore) | One button sends your materials into nearby chests that already hold them, and names anything that didn't fit. Cooked food, meads, equipped gear and your hotbar stay with you by default. |
| [CriticalPath](CriticalPath) | A pocket strategist for the inventory screen: suggests what to work towards for the next boss, and the key steps through each biome. |
| [Ljosgjord](Ljosgjord) | Why carry a torch when your belt can glow? Wearing Megingjord gives you the Dverger Circlet's light, so your head is free for a proper helmet. |
| [MenuModList](MenuModList) | Shows every loaded mod and the BepInEx version on the main menu, so you know what's running before you sail off. |
| [SpeedBoat](SpeedBoat) | Full sail not full enough? Two extra sail speeds above Full, a fast reverse for docking in a hurry, and rowing speed you can tune. A label by the speed indicator shows the level. |
| [DudeWheresMySpear](DudeWheresMySpear) | Dropped your spear in the tall grass again? Makes the sparkles on dropped items brighter, more plentiful and wider spread, so loot is easier to spot. Items you choose to ignore never sparkle and are never auto-picked up. |
| [ShutupPortal](ShutupPortal) | Silences portals by default: the sound when one activates and the hum while it's active. Both volumes are settings. |
| [CarelessWisp](CarelessWisp) | Lets you upgrade the Wisplight at the workbench. Each level clears mist farther around you and thins the Mistlands fog, and it works from your inventory without being equipped. All of it is configurable. |
| [BlueFlame](BlueFlame) | Campfires, hearths, torches, braziers, portals and crafting stations burn blue like the Standing Blue-burning Iron Torch by default, blue light included, and the teleport swirl turns blue too. |
| [PincessBride](PincessBride) | Map pins for only what matters: dungeons, your portals, your boats, unlooted chests, boss runestones and a few ores. Dungeons you have been inside since they last reset turn grey. |
| [AreWeTameYet](AreWeTameYet) | Shows taming progress on the name plate, such as Wolf (45%), how close young animals are to full grown, and breeding. Choose percent, time left or both, and see it from much farther away. Tame animals also stop pushing their heads through fences and walls, and prefer to be outdoors. |

## Building

Each mod has a `build.sh` that runs its tests (where it has them), compiles it with
Mono's `csc` against an installed copy of Valheim and BepInEx, and copies the DLL
into `BepInEx/plugins`. The scripts expect the Steam install on macOS; change
`GAME_DIR` at the top for another location.

`package-mods.py <mod> ...` builds the named mods' Thunderstore zips from the compiled DLLs (`--all` for every one).

## License

MIT, see [LICENSE](LICENSE).
