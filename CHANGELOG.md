## 1.10.2.10 - Morgott's fork: items stored directly in backpack count as known

- Items picked up directly into an equipped backpack now register as known and unlock crafting recipes (`Patches/Inventory.cs`, upstream PR #213).

## 1.10.2.9 - Morgott's fork: tooltip shows the contents weight change

- Backpack tooltips show the Weight Multiplier as a "Contents weight" row (e.g. −50%), localized via the new key `adventurebackpacks_contents_weight` (English + Russian) (`Patches/ItemDrop.cs`).

## 1.10.2.8 - Morgott's fork: backpacks look and move like vanilla capes

- Every own backpack (modern and classic models) renders with the game's `Custom/Creature` shader and vanilla CapeDeerHide values (`_Cull 0`, `_TwoSidedNormals 1`, `_AddRain 1`, `_Glossiness 0.12`, no metal) instead of the AssetRipper stub `DoubleSided/Standard/Standard DS` (albedo only, back faces culled): normal maps, wetness and both sides of straps and flaps now show (`Features/ShaderSwap.cs`). Textures keep Point filtering like the vanilla capes.
- Modern models' skin weights fixed in `tools/build_bundles.py`: Jaw/Head weights moved to Neck (the pack no longer follows head turns), left side mirrored from the authored right side and the shoulder pair split by vertex x, so both straps follow their own shoulder (SM_Backpack_01 LeftShoulder 136 -> 1108 verts, RightShoulder 1678 -> 1268).

## 1.10.2.7 - Morgott's fork: auto store merges into your own stack first

- Picking up an item the equipped backpack also holds tops up your inventory stack of it when that stack has room; the backpack takes it only when the inventory stacks cannot hold the pile (`StoreToBackpack.ShouldStoreToBackpack`). Before, every such pickup went to the backpack.

## 1.10.2.6 - Morgott's fork: Meadows satchel bone trim

- The Meadows satchel's bone trim and toggle no longer read as white patches on the worn pack: the bone material (vanilla bone-fragment texture) is tinted to vanilla worn-bone albedo (`tools/build_bundles.py` `TINTS`).

## 1.10.2.5 - Morgott's fork: Morgott.Core 0.5.0

- Built against Morgott.Core 0.5.0 (was 0.3.0); no behaviour change.

## 1.10.2.4 - Morgott's fork: dock check through Morgott.Core

- The external dock check (`Supports("panel.dock")`) goes through `Morgott.Core.Theme` (soft dependency) instead of reflection on the removed `RuneSkin.API`; Morgott.UI docks the panel.

## 1.10.2.3 - Morgott's fork: backpack panel per-frame cost

- The open backpack panel no longer builds a weight string or does reflection per frame: TMP text setters bound once, weight written only when it changes, root canvas cached, SetActive only on a real state change.

## 1.10.2.2 - Morgott's fork: Valheim 1.0.21 rebuild

- Rebuilt against the Valheim 1.0.21 game references; no code change.

## 1.10.2.1 - Morgott's fork: toolchain migration

- Built with .NET SDK 10.0.403 / C# 14 against the game's own BepInEx/Harmony references; no behaviour change.

## 1.10.2.0 - Morgott's fork: backpack panel built at load

- The backpack panel is created while the inventory is closed (behind the spawn's loading screen) instead of in the first inventory open: this mod's share of the first open 26 -> 10 ms (RuneSkin harness rp-open-cold).

## 1.10.1.0 - Morgott's fork: backpacks work again

- 1.10.0.0 rebuilt the backpack bundles from upstream 2.4.6, whose prefabs still carried Vapok's ids
  (`$vapok_mod_item_*`). The fork's code and translations use `$adventurebackpacks_item_*`, so no worn backpack was
  recognised (no backpack panel, `ABAPI.IsBackpackEquipped` false, no carry bonus) and the names showed as
  `[vapok_mod_item_backpack_meadows]`. `tools/build_bundles.py` now renames the ids and every bundle was rebuilt.

## 1.10.0.0 - Morgott's fork: Ashlands and Deep North backpacks, new models, crafting from the backpack

Ported from Vapok's Adventure Backpacks 2.4.6 (telemetry, container tabs and HD texture packs left out).

- New backpacks: Cinderward Pack (Ashlands, Black Forge 3: heat resistance per level, Ashen cape stamina bonuses,
  fire resistance from level 3) and Frostbound Haversack (Deep North, Black Forge 4: Moose Hide cape stamina bonuses,
  at level 4 an adrenaline bar that fires "Second Wind Effect" when full). Both drop from their biome's creatures and
  bosses. Translations for 35 languages.
- New models for all biome backpacks. "Model Style" per backpack (local, restart) switches back to the original
  models (Classic). Every bundle is compressed to the game's texel density: the classic models keep this fork's
  textures, capped at 256 px (Mistlands and Plains shipped 2048 px maps), and the shared particle texture is 128 px.
  The bundles take about a third of the space they did.
- Upgrader idols: each biome backpack takes its biome's idol (Upgrader0Armor..Upgrader7Armor) at an upgrader station,
  like vanilla armor.
- "Armor Per Level" (default 1) and "Scale Speed Modifier By Level" per backpack. Armor no longer counts twice:
  vanilla already adds the per-level armor for every level above 1.
- Plains backpack: frost resistance from level 1 (was 3). Mistlands backpack: demister from level 2 (was 4).
- Crafting and building use the materials in the equipped backpack; the requirement list shows "available/required".
  Crafted items go into the backpack when the inventory is full. Settings in section "Automation" (local): enable,
  output to backpack, consumption priority, leave one item in the backpack, total ingredient count. Replaces the
  transpilers that kept an equipped item out of the recipe count; equipped items still never count or pay.
  API: IsCraftFromBackpackEnabled, IsCraftingContextActive, SuppressNativeCrafting/UnsuppressNativeCrafting.
- Pickups go into the backpack when it already holds that item, or when the inventory is full ("Enable Auto Store to
  Backpack", "Enable Inventory Overflow To Backpack"). Only whole stacks move, and never while the inventory is open.
- Backpack tooltip: armor, the damage modifiers it grants, and on the worn backpack the open and quickdrop keys.
- A full backpack keeps its contents when the player dies, when a tombstone or networked chest is looted (the items
  move on the owner's answer, after TakeAll returned) and when it is put on or taken off an armor or item stand.
  The move protection is now a counter, so nested moves no longer switch it back on early.
- API: IsBackpackOpen, GetEquippedBackpackInventory, GetBackpackInventory, GetAllBackpackInventories (and Try
  variants), WouldStorePickup. BackpackDefinition: ArmorPerLevel, ScaleSpeedModByQuality.
- Quick transfer is unchanged: backpack <-> inventory without a chest; with a chest, backpack and inventory each
  move to the chest, chest -> inventory (overflow into the backpack).

## 1.9.15.0 - Morgott's fork: backpack panel always available, gamepad, docking API

- The backpack has its own panel whenever the inventory is open and a backpack is worn, with or without a chest
  ("Open with Inventory"; the hotkey toggles it). With a chest open, chest, backpack and inventory are all usable.
  The backpack is no longer shown in the chest panel, so it is never shown twice. Unequipping it or closing the
  inventory closes the panel and cancels a drag from it.
- Shift-move and right-click quick transfer: backpack <-> inventory without a chest; backpack -> chest,
  chest -> inventory (overflow into the backpack) with one. Dragging from the backpack works without a chest.
- The panel no longer hides the crafting panel: it is placed in free space next to the vanilla panels. Only when a
  chest is open and nothing is free does it take the crafting panel's place (hiding it) as before.
- Gamepad: the panel is a regular inventory group (LB/RB), with selection, take all/stack all hints, transfer and
  the drag icon.
- API: GetBackpackPanel, GetBackpackGrid, GetBackpackPanelInventory, IsBackpackPanelOpen, event BackpackPanelCreated.
  A layout owner that docks the panel (RuneSkin "panel.dock") positions it; Adventure Backpacks then leaves it alone.
- Unequipping the backpack no longer closes an open chest.

## 1.9.14.11 - Morgott's fork: version bump, no code change

## 1.9.14.10 - Morgott's fork: reproducible build (SourceLink off), no code change

## 1.9.14.9 - Morgott's fork: backpack panel weight and tooltips on screen

- The backpack panel next to an open chest shows its weight box at its left edge; at the right edge of the screen it
  was cut in half. Item tooltips of that panel stay on screen.

## 1.9.14.8 - Morgott's fork: wide backpacks fit their panel

- A backpack configured wider than 8 columns no longer has its outer columns cut off: the container panel (and the
  backpack panel next to an open chest) widens by one slot per extra column, and a container that fits gets the
  normal width back.
- The backpack panel next to an open chest sits where the crafting panel is, as intended; it used to cover the
  player inventory.
- Changing a backpack's size in game (Configuration Manager) no longer freezes the game when the backpack holds
  items: the resize re-entered itself through the backpack weight update.

## 1.9.14.7 - Morgott's fork: backpack hotkey in inventory, door key world level

- The backpack hotkey works while the inventory is open: it opens the backpack (or the backpack panel next to an open
  chest) and closes it again. It used to do nothing until the inventory was closed.
- Doors check the world level of a key carried in the backpack, as vanilla does for keys in the inventory. A backpack
  key of too low world level used to open the door. (port of upstream 2.1.13)

## 1.9.14.6 - Morgott's fork: backpack effects fixed, lighter textures

- A newly crafted backpack gives its status effect (carry bonus, speed, resistances) right away instead of only after
  a relog. The frost resistance effect now carries the frost resistance it names. (port of upstream 2.0.10)
- Water and cold resistance only protect the player wearing the backpack. They used to switch rain and cold off for
  the whole world, so fires kept burning in the rain and buildings took no rain wear. Rain no longer wets the wearer,
  a Cold the wearer already had goes away without a message loop. (port of upstream 2.1.9/2.1.10)
- Backpack textures now match the texel density of vanilla gear, and the unused 4096 mip level of the Mistlands and
  Swamp textures is gone. The DLL shrinks from 47 MB to 11.4 MB; backpacks look the same in game.
- Licensing: original contributions by Morgott are now offered under CC BY-NC 4.0 (see `CONTRIBUTOR-LICENSE.md`).
  Vapok's code and psionprime's HD assets keep their MIT terms, and earlier MIT grants stay valid.

## 1.9.14.5 - Morgott's fork: support code rewritten as own implementation

- The support library vendored in 1.9.14.4 is gone. Everything it did is now the fork's own code on top of Jotunn and
  vanilla APIs: logging, config sync, recipes and drops (Jotunn `CustomRecipe`), per-item backpack data (vanilla
  `ItemData.m_customData`) and bone/shader handling for the backpack models. Backpack contents, prefab names, costs,
  drops and config keys are unchanged.
- API: `GetBackPackDefinitionFromComponent` returns the definition for backpack items instead of always failing.
- ConfigurationManager: the recipe cost and drop table editors are replaced by plain text fields using the same value
  format as the config file.
- Drop chances are parsed culture-independently, so `0.5` reads the same on a Russian or German system locale.
- The API stub bridge now resolves through `AssemblyResolve`; only the separate API stub DLL is supported.

## 1.9.14.4 - Morgott's fork: in-game ids renamed, support library vendored

- **Breaking for other mods and configs**: every in-game id the fork exposes was renamed from `vapok` to
  `adventurebackpacks`. Translation keys are now `$adventurebackpacks_item_*` (were `$vapok_mod_item_*`), status
  effects are `SE_adventurebackpacks_*` and the asset bundle is `adventurebackpacks`. Anything referring to the old
  names must be updated - for example shudnal's ExtraSlots `Items discovered` option, where
  `$vapok_mod_item_<name>` becomes `$adventurebackpacks_item_<name>`. Backpack prefab names, recipes, costs, drops
  and config keys are unchanged, and existing backpacks keep their contents.
- The bundled support library is now compiled into the plugin instead of being merged in at build time. Jotunn and
  vanilla APIs replaced the parts that duplicated them, and ILRepack was dropped, so the DLL is a single plain
  assembly again.
- Release builds are reproducible: the same commit always produces a byte-identical DLL (debug symbols are embedded
  rather than written next to it).
- Internal cleanups: analyzer and markdown lint warnings fixed, Unity project folders renamed to match the mod.

## 1.9.14.3 - Morgott's fork: container mod compatibility (Vapok 2.0.2 / 2.0.4 fixes)

- Mods that craft or build from nearby containers (Valheim Plus CraftFromChest, AzuCraftyBoxes) can no longer
  duplicate or reset the equipped backpack: the player's backpack container is never saved to or reloaded from the
  player ZDO.
- A backpack inventory change made through the container instance another mod holds is saved instead of dropped, and
  the container is kept pointed at the live backpack inventory.
- The backpack inventory is resized whenever its configured width or height changes, not only when it shrinks.
- Crafting/build requirement patches no longer depend on how the game stores the item count, so they keep working
  next to other mods that transpile the same methods.

## 1.9.14.2 - Morgott's fork: backpack as a third inventory panel

- The backpack now opens together with the player inventory by default (`Open with Inventory` defaults to true).
- Pressing the backpack hotkey while a chest is open no longer replaces the chest. The backpack shows up as a third
  panel in the crafting panel's place (crafting is hidden while it is up) so player inventory, chest and backpack are
  usable at the same time. Pressing the hotkey again closes only the backpack panel.
- The backpack panel supports the standard container controls: shift quick-move, right-click transfer, stack splitting,
  drag and drop, take-all and stack-all. With a chest open, shift moves items from both the player inventory and the
  backpack into the chest; shift out of the chest goes to the player inventory and overflows into the backpack when
  there is no room. Without a chest, the backpack exchanges with the player inventory.
- The backpack panel is mouse-only for now: it is not reachable by gamepad UI-group cycling.

## 1.9.14.1 - Morgott's fork: hotkeys work on any keyboard layout

- Open backpack, quickdrop and the Wisplight toggle are bound to the physical key instead of the layout-dependent
  one, so they fire on a Russian (or any non-QWERTY) layout. The three hotkey settings are now plain keys
  (`KeyCode`) instead of key combinations; modifier combos are no longer supported. A stale `I + LeftControl`
  style value in an existing config file fails to parse and falls back to the default.

## 1.9.14.0 - Morgott's fork: Jotunn does the registering

- Backpacks are registered as Jotunn custom items, with one recipe per crafting station created from the config
  values. Prefabs, recipes and the fixed status effects (cold immunity, frost resistance, wet resistance) are added
  to ObjectDB and ZNetScene by Jotunn instead of the bundled helper's own hooks. Prefab names, recipe names, costs,
  station levels, drops and config keys are unchanged.
- **Translations moved**: other languages now live in `Translations/<Language>/AdventureBackpacks.json` next to the
  plugin (Jotunn side-loading) instead of `Translations/AdventureBackpacks.<Language>.json`. English ships inside
  the DLL. Delete the old flat files when updating.
- Hotkeys (open backpack, quickdrop, Wisplight toggle) are registered buttons: configured modifiers now count. The
  Wisplight toggle previously fired on its main key with any modifier held.
- Startup hangs on Jotunn's events instead of patching FejdStartup, and asset bundles are loaded once through
  Jotunn's AssetUtils rather than by scanning every bundle in the game.
- Builds against JotunnLib 2.30.0. Dropped from the bundled helper: creature, location, skill and piece-building
  managers, trader and smelter-conversion support - none of them were used.

## 1.9.13.5 - Morgott's fork: backpack uses the EQS Shoulder slot

- The dedicated EquipmentAndQuickSlots "Backpack" slot is removed; a backpack now uses the EQS Shoulder slot like a cape (either one on your back).

## 1.9.13.4 - Morgott's fork: EQS slot and Auga fixes

- With EquipmentAndQuickSlots, an equipped backpack moves into the Backpack slot and stays out of the Shoulder slot.
- EQS API is bound from the live EQS plugin assembly.
- ApiManager keeps owners of in-module method definitions.
- Durability bar width override is skipped under Auga/AugaSkin.

## 1.9.13.2 - Morgott's fork: patch robustness and EquipmentAndQuickSlots

Personal fork for Valheim 1.0.7 maintained by Morgott (UberMorgott). Original mod by Vapok, HD assets by psionprime.

- Harmony patches are applied class by class inside a try/catch. A single stale target now logs its class name and is
  skipped, instead of aborting Awake and silently disabling every other patch in the mod.
- The finalizer on InventoryGui.OnSelectedItem no longer swallows other mods' exceptions. It returns null only for its
  own backpack NullReferenceException case and rethrows everything else.
- SEMan.RemoveStatusEffect prefix returns early unless the SEMan belongs to the local player.
- EnvMan.IsCold, EnvMan.IsWet, ItemDrop.ItemData.GetIcon and ItemDrop.ItemData.GetWeight are postfixes now rather than
  skipping prefixes or transpilers.
- Remaining transpilers are anchored with CodeMatcher on real method calls (Inventory.CountItems,
  Piece.Requirement.GetAmount, the HashSet<StatusEffect> constructor) and log an explicit error when the anchor is gone.
- InventoryGrid.DropItem prefix reads __runOriginal and no longer arms its move flag when another mod already cancelled.
- Optional EquipmentAndQuickSlots integration: with EQS installed, backpacks get their own "Backpack" equipment slot.
  Detected by reflection, no assembly reference, and the vanilla ItemType.Shoulder path is unchanged without EQS.

## 1.9.13 - Refreshed Drop Lists & Bugfixes

- Refreshed Drop Lists for All Backpacks
  - All Biome Bosses through Plains now have a drop change by default.
  - Bears, Viles, and other newly introduced mobs have been added to drop lists.
- Fixed: InventoryGrid Index Error when opening a backpack up for the first time upon game load.
  - I am not sure if this error was caused by Adventure Backpacks or another mod compatibility issue, as it seems random when the error occurs.
  - Additionally, swapping backpacks back and forth fixes the inventory grid issue.
  - I have implemented a fix that corrects the InventoryGrid regardless.
- Fixed: Container Prefix Patch incorrectly referencing ArmorStand
- Fixed: A number of areas where possible NRE's could occur.
- Fixed: Effect Registration was happening twice.
- Optimization: Optimized Effect Toggle Handling

## 1.9.12 - External References Updated and Item Duplication Guardrails

- Still getting a few random reports about item duplication, around the yard sale function.
  - I've implemented additional checks and guardrails to see if we can prevent this.
    - This could mean that Thor might strike you down after trying to put a backpack in a backpack, and then nothing happens (and the backpack doesn't move)
    - If you are getting duplication issues, please join my Discord and let me know. Log files are helpful.
- Updating to Vapok.Valheim.Common 2.11.22112
- Updating to Jotunn 2.27.1

## 1.9.11 - Valheim Version Maintenance - Compatibility Note

- Updated to Valheim Version 0.221.12
- ZenUI/ZenModLib Compatibility
  - ZenUI removes the Vanilla InventoryGui.Show() method
  - As a result, a change has been made, that if Show() method is missing, look further up.
    - If another mod removes the vanilla Player.ShowTutorial(), this fix is cooked.

<details>
<summary><b>Changelog History</b> (<i>click to expand</i>)</summary>

## 1.9.10 - Additional Fixes

- Fixed: Issue when backpack size x or y get set to 0, causes game crash.
- Fixed: Item loss issue when upgrading non-equipped backpacks while having a backpack equipped.
- Fixed: Character Load Failures - Given Key '500' Not Present Key
- Bug Reports That Can't Be Reproduced:
  - Reports on Inventory Clearing on Teleport
    - Tested on XPortal, Advanced Portals, Vanilla Portals (normal and stone), all work for me.
    - Tested with ExtraSlots, and a number of other mods provided, all working..
  - If you come across something that is found, please join my Discord and let me know.

## 1.9.9 - Regression Issue on Backpack Equiping and Upgrades

- Last Update caused a regression issue on backup equiping and upgrading
  - This should fix it.
- Apologies on the many updates. Trying to push out quickly to prevent these stupid issues.
  - Also hopefully this slows down the updates.

## 1.9.8 - Fixing an Item Duping Issue

- Fixed: Item Duping during Backpack Resizing
- Changes
  - Updated Config Hint Text for Multiplier. Lot of confusion on this.
    - Setting to 100% basically disables the weight reduction.
      - I see what you are doing out there.
      - Setting to 0% will give you the desired effect.
- API Changes 1.1.0 -> 1.2.0
  - Updated API Dll to .NET 4.8

## 1.9.7 - Item Loss Issue - Update to Dedicated Server Strictness and Wisplight Config Changes

- It has been identified that major item data loss can occur if two clients are on a dedicated server, but only one client has Adventure Backpacks installed. The client without the mod can create dataloss, including the contents of a backpack.
  - To safeguard against this, I have enabled JVL Network Compatibility to enforce that all clients must use Adventure Backpacks.
  - This will require Adventure Backpacks, along with JVL and Yaml mods to be installed on dedicated servers.
  - Additionally all clients and servers must be using the same version as of this update.
- Reorganized Configuration Settings for Wisplight, now found under "Wisplight Client Settings" under the Effect
  - This is prep work for providing similar functionality later on for other effects.
  - This might result in resetting of your client config for these settings.
- Updates to ReadMe

## 1.9.6 - TIL Wisplights are Desired

- Added a new config setting called Wisplight Biome Logic
  - This can be disabled to allow the wisplight to be used in any biome
  - You're welcome schrodingerspsycho <3
- Adjusted Readme to highlight new settings.

## 1.9.5 - More Updates and Enhancements

- Explorers Wisppack Wisplight is Now Toggleable
  - Set keybind in config, default is "L" for Light
  - Additionally, Wisplight will automatically be put away when not in Mistland's Biome's.
- Updated AssetBundles to Unity 6.0.0.0
- Revamped Managers to no longer look for ServerSync
  - This has moved all configuration now to Jotunn for managers now.
  - Note: This has reduced some of the "user friendly" fields in Configuration Manager (for now)
- The Trinket slot could be a lot of fun.

## 1.9.4 - Turkish, Upgraded Bag Upgrades, Localization, and Dependency Updates

- Added Turkish Translation thanks to Fahrim!
- Tired of Thor saving your bags?
  - Now upgrade bags with inventory without having your inventory explode.
- Completely revamped Localization System
  - Localizations are now working again.
  - Yes, they were broken. I'm sorry about that.
- Various Dependencies Updated to Current Versions

## 1.9.3 - Fixing Dedicated Server Config Syncing

- A regression issue was introduced when switching to Jotunn preventing servers from dictating configs to clients.
  - This has been resolved.
- Appropriately added the BepInDependency Flags for graceful mod exit if missing dependencies.

## 1.9.2 - Removed ServerSync - Updated to Jotunn

- 1.9.2 - Forgot to actually change Project References (good news it still worked!)
- 1.9.1 - Removed ServerSync and Updated to Jotunn for Config Management
- 1.9.0 - Updated for Valheim 0.221.4

## 1.7.10 - Updates for 0.219.16

- Resolved a Shader Compatibility issue with Blacks7ar's FeatherCollector
- Added a configuration setting to enable/disable the Shader Replacer (requires game restart)

## 1.7.9 - Additional Updates and Bug Fixes

- Updated Changes based on feedback from Pull Requests
- Fixed Bug that removed default effects from Backpacks
- Changed and updated default settings for Frost and Cold Resistances on Backpacks
  - You may need to reset your Cold Resist configs for Cold Resist to show back up on Lox Hide Backpack

## 1.7.8 - Forgot to increment the in-game version to 1.7.7

- In-game version now shows 1.7.8

## 1.7.7 - Updating for Ashland and Bog Witch Updates

- Updates to Valheim 0.219.14
- Updated ItemManager and Piece Manager

## 1.7.6 - Updating for 0.217.38 Valheim

- Fixed error on load.

## 1.7.5 - More Compatibility Support

- Added in Protection Override so that backpacks can be placed on an Item Stand, similar to Armor Stands.
- Added initial ContentsWithin support to prevent backpacks from being previewed.

## 1.7.4 - One more Drop Bug

- Fixed: Drops were being enabled on world start.

## 1.7.3 - Fixed Configuration Issue

- Fixed the ItemManager issue and now running on new version.
- Drops tested and working as expected.

## 1.7.2 - Fixing Drop Issues

- Reverting to a previous version of ItemManager until I can understand why drops are not working fully.
  - If you having continued issues with drops after updating to this update, you might have reset your Adventure Backpacks configuration file.

## 1.7.1 - Release of the Adventure Backpacks API - Effect and Backpack Creation

- API (v1.1) now supports bringing in custom effects and backpacks
  - [Documentation](https://github.com/Vapok/AdventureBackpacks/blob/main/Docs/AdventureBackpacksAPI.md)
  - [Download ABAPI.DLL from GitHub](https://github.com/Vapok/AdventureBackpacks/releases)
- Cheb's Necromany Backpack Integration converted to API
- Updated to 0.218.28 Valheim

## 1.7.0 - Release of the Adventure Backpacks API

- Initial Release of the ABAPI.
  - [Documentation](https://github.com/Vapok/AdventureBackpacks/blob/main/Docs/AdventureBackpacksAPI.md)
  - [Download ABAPI.DLL from GitHub](https://github.com/Vapok/AdventureBackpacks/releases)
- Valheim Update 0.217.27
- Upgraded to .net 4.7.2

## 1.6.29 - Multiplayer Issue

- Fixing ServerSync

## 1.6.28 - 0.217.24 Update

- Updates for Valheim 0.217.24

## 1.6.27 - Bug Fix

- Fixed: In a rare case, when a bag is upgraded, and then you die before unequipping your bag, it can potentially lose the contents of the backpack.
  - This is fixed in this version.

## 1.6.26 - Hotfix to address Critical Crashing Bug

- Turns out adding a container on Players, make them interactable which crashes the player object.
  - Disabled the interaction function on containers when the container is Player(Clone)

## 1.6.25 - Container Checking for Mod Compatibility

- Made changes will allow the Container to be recognized as "player built"
  - This is needed to prevent other mods from having to make specific updates for this mod.
  - AzuCraftyBoxes is now fully supported with Adventure Backpacks when using the Equipped Backpack
  - Craft From Containers needs 1 update in order to work (They need to not check for Piece component)
- Fixes a Compatibility issue with Valheim+ Where Transpilers were fighting for attention.

## 1.6.24 - Updates and Compatibilities

- Fixing a Player Load error on Startup when wearing a backpack.

## 1.6.23 - Updates and Compatibilities

- Fixed the Inventory Input Control that was broken.
- Added in logging and warning messages when Transpilers don't patch.
- Added in Container compatibility for mods (like AzuCraftyBoxes) that would access containers. (GitHub Issue #110)
  - This places a Container component on the Player(Clone) that will always contain the inventory of the EQUIPPED backpack
  - This would allow Craft from Containers (assuming no code changes needed on other mods) to access that inventory.
- Added Configuration to Show/Hide the Backpack Status Effect (GitHub Issue #104)
- Added Configuration to give Backpack Status Effect a Custom Name (GitHub Issue #104)

## 1.6.22 - Hildir's Bug Fixing

- Fixes Item Requirement Count Method - Missed 1 method.

## 1.6.21 - Hildir's Bug Fixing

- Fixes Item Requirement Count Method
- Updated Russian Translations

## 1.6.20 - Valheim 0.217.14 Update

- Implements updates needed for Valheim Update Hildir's Request

## 1.6.19 - Valheim 0.216.9 Update

- Implements updates needed for Valheim Update 0.216.9
- Adds in Polish Translations (big thanks to Gryfu and rysson for the collaboration and pull requests)

## 1.6.18 - Cheb's Necromancy Hotfix

- Fixes Cheb's Necromancy Asset Issue
- Put in strong error handling for when this will happen again in the future.

## 1.6.17 - MaxAxe Compatibility Hotfix

- Changes to crafting were assuming unstackable items.
  - Fixed to allow stackable items (that can be equipped) to be removed correctly.

## 1.6.16 - Various Updates

- Crafting bags will no longer allow you to consume equipped cape's.
  - To craft a bag with a cape, and the only one in inventory is equipped, it must be unequipped in order for it to be used.
- Scaled down size and repositioned the Explorer's Wisppack.
- Updated Adventure Backpacks Unity version to 2020.3.45
- Updates codebase to 0.214.300 Valheim References
- Adding CHANGELOG.md to Thunderstore package

## 1.6.15.0 - Controller Support!!!, also some bug fixes

- Fully Implemented Controller/Gamepad Support.
  - Set bindings in configuration for opening up the backpack and other settings.
- Rebuilt the mechanism for calculating backpack weight. Now uses transpiler.
- Addition Sign and Tame Rename Interaction Fixes
- Open Backpack With Hover now fully works on extended inventory and quick slot grids.
- Open with Inventory now work with Open/Close Backpack with Hover.

## 1.6.14.0 - Fixing Equippable Items, Adding Hover Over Interaction option, Fixing Signs

- New Feature: Open Inventory with Hover Interaction
  - When enabled, this will override the Open with Inventory and Close Inventory Options.
  - When enabled, hovering over an equipped backpack item in the player inventory and pressing the Backpack Open Hot Key will open equipped backpack.
- Discovered a bug (or unintended interaction) that prevented the ability to equip armor if a backpack is configured to open with inventory (and close with inventory) when using "Right Click Quick Transfer" functionality
  - This has been fixed. Right Click Quick Transfer will now detect if there is armor in the spot it would be equipped at.
    - If no item is equipped in it's intended slot, it will equip the item instead of transferring it.
    - if item slot is already filled, it will quick transfer the equipable item.
    - This does mean, if your intent is to swap out armor, you'll have to unequip the current item equipped manually.
      - This is not an issue if Right Click Quick Transfer is disabled.
- When typing in Signs, inventory was opening with a hotkey.
  - Fixed to prevent inventory from opening while typing in signs.

## 1.6.13.0 - Refactor of Backpack Interaction Controls

- Enhanced and improved the mechanics behind how backpacks open.
- Fixed the backpack not closing when open.
- All Configuration settings for backpack controls have been validated.
  - **Please double check your settings if interactions have changed for you**
- Community has verified controller support from previous version.
- Fixed an issue with bags falling through the floor when dropped with Outward Mode

## 1.6.12.0 - Redefining Keymappings and Open with Inventory Option

- Adjusted Config Keymappings to allow for Gamepad, Mouse, or Keyboard to be set.
  - Untested Controller Support - I'm hoping this works, but it might not. Please provide feedback.
- Added an additional configuration option to Open Backpack Inventory when Player Inventory is Opened.
  - This defaults to Disabled. Set to Enabled (true) to open the backpack at the same time as inventory.

## 1.6.11.0 - Clean Up and Upgrade of BepInEx

- Updates to BepInEx 5.4.21
- Various Clean Up

## 1.6.10.0 - Valheim 0.214.2 Update

- Updates to Valheim 0.214.2
- Adds in Ukrainian Translation (Thanks to @Stadde1n for stopping by the Discord!)

## 1.6.9.0 - Bugfixes and Chinese Translation

- Onward Mode/Quick Drop Bug
  - Fixed an issue with quick drop mod when bag inventory is full, while using Extended Inventory mods
- Added Chinese Simplified Translations
  - Thanks to DuDaowl for dropping me a line on Discord!

## 1.6.8.0 - Adjusting Container.TakeAll and Adding Chinese Traditional Translation

- When running some Extended Inventory Mod's, interacting with the Tombstone causes odd behavior.
  - Fixed: Items dupe and "teleport" to other players.
- Adding Chinese Traditional Translation
  - Thanks to 全家就是你家 for dropping by the Discord to submit it!

## 1.6.7.0 - Hotfix - Holy Status Effects Batman

- Bug was identified that all status effects applied to Player were being replicated to all creatures spawned in.
  - While this is quite magical for the Wisplight effect, in giving every creature in the Mistlands Demister, (which in and of itself is pretty spectacular to see), this is indeed a bug that needs to be patched quickly.

## 1.6.6.0 - Hotfix - Sneaky Bug Is Sneaky

- The Troll Armor status effect was being applied even without wearing the full set when a backpack was equipped with that effect.
  - This ensures that the full troll armor set is worn.

## 1.6.5.0 - Cheb's Necromancy Compatibility and Overhauled Status Effects Management

- Adds compatibility for Cheb's Necromancy
  - Introduces a new Necromancy Backpack: Spectral Shroud of Holding
    - Applies the Necromancy Armor Status Effect
    - Applies Necromancy Skill Modifiers
    - Adds New Necromancy Option to Backpack Biome selection.
      - This is used to apply the Necromancy Armor effect to just the Necromancy Backpack
- Completely Reworked Status Effects Management
  - Implements a new UpdateEquipmentStatusEffects Transpiler and removes several patch points.
- Multiple biomes can now be selected on backpacks, and applied effects will stack.
  - If Backpack has more than 1 biome configured, and the biomes utilize the same effect, the backpack must meet all requirements for the effect to trigger.
- Adds Translation for Japanese and Portuguese Brazilian
  - Big thanks to Xutz and RedeyeBear for dropping by the Discord to contribute these!
- Bugfixes:
  - Drops Enabled/Disable now completely work and will definitely disable drops.
    - Apologies that this took so long for me to track down.
  - When Backpack with items is placed on an Armor Stand, Thor accidentally duplicates items.
    - Fixes GitHub #67

## 1.6.4.0 - Bug Fixes + Jewelcrafting Compatibility + Spanish Language Translation

- Adds Spanish Language Translation File
  - Thanks to Esdac (on Discord) and lopezp9492 (GitHub) for contributions.
- Fixes Take All Deletion of Backpacks when Targeted Container is Full
- Fixes Gravestone Take All Duplications (same issue as above, but with Thor watching)
- Jewelcrafting consistently removes Status Effects repeatedly (whether it needs to or not), causing Backpack Wisplight to not function.
  - I have added in support to both prevent the removal, and optimize status effect identification.
- Configuration File is generated with split section names accidentally.  Now section names in the config file itself should all be in English, and Configuration Manager should show localized Section Names.
  - May or may not have an overall effect on random drops occurring.
  - I have tested Config setting Drops Enabled/Disabled extensively and it is absolutely disabling drops if not enabled.

## 1.6.3.0 - Key/Door Detection - Performance Tuning

- Keys stored in **Equipped Backpack** are detected for purposes of entering through doors. (e.g. Swamp Key opens Crypts).
  - Keys stored in backpacks NOT equipped, will be hidden from detection.
- Improved Backpack Protection Guards and Mod Compatibility
  - Ensuring that mods are handling your backpacks appropriately to prevent item loss and/or item dupping.
- Includes updated translations for Czech and Korean, as well as adds support for Swedish translation
- Changed Default Size of Level 1 Explorer's Wisppack from 4x4 (16 Slot Inventory) to a 8x2 (16 Slot Inventory)
- Quick Dropping (Outward Mode) now drops behind the Player running.
- Enhanced and Expanded Readme File

## 1.6.2.0 - Bug Fixes and Mod Compatibility

- The last update introduced a Language Translation issue where it stopped loading Translation files.
  - This has been resolved. Apologies to my non-english friends!
- Adding in Language Translation Support for Czech
- Additional Mod Compatibility changes.
  - Quick Stack Store would cause Thor to empty backpacks when using the Take All / Store All commands.
    - This has been fixed.
    - This resolves an item dupping issue that is being experienced with Multi-User-Chests (not validated yet)
- This update also attempts to fix the Grid Not Displaying on Level 1 Wisppacks when opened on initial load of Valheim.

## 1.6.1.0 - Module Compatibility on Right Click Quick Transfer

- Reworked Logic to make Right Click Quick Transfer friendly to other inventory mods.
  - Adds Compatibility to **[Auto Split Stack](https://www.nexusmods.com/valheim/mods/76?tab=files&file_id=7184)**, as well as **[Quick Stack Sort](https://www.nexusmods.com/valheim/mods/2094?tab=description)**
  - May add additional compatibility to other mods not tested.

## 1.6.0.0

- Updating for Valheim Version 0.213.4
- Right Click Fast Item Transfer Fixes
  - Stacking Items when bags are full are fixed.
  - Added vanilla effects on item transfer for crisper feel.

## 1.5.9.0

- New Feature Added: Right Click Quick Transfer
  - This feature, when enabled (disabled by default), allows you to transfer contents between player inventory and containers by right clicking.
- _**blumaye.quicktransfer**_ Module Compatibility Issue Discovered which could cause loss of backpacks and items in backpacks.
  - Right Click Quick Transfer Feature meant to replace this mod.
  - Recommended to remove _**blumaye.quicktransfer**_ mod
- Added Inception checker on Inventory.AddItem()
- Added Backpack Removal Guard on Inventory.RemoveItem()
  - Backpack trashed or removed while containing items can still be deleted, but contained items will be saved by Thor.

## 1.5.8.0

- Added Frost Resistance as a Configurable Effect.
- Added Troll Armor Set as a Configurable Effect.
- Completely reworked the Effects System, introducing Factory pattern.
- Reworked Backpack Inception. The gods have looked down upon you unfavorably.

## 1.5.7.0

- We have finally identified the issue with the drop rates.  The issue stemmed from Non-English OS based players (where decimals are represented as 0,00, not 0.00) were experiencing an issue with a Culture variation issue.
  - I couldn't detect it because I only run in English mode, and so it worked for me Apologies to my non-English friends out there.
  - **_NOTE: PLEASE DELETE YOUR CONFIGURATION ON BOTH SERVER AND CLIENT WHEN UPDATING TO 1.5.7_**
- Revamped the Configuration Section to use non-localized section names in the configuration file, while still showing localized labels in the Configuration Manager UI.
- Turned off materials shader replacer, which was causing a flicker.

## 1.5.6.0

- Adding in Korean Translation thanks to hanawa07!
- When using the Configuration Manager, there was a weird interaction dealing with the Drop Chance that was making it impossible to edit the drop chance.
  - I have changed the way the drop chance is configured in Configuration Manager, and the value needs to be a fraction of a number.
  - As an example: 1 = 100%.  0.02 = 2%.

## 1.5.5.0

- Adding in German Translation thanks to Tyrone.
- Adding in Cold Resistance as a configurable Status Effect.  
- Big Shoutout to Agrivar/carpenteer for his assistance in testing reported bugs! Appreciate it!
  - Added in additional configuration options for Effects that allow effects to be more configurable to multiple bags.
  - Added in Module Compatibility to Smoothbrain's Blacksmithing (allowing quality level 5 for effects)
  - Added in Module Compatibility to Golden's TorchesAndCapes Environment changes.  Effects now work along side this mod being enabled.
- Added Drops and Drop Configurations to that Bags can be added to loot tables.
- Fixed a few minor bugs

## 1.5.4.0

- French words have characters that are not allowed in BepInEx configs that was causing major start issues.
  - I have fixed this by sanitizing words before making configs.
- Cleaned up the way I was patching Status Effects. More Robust and won't conflict with other mods.

## 1.5.3.0

- Found another instance of Feather Fall not working. Fixed.
- Found a bug in the Epic Loot Augmenter when changing enchants.  Fixed.

## 1.5.2.0

- Fixing the Wisplight and Feathfall breaking because of previous fix. These now function as expected.
- Adding in French Translation Files (Thanks Renard!!)

## 1.5.1.0

- Fixed an annoying bug on the Level 4 Explorer's Wisppack where the Demister would activate on every equipment change. Annoying!
- Adjusted some shaders.
- Adding fresh Russian Translation File thanks to BIATLONIST!  
  - (Have you translated this into your language?  Let me know, and I'll add it the releases!)

## 1.5.0.0

- Initial Release of Adventuring Backpacks introducing 6 New Backpack Prefabs (4 New Models and Designs)
  - The original two prefabs, have been identified as legacy items, that can no longer be built.  They will live on in your inventory as "Old".  Functionally, they'll exist as they have been.  But they aren't craftable, nor are they upgradeable.  (though they are configurable).
  - The 6 new Prefabs, introduce the 6 new bags that are intended to be used as progression bags.
  - The mod author would prefer that folks adventure in the world of Valheim and stumble across what it takes to craft the assortment of bags, however, those with less adventuring desires, may look at the configuration, where I do expose all of the recipes and what you have to touch in order to gain the recipes.  Yes, this also means that all of the bags are configurable for those that pack to the beat of a different drum.
  - The 6 new backpacks are:
    - **Satchel** - _A small backpack capable of holding things._
    - **Rugged Backpack**  - _A rugged backpack, complete with buckles and fine leather straps._
    - **Bloodbag Wetpack** - _A durable backpack sealed using waterproof blood bags._
    - **Arctic Sherpa Pack** - _An arctic backpack, fit for long treks through the mountains._
    - **Lox Hide Knappsack** - _An adventuring backpack made from extremely durable lox hide._
    - **Explorers Wisppack** - _A finely crafted, mystical backpack. Complete with it's own Box of Holding. No one is quite sure how it works._
  - Greatly Expanded and 100% completely configurable settings.

## 1.0.4.0

- Fixed a rare error on Piece Manager where on local play, if there is no adminlist file, it would error in the console.
- Fixed, In the event that there are multiple language files found for the same language, LocalizationManager would fail thus failing to load the mod.

## 1.0.3.0

- Fixed Locking Server Config with Config Sync.  Set 'Lock Config' to True in Server config (set while server is off)
- Various Code Refactors and reorganization of methods.
- Added Config to allow inventory and bag to be closed with the same hotkey.

## 1.0.2.0

- Localization Updates was very chatty.  Muted.
- Arctic Backpack sizing was set to rugged on the X axis.  Oops.
- Also, BepInEx version was set wrong. Reset.

## 1.0.1.0

- Adds in Weightless Compatibility with Epic Loot to ensure maximum epicness.  (also you're cheating... lol)
- Resolves a Bag Duplication that was occurring when trying to insert a backpack into a backpack. (The gods are watching you.)

## 1.0.0.0

- Initial Release of Adventure Backpacks
  - This is a full refactor and completely re-written version of JotunnBackpacks.
  - Adventure Backpacks will seamlessly convert Jotunn Backpacks into new Adventure Backpacks.
  - As such, Jotunn Backpacks is incompatible with Adventure Backpacks
    - Utilizing the same Prefab Name, to get technical.

</details>
