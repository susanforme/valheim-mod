# 恐惧裂隙本地版

本地移植基于 Ketanol 的 DreadRifts 0.1.23。单机、开房及专服均安装 BepInEx、Jötunn、ValheimCommon 1.0.0、YamlDotNet 16.3.1 和 DreadRifts 0.1.24。各端版本须一致，请移除同名原版 DLL。

语言跟随游戏，简繁中文共用中文，其他语言显示英文。远征菜单快捷键和特效强度仅影响本机。世界数据由房主或专服保存。原作者说明保留如下。

# DreadRifts

**Choose your arena. Survive the waves. Return for more.**

This release continues under the **DreadRifts** name. It uses the same saved expeditions, gates and keys as previous builds, including Still a Viking? 0.1.10.

**By Ketanol · Version 0.1.23 · Early release**

Build a rift gate and enter a sequence of PvE arena trials across Valheim's biomes. Fight enemy waves, defend an altar, defeat bosses and bring your expedition's loot home.

The interface supports **English and Chinese**. Other languages use English.

## Ashlands arena preparation — 0.1.23

Ashlands candidates are sampled directly in the southern region. New arena sites no longer require an already flat, lava-free footprint: a saved local foundation levels the floor, raises shallow shore edges and clears the lava mask inside the reserved arena. The centre must be dry Ashlands land and the footprint must remain in the biome, outside deep water, important locations, existing arenas and player property. Already generated footprints remain excluded; the patch does not clear existing homes.

The site reservation is saved before the new foundation can be prepared. Terrain tiles are processed individually. Existing prepared arenas and fortress placement keep their previous terrain rules.

Search stops after 90 seconds or its candidate budget. The expedition menu then offers **Retry arena search** and **Leave**; retry uses a different sequence of points. Search rejection details remain in the log. No game launches or tests; real-world placement requires user verification.

## Fortress preservation hotfix — 0.1.22

Loading or updating an existing fortress no longer reruns site clearance or terrain levelling. Recovery waits for the native world objects, keeps live furniture in place, and restores only surviving packed objects after the fortress walls and floors are ready. Missing objects are not recreated from an old inventory snapshot.

New placement clears only recognized natural vegetation, trees, logs and mineable rocks without player provenance. Player structures, containers, equipment and items are excluded from clearance. An overlapping structure or container stops new placement with an explanation, before the ground is changed. Existing homes are never automatically moved outside the site.

Back up the native world and DreadRifts world data together. This fix prevents destructive clearance; it cannot recreate already deleted items. Compiled against Jotunn 2.30.1 with zero errors/warnings. No tests or game launches. User verification precedes public release.

## World loading hotfix — 0.1.21

World entry no longer waits for expedition synchronization or a missing arena checkpoint. A character can load at the normal native spawn point while the next biome arena is prepared in the background. Arena transfer waits for its floor to be ready. Known arena death timers remain in effect. Delayed synchronization is now logged.

Compiled against the installed Jotunn 2.30.1. No game launches or tests.

## Independent fortress gates — 0.1.20

Each of the two exterior gates now has independent open/closed state. Two stationary controls serve each gate, one on either side: four controls in total. A control affects only its own gate and remains reachable while the door is raised. Hover text says whether the selected gate will open or close.

Gate state synchronizes through the fortress network object and is saved with the native world. Existing fortresses inherit their previous shared state until each gate is operated separately. The server checks distance to the selected gate's controls. Existing owner access rules remain.

Compiled with zero warnings and errors. No tests or game launches; control reachability and animation still require in-game verification.

## Automatic site preparation — updated in 0.1.22

The blueprint levels a new site after clearing recognized natural obstacles. It preserves player property and refuses placement over existing buildings or containers. The former 0.1.19 behavior that removed structures or moved belongings outside the circle is no longer used. Ward, player and fortress-overlap protection remains. Previously prepared ground is left unchanged during fortress recovery.

## Fortress update — 0.1.18

- Placement errors no longer get overwritten by a misleading “preparing ground” message. Accepted placement, terrain waiting and completion have separate messages.
- Terrain preparation reuses an existing native terrain compiler and reports blocked preparation instead of waiting silently.
- Moving or packing a fortress now includes supported player structures, furniture, chests with their contents and loose items inside its footprint. They retain their native object data and relative placement; inventories are not copied into replacement items.

The contents remain tied to **the same world**; a blueprint is not a cross-world house export. Other players and creatures must leave. Portals, wards, vehicles, gravestones and objects with unsupported custom scripts block relocation. Pieces outside the footprint do not move. The new site must be separate from the old site. Only recognized natural obstacles at the new site are cleared automatically. In multiplayer, relocation pauses if another client still owns a furniture/container object; there is no forced ownership transfer. This currently limits decorated-fortress relocation on dedicated servers.

Rebind your bed after moving. Native production and fuel timers can account for elapsed world time after unpacking. Previously levelled ground is not restored. Keep the mod installed while a fortress is packed; its contents depend on both the native world save and DreadRifts world data. Back up both before your first trial of this new feature.

Compiled with zero warnings and errors. **No tests or game launches were performed.** Relocation, recovery and multiplayer behaviour still need in-game verification; compatibility with every mod is not claimed.

## Service arch update — 0.1.17

- Lowered the service veil top below the upper window tier.
- Removed decorative runes and the uneven sampled outline.
- Moved functional service icons above the middle, with captions centred below them.
- Fit captions to the projected opening width while retaining wall occlusion and text rendering after post-processing.
- Included the author's arena combat screenshot and service-arch concept artwork.

Compiled successfully with zero warnings and zero errors. No tests or game launches; the final in-game appearance has not been checked.

## Expedition update — 0.1.16

- Hold **E for 5 seconds** at an ally's rescue marker. Damage or stepping away interrupts the rescue. The existing 60-second respawn and wave-clear release remain.
- Battle reports show observed direct damage, kills, rescues, deaths and round loot, with playful titles.
- Choose one of up to three random personal perks after a won round. Perks work during arena combat, stack up to five times per type and reset on defeat. Selection does not force a popup.
- Infernal boss rewards: **Legendary 100%, Mythic 80%, Ancient 50%**, rolled independently; no guaranteed Epic item. Other difficulties retain their rates. Already delivered rewards are not rerolled.
- A cyan **Shop** arch sells random weapons and armour for **300 coins** each, and a **Charred Fortress Blueprint for 2,000 coins**. All party members may spend shared resources. The exact debit is shown before confirmation; resource value above the price returns as coins to the warehouse. Deliveries go to the buyer's personal chest.
- Equipment rarity in the shop is Epic, Legendary, Mythic or Ancient, at **25% each**. Its base item tier follows the highest defeated world boss through the installed EpicLoot tables. Equipment purchases require an EpicLoot version supporting all four rarities.
- Resource exchange values in coins per unit: Wood/Stone 1; Coal/Resin 2; Leather Scraps 3; Deer Hide 4; Troll Hide/Iron 10; Copper 8; Silver/Black Metal 15; Flametal 25. Coins are taken from the buyer's inventory, other resources from the shared warehouse.
- The new shop occupies the adjacent entrance-side opening; newly planned waves use the remaining eleven combat openings. Existing wave tickets can finish normally.

### Portable fortress

Withdraw your blueprint from the personal chest and use it from your inventory **outside the arena**. Left click confirms a site, the mouse wheel rotates it, and right click or Escape cancels. The preview circle marks the terrain that will be flattened. Choose dry land within 45 m. The confirmed site is cleared and levelled automatically as described in the 0.1.19 section above.

The native **CharredFortress** is copied without its central tower, enemies, spawners, treasure or summon altar. Gate mechanisms on both sides raise and lower the exterior doors. One purchased blueprint permits one deployed fortress; placement consumes the item without further material costs. These fortress pieces cannot be dismantled with the hammer or harvested for materials.

The owner uses the stone pylon to **move** the fortress or **return its blueprint**. A move permit lasts 30 minutes; the old fortress stays until the replacement is committed. The old and new footprints must be separate. Supported furniture, player structures, chest inventories and loose items inside the footprint move with it, subject to the 0.1.18 limitations above. Previously levelled terrain remains level. Returned blueprints go to the owner's inventory and retain their purchase identity.

**Build status:** compiled against installed game references. No tests, game launches or in-game visual/performance checks were performed for this release.

## Performance update — 0.1.15

- Expedition saves run in the background; enemy arrivals reuse the persisted wave plan instead of saving the whole expedition per creature.
- The native chest window displays 48 slots per page, with arrows beneath the container. Warehouse capacity is still unlimited. Take All and Stack All work across every page.
- Consecutive transfers share a character checkpoint and allow the next independent item to move while the preceding receipt awaits confirmation. A reserved stack becomes available after confirmation.
- Service veils cover the complete black opening backing; native stone masks their silhouette. Icons remain dimly visible during battle. Upgrades are green, repair gold, health red and storage purple.

Native disk/cloud character saves can still cause a brief pause. This build has been compiled, but gameplay appearance and FPS have not been measured.

## Features

- Eight biome stages, from Meadows to Deep North, with ten levels per stage.
- Enemy waves, altar defence, elite encounters and boss fights.
- Three difficulty settings, party scaling and readiness controls.
- Buildable gates, a gate guardian and reusable keys bound to their original gate.
- Shared expedition storage, personal rewards and repairs between battles.
- Saved expedition progress and individual departure and re-entry.
- A matching, permanently open gate inside the arena provides the return route.

The new round-by-round enemy count and star progression applies only to **Meadows and Black Forest**. Mountains and Plains also include the difficulty-specific enemy changes described below.

Fallen participants wait up to **60 seconds**, watching living allies (← / → switches targets). An ally clearing a wave or completing the level releases the remaining wait automatically. Arena music follows preparation, combat and boss phases and uses the normal game music volume.

## Installation

Use Thunderstore Mod Manager or r2modman to install DreadRifts and its dependencies:

- [BepInExPack Valheim 5.4.2350](https://thunderstore.io/c/valheim/p/denikson/BepInExPack_Valheim/).
- [Jotunn 2.30.0](https://thunderstore.io/c/valheim/p/ValheimModding/Jotunn/).

Install the **same DreadRifts version on the server and every player's client**. Epic Loot is optional.

For manual installation, install the dependencies first, then copy `plugins/DreadRifts/DreadRifts.dll` from this ZIP into `BepInEx/plugins/DreadRifts/`. Replace an existing DreadRifts DLL rather than keeping a second copy.

## Getting started

1. Defeat Eikthyr in the normal world to unlock the first trial stage.
2. Build the gate using the hammer's **DreadRifts** category near a workbench. It costs **60 Stone, 40 Wood, 10 Bone Fragments and 2 Surtling Cores**. Allow enough level ground for the gate and its entrance.
3. Approach the gate, defeat its guardian and collect a key. Each participant needs their own key for these gates.
4. Interact with the gate and choose a difficulty to open it. Walk through the doorway and into the rift at the back to enter the arena. Opening the doors alone does not send anyone inside.
5. Stand together in the green floor circle for three seconds to start battle. Leaving cancels the countdown. Enemy loot enters shared storage automatically as it drops during battle; gather in the purple central circle to advance without a menu confirmation. **F8** opens expedition controls and storage.

To leave **between levels**, turn back toward the open gate behind the arrival point and walk into its rift. Returning does not require a key. You can later re-enter through the original outside gate with its key and continue the expedition. Departure during combat is unavailable.

Later biome stages also require the corresponding world boss victory and completion of the preceding expedition stage.

## Service arches and ballistas

The existing wall arches near the entrance now contain upright magical veils with service icons and captions:

- **Green — Upgrades:** open the six-slot ballista shop.
- **Gold — Repair:** restore equipment durability; the old forge is removed.
- **Red — Health:** restore health up to your current maximum; the old healing pylon is removed.
- **Purple — Warehouse:** open shared unlimited storage in the native chest interface; replaces the physical shared chest. Personal rewards retain their separate chest.

Arch labels bypass world blur and bloom, and are hidden behind walls or when viewed from the rear. Decorative rune borders were removed in 0.1.17.

Every new round grants **10 minutes of Rested**. A longer existing effect is preserved. Reconnecting does not restart this timer.

Approach the arch and press **E**. Services are lit and usable between battles, including preparation; during combat they go dark and stop accepting interactions.

Each ballista costs **100 normal Coins** from the buyer's carried inventory. Six ballistas are available per expedition, for **600 Coins total**. Purchases belong to the whole party and persist across levels, biome travel and reconnection. Six fixed mounts are placed along the upper perimeter, three on each side, facing inward. Purchased ballistas are restored on the current arena's matching mounts.

**Ballistas target only expedition enemies. They cannot damage players or their summoned/tamed creatures, including accidental bolt collisions.** They fire only during combat, use automatic ammunition and have a four-second shot cooldown. Purchase reservations prevent simultaneous buyers from paying for the same slot. The standard chest transfer receipt system saves the coin debit before completing the purchase.

## Personal equipment rewards

Completing an arena biome's boss grants Easy/Viking participants one Epic item, with independent Legendary rolls of 5%/50% and Mythic rolls of 1%/15%. Infernal instead grants one Legendary item, plus independent Mythic (80%) and Ancient (50%) rolls, without an Epic item. Weapons and armor come from the installed EpicLoot boss-tier tables for the completed arena biome, with actual EpicLoot enchantments.

EpicLoot must be loaded and configured on the host/server for equipment generation. Rewards remain pending if it is unavailable; they are not replaced with lower-rarity items. Existing personal boss-reward records automatically receive this equipment addition once, including records whose old contents were already withdrawn. Old items remain intact. Ordinary rounds do not grant this boss reward.

## Loot collection and performance — 0.1.14

New loose drops created inside an active arena go directly to shared storage, including environmental drops. Items manually discarded by players have a persistent exclusion marker. Old unmarked drops are not guessed to be loot, so items discarded before this update are preserved. Collection continues during combat. A single message after the round reports the total number of item units collected for that round, instead of a message for each drop.

Warehouse transfers update the displayed rows as soon as the server accepts them. Unchanged inventories no longer download every page on each poll. Character checkpoints retain native durable saves, cloud handling and backups, but do not regenerate minimap data or synchronize achievements for every transfer. The normal saving indicator can still appear; disk/cloud/network latency is not eliminated.

The update also removes repeated full-world scans for loot and ballistas, caches terrain validation briefly, limits simultaneous loot-flight effects, and fixes repeated arena music and particle errors. No in-game FPS measurements were performed.

## Warehouse

The warehouse uses Valheim’s native chest window, with the normal item tooltips, drag-and-drop and stack-splitting dialog. Storage grows automatically and has no fixed slot cap. Matching resources, including previously stored single-unit drops, are consolidated in small batches. After a defeat, attempting to withdraw explains the recorded biome and level needed to unlock the warehouse. Withdrawals fill compatible stacks already in your inventory, including when every slot is occupied. Take All withdraws what fits; Stack All deposits matching carried items in batches. Equipped items and gate keys stay with you. The separate quick resource command also protects hotbar items.

## Configuration and release status

The configuration file is `BepInEx/config/ketanol.dreadrifts.cfg`. It includes the expedition menu key, which defaults to F8, and a local effects intensity setting.

This is an **early release**, compiled against the installed Valheim assemblies. Version 0.1.23 compiled with no warnings or errors. No automated tests, game launches or multiplayer playthroughs were performed for this update; the updated loot, warehouse and performance behavior still require in-game verification.
