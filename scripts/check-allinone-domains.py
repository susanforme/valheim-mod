"""Check integration points the isolated C# tests cannot see."""
from pathlib import Path
import re
import xml.etree.ElementTree as xml

root = Path(__file__).resolve().parents[1] / 'src/AllInOne'
entry = (root / 'AllInOnePlugin.cs').read_text()
session = (root / 'Features/Network/Session.cs').read_text()
display = '\n'.join(file.read_text() for file in (root/'Features/Display').rglob('*.cs'))
assert 'InventoryGui_SetupRequirement_AddAvailableAmount' not in display, 'two material counts'
assert 'CraftingModule.MaxCrafts(' in display and 'tempRecipe' not in display, 'duplicate craft capacity'


# AllInOne must be able to silence its own output without touching global listeners.
settings = (root / 'Core/Settings.cs').read_text()
assert 'section == "0. Menu"' in settings and 'Bind("0. Menu", "LogLevel", LogOutput.Warning' in settings
bypass = re.compile(r'\b(?:(?:ZLog|Debug|Jotunn\.Logger)\.Log\w*|CreateLogSource)\s*\(|\bManualLogSource\b')
for path in root.rglob('*.cs'):
    if 'obj' in path.parts or path == root / 'Core/ModLog.cs':
        continue
    assert not bypass.search(path.read_text()), f'Logging must use AllInOnePlugin.Log in {path}'


# Local switches must never determine whether the server or an object owner can
# process someone else's request. Check the bindings as well as the RPC handlers.
def check_scope(source, local, synced):
    for field in local + synced:
        binding = re.search(rf'\b{field} = (?:(?:AllInOne\.|Aio)?Settings\.Module|ExtensionSettings\.Bind|Bind)\([^;]+;', source)
        assert binding and ('local: true' in binding[0]) == (field in local), f'Unexpected scope for {field}'


check_scope(display, ['modEnabled', 'clockShowTime', 'forecastEnabled', 'craftingFilterEnabled',
                      'itemTooltip', 'chestContentEnabled', 'chestContentLinesToShow', 'showWeight'],
            ['chestCustomName', 'inventoryEnableRepairOnHold', 'hoverHoldToMassRepair',
             'hoverSmelterHoldToAddSeveral', 'showMulticraftButtons'])
authority = (root / 'Features/Display/Interactions/InteractionAuthority.cs').read_text()
assert 'DisplayModule.Enabled' not in authority[authority.index('private static bool Approve('):]
vehicles = (root / 'Features/Map/VehicleNames.cs').read_text()
assert 'Compass.Enabled' not in vehicles[:vehicles.index('private static class Rename')]
encyclopedia = root / 'Features/Crafting/Encyclopedia'
check_scope((encyclopedia / 'EncyclopediaSettings.cs').read_text(), ['Enabled', 'showOnlyKnown'],
            ['cheating', 'cheatCreatures', 'useBlacklist', 'ExtraBlacklist', 'forceShowOnlyKnown'])
check_scope((root / 'Features/Crafting/Recipes/Tracking/PinSettings.cs').read_text(),
            ['EnableMod', 'EnableChestScanning', 'ChestScanInterval'], ['ChestScanRange'])
check_scope((root / 'Features/Storage/Signs/SignModule.cs').read_text(),
            ['Search', 'Duration', 'TextColor'], ['Radius', 'Fuel', 'NoTags'])
module = (encyclopedia / 'EncyclopediaModule.cs').read_text()
assert 'Plugin.Enabled' not in module[module.index('bool RulesReady'):module.index('bool Active')]
assert module.index('EncyclopediaGrant.Poll()') < module.index('if (!show)') < module.index('if (!Indexing.IndexFrame()) return')
skills = (root / 'Features/Player/Skills/Configuration/ExtraSkillsConfig.cs').read_text()
assert 'FarmingGrowthTimeDisplayEnabled = Local(' in skills and 'FarmingGrowthTimeDisplayUnlockLevel = SyncedInt(' in skills
assert 'ForagingRespawnInfoEnabled = Local(' in skills and 'ForagingRespawnInfoUnlockLevel = SyncedInt(' in skills
assert re.search(r'Local<T>\([^{}]+\)\s*\{[^}]+local: true', skills), 'Local skill preferences must stay local outside the HUD'

assert 'TotalLevelExcludedSkillIds = Local(' in skills
perks = (root / 'Features/Player/Skills/Configuration/PerkConfig.cs').read_text()
assert 'ShowUnlockMessages = BindClientConfig(' in perks and 'EnableUnlockMessages' not in perks
local_keys = settings.split('LocalKeys =', 1)[1].split('};', 1)[0]
for key in ['FogDensity', 'AutoPinPortals', 'Reset Snaps On New Piece']:
    assert f'"{key}"' in local_keys, key
for key in ['WeatherIntensity', 'MapShare', 'AutoPinRadius', 'Extra Snap Points']:
    assert f'"{key}"' not in local_keys, key
network = (root / 'Features/Network/NetworkSettings.cs').read_text()
check_scope(network, ['SmoothMarkers', 'Teleport'], ['PublishPositions', 'Broadcast'])
assert 'bool Share => Enhanced && PublishPositions.Value;' in network
assert 'bool Interpolate => Share && !Settings.Dedicated && SmoothMarkers.Value;' in network
check_scope((root / 'Features/Building/Blueprints/PlanSettings.cs').read_text(),
            ['DefaultBuildModeConfig', 'PlacementOffsetIncrementConfig', 'SelectionIncrementConfig',
             'RotationIncrementConfig', 'BlueprintUndoQueueNameConfig'],
            ['AllowDirectBuildConfig', 'AllowTerrainmodConfig', 'RayDistanceConfig', 'PlanBlacklistConfig'])
check_scope((root / 'Features/Building/Terrain/LandscapeSettings.cs').read_text(),
            ['scrollWheelScale', 'hotkeyScale'], ['hotKeyRadius', 'toolRadius', 'staminaUsage'])
check_scope((root / 'Features/Building/Pieces/Menu/HammerTables.cs').read_text(), ['categoryNames'], [])
check_scope((root / 'Features/Inventory/Compatibility/CompatibilityHelper.cs').read_text(),
            ['InventoryChangedBatching'], [])

# A cached preview must not bypass a new ward or a change in chest ownership.
assert re.search(r'chestContentEnabled = .*"Enable chest content", false, .*local: true', display)
hover = (root / 'Features/Display/Interactions/ChestHoverText.cs').read_text()
hover = hover[hover.index('private static void AllInOne_ChestHover(Container __instance, ref string __result'):]
lookup = hover.index('hoverTextCache.TryGetValue')
assert hover.index('PrivateArea.CheckAccess') < lookup and hover.index('__instance.CheckAccess') < lookup
assert re.search(r'if \(preview\)\s*\{[^}]*AddChestContent\(', hover)
assert re.search(r'chestContentEnabled.SettingChanged [^}]+ResetHoverCache\(\)', display)
# Opening the nearby storage panel is independent of looking at a chest.
warehouse = (root / 'Features/Storage/Logistics/NearbyStorageWindow.cs').read_text()
assert re.search(r'autoShow = Settings.Module\(Section, "Auto show", true,[^;]*local: true', warehouse)
update = warehouse[warehouse.index('private static bool UpdateWarehouse'):]
assert update.index('!LogisticsModule.Enabled') < update.index('!WantsPanel') < update.index('Scan();')
# The vanilla InventoryGrid caches 4 x 4 even when no elements have been built.
panel = (root / 'Features/Storage/Logistics/NearbyStorageWindow.Panel.cs').read_text()
assert panel.index('AddComponent<InventoryGrid>()') < panel.index('grid.m_width = grid.m_height = 0;') < panel.index('grid.UpdateInventory(')
assert 'ButtonRenderer.DockWarehouseButtons(' in panel and 'ButtonRenderer.RestoreWarehouseButtons()' in warehouse
for call in ['InventoryModule.Tick()', 'StorageDomain.Tick()', 'TamingDomain.Tick()',
             'PortalDomain.Tick()', 'MapDomain.Tick()', 'CraftingModule.Tick()', 'BuildingDomain.Tick()',
             'Display.DisplayModule.Tick()', 'ResourceTurn.Flush()', 'PeerSession.Tick()']:
    assert entry.count(call) == 1, f'{call} must run once'
for call in ['InventoryModule.ResetSession()', 'StorageDomain.ResetSession()', 'SkillFeatures.SkillModule.ResetSession()',
             'Display.DisplayModule.ResetSession()', 'SurfaceMovement.ResetSession()', 'PeerSession.Reset()']:
    assert session.count(call) == 1, f'{call} must reset with the world'
assert 'HarmonyPatch(typeof(ZNet), "StopAll")' in session
assert session.index('"StopAll"') < session.index('ReferenceEquals(ZNet.instance, __instance)'), 'a stale world can reset the new one'
inventory = root / 'Features/Inventory'
assert not any(path.is_dir() and path.name in ('AdventureBackpacks', 'Backpacks', 'ExtraSlots') for path in inventory.rglob('*')), 'organize inventory by operation'
seen = set()
project = xml.parse(root / 'AllInOne.csproj')
# Publicized reference assemblies let these calls compile even if the shipped
# plugin will fail on Mono at slot initialization and key-map restoration.
assert project.findtext('PropertyGroup/AllowUnsafeBlocks') == 'true', 'Missing Mono access metadata for publicized game fields'
# Newer Json.NET packages have the same assembly identity but emit calls
# unavailable in the game, interrupting Awake before slot and language patches.
json_ref = project.find("ItemGroup/Reference[@Include='Newtonsoft.Json']")
assert json_ref is not None and json_ref.findtext("HintPath") == "$(PkgPfhoenix_Valheim_ModProjectReferences)/lib/net46/Newtonsoft.Json.dll"
assert json_ref.findtext("Private") == "false" and project.find("ItemGroup/PackageReference[@Include='Newtonsoft.Json']") is None
assert 'typeof(Sailing.Oars)' in entry, 'Dedicated servers also need the raft seat patch'
# The publicized game reference has a Unity callback absent from the live BuildUi.
menu = (root / 'Features/Building/Pieces/Menu/MenuModule.cs').read_text()
assert not re.search(r'typeof\(BuildUi\)\s*,\s*(?:nameof\(BuildUi\.OnDestroy\)|"OnDestroy")', menu), \
    'A required BuildUi.OnDestroy patch prevents all menu patches from loading'
for resource in project.iter('EmbeddedResource'):
    exclusions = set()
    for pattern in resource.get('Exclude','').split(';'):
        if pattern:
            exclusions.update(root.glob(pattern))
    for pattern in resource.get('Include').split(';'):
        files = set(root.glob(pattern)) - exclusions
        assert files, f'Empty resource glob: {pattern}'
        for file in files:
            name = resource.get('LogicalName').replace('%(Filename)',file.stem).replace('%(Extension)',file.suffix)
            assert name not in seen, f'Duplicate resource: {name}'
            seen.add(name)
print(f'Shared lifecycle and {len(seen)} embedded resources passed.')
