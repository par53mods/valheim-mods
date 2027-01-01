# Changelog

## 0.1.11 (2026-12-31)

- Fix: it suggested buying things a trader doesn't sell yet, such as eggs from Haldor before Yagluth is defeated. It now only says to buy an item once the trader has it for sale in your world.
- New suggestion: extra inventory space, when a trader has it for sale and you haven't bought it. It shows near the top once you have the coins on you or in chests nearby, and otherwise last, with the price.

## 0.1.10 (2026-11-30)

- Fix: after a boss, the next biome's guidance could go missing. The suggestions now give each kind of goal a place before any one repeats, so a new biome shows its ore, its next key step and a better food together. Your latest discovery no longer takes every place.
- Fix: a key step that waits on a boss drop, such as the Ashlands longship needing the Queen's majestic carapace for the artisan press, was dropped silently. Boss drops now say which boss drops them, and a key step always names what's missing.
- A station upgrade now says what the next level crafts, such as ceramic plate and shield core for the artisan press.
- Food suggestions show a second food when the best one is held up by something else, such as a cauldron upgrade.
- New key steps:
  - Black Forest: the cultivator, the portal and the cart.
  - Mistlands: the ballista.
  - Ashlands: the shield generator, the stone portal (ore and metal can go through), the battering ram for charred fortresses and the blackwood stakewall.
- Fix: food that needs carrots, turnips or onions was dropped silently, since those are only grown. They now say to grow them from seeds with the cultivator.
- Trinkets: the mod suggests the latest trinket that beats the one you have. Eitr trinkets if you wear mostly mage armor, otherwise ones that restore health or stamina, add armor or raise a skill.
- Flametal ore now says to mine flametal ore rocks and lava leviathans in the Ashlands.
- Boss armor targets are higher: the base set made in that boss's biome, or the set before it fully upgraded. For example, 42 for Bonemass (iron) and 96 for the Queen (carapace).
- If you wear mostly mage armor, the Queen, Fader and Fimbulbringer use lower mage armor targets, and armor suggestions stick to mage pieces. Otherwise they leave mage armor out.

## 0.1.9 (2026-11-24)

- Fix: a station upgrade the game hadn't shown you yet was never suggested, such as the Black forge vise, which only shows once you have a mechanical spring. It now suggests the first thing to make for it, such as the mechanical spring at the artisan table, or the Grinding wheel's sharpening stone at the stonecutter. When it waits on a material you haven't found yet, such as chain for the Forge bellows, it says where to look, from your current biome's list or an earlier one's.
- Fix: comfort suggestions skipped pieces the game hadn't shown you yet, such as the Dragon bed, which only shows once you have iron nails. They now suggest the first thing to make for them.

## 0.1.8 (2026-11-20)

- Pieces now say they're built with your hammer, which tab they're on and, when it isn't the workbench, which station they need nearby, instead of "Build at Workbench", which read as if the workbench made them. The Sap extractor also says it goes on a Yggdrasil root.
- The panel hides while a chest or other container is open, so it no longer covers the container's window.

## 0.1.7 (2026-11-19)

- Guides you through the Mistlands: the Wisplight, Black forge, Sap extractor, Eitr refinery, Galdr table and feather cape, in that order, each as its next step.
- Guides you through the Ashlands (the Ashlands longship, Black forge vise, flametal and Ash cape) and the Deep North (gold, Black forge metal cutter and Deep North cape) the same way.
- Guides you through the Meadows, Black Forest, Swamp, Mountains and Plains too, such as the forge, smelter, charcoal kiln and Karve, the longship, the wolf cape, and the artisan table, blast furnace and black metal axe.
- Knows which tool more materials need: the iron pickaxe for obsidian, the black metal axe for Yggdrasil wood, the black metal pickaxe for black marble and flametal ore, dynamite for gold veins, and the swamp key for iron scrap. Those for later biomes open up once you've beaten the boss before that biome.
- Where the game has another source, the hint says so, such as shipwrecks and old furniture for fine wood or loose tin on the shore.
- Fix: iron goals waited on iron ore and stayed hidden until you'd smelted some iron. They now plan from iron scrap in Sunken Crypts, or from whichever ore you've already found.
- Items only a trader sells say who to buy them from.
- Suggests the strongest healing and stamina meads you can make when you carry none as good.
- Fix: the feather cape and other gear that also lists an upgrade-only part never appeared, because the mod counted that part as needed. Normal crafting doesn't use it.
- Sap counts as collected by a Sap extractor, and fuel counts as an ingredient, such as the Eitr refinery's sap. The Frost kiln's frozen fuel counts as made from ice.
- When a goal, food or item for the boss waits on a material you haven't found yet, it names the material and where to look, from your current biome's list or an earlier one's. Creature names come from the game. Before, those goals were left out without a word.
- Suggests crafting stations you know how to build but haven't, and extensions for stations elsewhere that you've never built.
- By default, the first time you pick up a material, a message and the panel say what it's used for. The `MaterialUses` setting turns this off.
- No longer suggests every weapon and tool you know but haven't made. Weapons, shields and arrows still appear when they help against the next boss.
- For the Queen, suggests collecting the Sealbreaker Fragments you're still short of (9 make the Sealbreaker) and where to look, once your armor is ready. Before, it only listed the Sealbreaker itself.
- For Fader, lists the 3 bells to bring and suggests collecting the Bell Fragments you're short of (3 make a bell), once your armor is ready. Before, it listed nothing to bring.
- Adds the Deep North boss after Fader: 3 hateful blood from Black Ice cores, frost resistance, and an armor target of 108. Before, it fell back to a generic entry that named the wrong item.

## 0.1.6 (2026-11-14)

- Suggests extensions that a crafting station near you is still missing, if you know how to build them, such as the one a forge needs for its next level. Each says which level it brings the station to.

## 0.1.5 (2026-11-09)

- Description and readme wording: they no longer promise it never suggests anything you don't need, or the most survivability for the least time. The armor target is described as a level the mod sets for each boss. No gameplay changes.

## 0.1.4 (2026-11-09)

- The panel steps aside while you split a stack.
- With a chest open, the panel stays on screen.
- When the next boss calls for a resistance you don't have, the panel says so and won't call you ready. For Moder that's frost resistance, which also keeps out the Mountains' cold.

## 0.1.3 (2026-11-06)

- Description fix: CriticalPath reminds you to find the boss's altar and says which kind of Vegvisir to look for. It never marks the altar or reveals where it is.

## 0.1.2 (2026-11-06)

- New description and an up-to-date README. No gameplay changes.

## 0.1.1 (2026-11-03)

- Keeps food, harvest and comfort suggestions once you're ready for the next boss, instead of showing only the boss line.
- Suggests finding the boss's altar (via its Vegvisir) last, once everything else is ready.
- The panel sits below QuickStackStore's button.

## 0.1.0 (2026-11-03)

- First release: suggests the next step towards better tools, food and just enough armor for the next boss.
