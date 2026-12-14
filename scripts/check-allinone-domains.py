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
# Chest contents follow the server. Automatically opening an allowed storage panel
# is a local preference and must not start a scan until the player wants it.
assert re.search(r'chestContentEnabled = .*"Enable chest content", false, .*local: false', display)
warehouse = (root / 'Features/Storage/Logistics/NearbyStorageWindow.cs').read_text()
assert re.search(r'autoShow = Settings.Module\(Section, "Auto show", false,[^;]*local: true', warehouse)
update = warehouse[warehouse.index('private static bool UpdateWarehouse'):]
assert update.index('!LogisticsModule.Enabled') < update.index('!WantsPanel') < update.index('Scan();')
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
