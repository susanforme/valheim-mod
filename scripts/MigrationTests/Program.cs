using AllInOne;
using AllInOne.CommunityPatch;
using BepInEx.Configuration;
using BepInEx.Logging;

// Run the production importer against real BepInEx files. Use production
// storage names and tame rules, capturing diagnostics without a Unity player.
using var dir = new Fixture();
var cases = 0;
void Equal<T>(T expected, T actual, string name)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new Exception($"{name}: expected {expected}, got {actual}");
    cases++;
}
void Source(string name, string data) => File.WriteAllText(dir.PathOf(name), data);
Source("Azumatt.HearthBelow", "[1 - General]\nLock Configuration = Off\n[2 - Digging]\nMax Cave Depth = 96\n[4 - Dig Controls]\nDig Preview = On");
Source("local.valheim.drypits", "[General]\nEnabled = false\n[Water]\nFillSpeedMultiplier = 2.5\n[Debug]\nVerboseLog = true");
Source("aedenthorn.CraftFromContainers", "[General]\nContainerRange = 12.5\nEnabled = false\nLeaveOne = true\nUnexpected = private-test-value");
Source("blacks7ar.LazyVikings", "[10- Kiln]\nRadius = 4\nEnable = Off\n[02- General]\nLeave One = Off\n[12- Smelter]\nRadius = 55");
Source("muindor.DeathTweaks", "[Toggles]\nKeepAllItems = false\nKeepFoodLevels = true\n[Skills]\nReduceSkills = false");
Source("dethkube.Valheim.FortifySkillsReborn", "[Global]\nSkill Loss Mode = FortifyFloor");
Source("Azumatt.AAABuildMenu", "[2 - Enhanced Build Menu]\nEnable Recipe Pinning = On\n[7 - 1.0 Build Menu]\nPinned Tab = Off");
File.WriteAllText(Path.Combine(Path.GetDirectoryName(dir.PathOf("fresh"))!, "LetMeTameYou_DefaultTameList.yml"), """
group_Default:
  tamingTime: 200
group_A:
  size: 3
  consumeItems: FishRaw
group_B:
  size: 4
Wolf,Boar:
  groups: A,B
  consumeItems: DeerMeat
""");
Source("meldurson.LetMeTameYou", "[1:General]\nTamedFedMultiplier = 2.25");
Source("com.skarif.fastswap", "[Balance]\nSprintStaminaCost = NaN");
Source("shudnal.ExtraSlots", "[Extra slots]\nSlots progression enabled = true");
Source("org.bepinex.plugins.network", "[1 - General]\nEnabled = Off");
Source("net.mtnewton.itemstacks", "[ItemStacks.ItemMultipliers]\nstack_size_multiplier = 0");
Source("goldenrevolver.quick_stack_store", "[9 - Localization]\nSortLabelCharacter = My Sort\nQuickStackLabelCharacter = 存储");
Source("Azumatt.Recycle_N_Reclaim", "[2 - Inventory Recycle]\nDiscardHotkey(s) = Backspace + LeftAlt");
Source("Azumatt.AzuAreaRepair", "[1 - General]\nArea Repair = Off\nArea Repair Radius = 18");
Source("com.dfg.shipsense", "[5 - UI]\nAnchor = BelowCompass\n[4 - Tailwind]\nRequireRudder = true");
Source("com.kalellmodding.BoatAnchor", "[Boat Dismantling]\nEnable = false");
Source("charmingbeaver.valheim.storagemaster", "[Storage]\nRange = 18");
Source("Azumatt.AzuAutoStore", "[1 - General]\nSeconds To Wait Before Storing = 17\nChests Pickup From Ground = On");
Source("ZenDragon.ZenDistributor", "[General]\nHiglight Duration = 3");
Source("cdev.equipmentslots", "[QuickSlots]\nKey1 = F1");
Source("com.zellds.smartcraftstorage", """
[Animals]
AnimalAutoFeed = false
[Radii]
CraftingChestRadius = 18
QuickStackRadius = 14
[Stations]
SmelterKilnRadius = 9
BeehiveRadius = 7
BeehiveAutoCollect = false
SmelterAutoCollect = false
SmelterAutoRefuel = false
CookingStationAutoRefuel = false
KilnAutoCollect = false
""");
Source("Searica.Valheim.MoreVanillaBuildPrefabs", "[3 - Customization]\nComfortPatches (Requires Restart) = false\n[CustomPiece]\nCreativeMode = true");
Source("Azumatt.PetPantry", "[1 - General]\nContainerRange = 8\nRequire Only Food = On");
Source("neobotics.valheim_mod.hudcompass", "[A - HUD Compass]\nShow Compass = false\n[K - Immersion]\nHide Compass in Combat delay = 3\n[M - Naming]\nMax Name Length = 14");
Source("ZenDragon.ZenRedecorate", "[General]\nMax Carry Range = 10");
Source("com.Kadrio.RecipePinner", "[03 - Chest Scanner]\nChestScanRange = 7");
Source("com.maxsch.valheim.HammerTime", "[1 - General]\nDisable Hammer Recipes = false");
Source("odinplus.TeleportCreatures", "[General]\nEnable Mod = false\nForce Server Config = Off");
Source("Searica.Valheim.TerrainTools", "[Radius]\nMax Radius = 4");
Source("leka2.unbound", """
[1. Death]
KeepInventory = true
KeepGearOnDeath = true
保留技能 = true
[3. Weight]
NoWeightLimit = false
MaxCarryWeight = 825
[4. Craft from Containers]
CraftRange = 47
[9. Inventory]
InventoryRowCount = 7
StackSizeMultiplier = 20
[14. Skills]
RateWoodCutting = 1.5
RateUnknown = 9
[23. Map]
AutoPinDungeons = true
RevealPlacesKey = F1
[36. Production]
ProductionChestRange = 13
AutoFuel = false
[5. Quick Stack]
QuickStackRange = 39
[Tame - General]
TamedFedMultiplier = 15
""");
Source("Anonymous.AllInOne", "[1. Death]\nKeepFood = false");
Source("fresh", """
[Storage.Stack.Localization]
QuickStackResultMessageNothing = stale
SortLabelCharacter = stale
[Storage.Stack.1.QuickStacking]
ShowQuickStackResultMessage = false
[Crafting.Containers.General]
PulledMessage = stale
ResourceCostString = {1}/{0}
[Crafting.Reclaim.InventoryRecycle]
TrashedSlotTooltip = stale
DisplayTooltipHint = false
[Crafting.Encyclopedia]
TabName = stale
[Movement.Surfaces.Hud]
StatusText = stale
EnableDynamicStatusText = false
[Movement.Surfaces.Strings]
BiomeMeadows = stale
PathStone = stale
[Inventory.Backpacks.BackpackSatchel]
CustomEffectName = stale
ShowStatusEffect = false
[Display.Interface.Info.Clock]
TimeFuzzyWords = stale
TimeFormatGameAndRealTime = {1} {0}
[Display.Interface.Chat.InworldText]
PingText = stale
[Display.Menu]
LogLevel = Off
[Inventory.Backpacks.LogOutputConfiguration]
LogLevel = Debug
LoggingEnabled = true
[Teleport.Transport.Carts]
Diagnostics = true
[World.Patches.Fixes.Performance]
PerformanceDiagnostics = true
AdaptiveWorkCeiling = 1
SceneCreationBudget = 22
SceneStreaming = false
WorldGeneration = true
[World.Patches.ClientConfig]
DisplayWorkBudget = 6
BuildingRenderBatching = false
[World.Patches.Fixes]
BaseGameFloatingObjectsSentLessOften = false
WorldKeepDataOfMissingMods = true
[Storage.Stack.Debugging]
ShowDebugLogs = Warning
ResetAllFavoritingData = No
[Death]
KeepFood = false
[Skills.Notifications]
EnableUnlockMessages = false
[Skills.ClientConfig]
ShowUnlockMessages = true
[Storage.Logistics.NearbyStorage]
AutoShow = false
OpenKey = F9 + LeftShift
UnloadKey = F9 + LeftAlt
[Sailing.Ships]
ShipHud = true
ShowSpeed = true
SpeedUnit = Knots
ShowCrewHud = true
ShowTailwindBadge = true
""");
var file = dir.Open();
var logKey = Settings.Definition("0. Menu", "LogLevel");
var level = file.Bind(logKey, LogOutput.Warning);
Equal(LogOutput.Off, level.Value, "local log setting loaded before migration");
using var source = new ManualLogSource("AllInOne.Tests");
var log = new ModLog(source) { Level = level };
var received = new List<LogLevel>();
source.LogEvent += (_, entry) => received.Add(entry.Level);
foreach (var (selection, expected) in new (LogOutput, string)[] {
    (LogOutput.Off, ""),
    (LogOutput.Fatal, "Fatal"),
    (LogOutput.Error, "Fatal,Error"),
    (LogOutput.Warning, "Fatal,Error,Warning"),
    (LogOutput.Info, "Fatal,Error,Warning,Message,Info"),
    (LogOutput.Debug, "Fatal,Error,Warning,Message,Info,Debug"),
    (LogOutput.Off, "")
})
{
    received.Clear();
    level.Value = selection;
    log.LogFatal("fatal");
    log.LogError("error");
    log.LogWarning("warning");
    log.LogMessage("message");
    log.LogInfo("info");
    log.LogDebug("debug");
    Equal(expected, string.Join(",", received), "live logging threshold " + selection);
    Equal(selection == LogOutput.Debug, log.DebugEnabled, "diagnostic work " + selection);
    Equal(selection >= LogOutput.Info, log.InfoEnabled, "information work " + selection);
}
var radius = new AcceptableValueRange<float>(1, 50);
T Import<T>(string section, string key, T preset, AcceptableValueBase range = null)
{
    var dest = Settings.Definition(section, key);
    LegacyModuleConfig.Seed<T>(section, key, range, dest);
    return file.Bind(dest, preset, new ConfigDescription("", range)).Value;
}
LegacyModuleConfig.Begin(file);
ExtensionSettings.File = file;
Rules.Initialize();
Equal(7, ExtensionSettings.Switches.Count, "performance features only");
Equal("DisplayOptimization", ExtensionSettings.Switches.Single(x => x.Value).Key, "only display is local");
Equal(0, Rules.Creation, "saved group disabled");
Equal(4, Rules.Locations, "world generation independent of scene streaming");
Equal(false, Rules.Batch.Value, "preserve batching preference");
Equal(true, Performance.Preserve.Value, "missing mod data protection independent of optimizations");
Rules.Scene.Value = true;
Equal(4, Rules.Creation, "ignore retired creation budget");
Equal(12, Rules.CreationLimit, "standard creation limit");
Equal(4f, Rules.AdaptiveCeiling, "ignore retired adaptive ceiling");
Rules.TerrainJobs.Value = false;
Equal(false, Rules.MeshBake.Active() || Rules.VertexColors.Active() || Rules.QueuedTiles != 0, "terrain group off");
Rules.Generation.Value = false;
Equal(0, Rules.Locations, "location warmup off");
Rules.Scene.Value = false;
Equal(0f, Rules.AdaptiveCeiling, "scheduling off");
Equal(true, Rules.Simulation.Active() && Performance.Floating.Active(), "simulation remains independent");
Equal("World.HearthBelow.DigControls", Settings.Definition("HearthBelow - 4 - Dig Controls", "Dig Preview").Section, "dig preview preset path");
Equal(Switch.On, Import("HearthBelow - 4 - Dig Controls", "Dig Preview", Switch.Off), "dig preview overrides pack");
Equal(96f, Import("HearthBelow - 2 - Digging", "Max Cave Depth", 128f), "preserve previously dug depth");
Equal(Switch.On, Import("HearthBelow - 1 - General", "Lock Configuration", Switch.On), "do not import standalone unlock");
Equal(false, Import("DryPits - General", "Enabled", true), "water enabled");
Equal(2.5f, Import("DryPits - Water", "FillSpeedMultiplier", 1f), "water speed");
Equal(true, Import("DryPits - Debug", "VerboseLog", false), "water local logging opt-in");
const string weight = "3. Weight";
Equal(false, Import(weight, "CustomCarryWeightEnabled", true), "Unbound weight opt-out");
Equal(825f, Import(weight, "MaxCarryWeight", 600f), "Unbound custom limit");
Equal(false, Import(weight, "UnlimitedCarryWeight", false), "no implicit unlimited carry");
const string warehouse = "Logistics - Nearby Storage";
Equal(true, Import(warehouse, "Auto show", true), "upgrade old warehouse default");
file[Settings.Definition(warehouse, "Auto show")].BoxedValue = false;
Equal(false, Import("ImpactfulSkills - Client config", "ShowUnlockMessages", true), "old local notification opt-out");
file[Settings.Definition("ImpactfulSkills - Client config", "ShowUnlockMessages")].BoxedValue = true;
Equal(12.5f, Import("4. Craft from Containers", "CraftRange", 25f), "renamed range");
Equal(false, Import("4. Craft from Containers", "CraftFromContainers", true), "renamed master switch");
Equal(Override.On, Import("Containers - General", "LeaveOne", Override.Inherit), "craft override");
Equal(Override.Off, Import("Automation - 02- General", "Leave One", Override.Inherit), "station override");
Equal(4f, Import("Automation - 10- Kiln", "Radius", 2f, radius), "station override");
Equal(Switch.Off, Import("Automation - 10- Kiln", "Enable", Switch.On), "enum retained");
Equal(5f, Import("Automation - 12- Smelter", "Radius", 5f, radius), "invalid range");
Equal(false, Import("1. Death", "KeepInventory", true), "renamed inventory");
Equal(true, Import("1. Death", "KeepSkills", false), "inverse toggle");
Equal(false, Import("1. Death", "KeepFood", true), "new setting wins");
Equal(true, Import("BuildMenu - Display", "Enable Recipe Pinning", false), "On to bool");
Equal(false, Import("BuildMenu - Display", "Pinned Tab", true), "Off to bool");
Equal(2.25f, Import("Tame - General", "TamedFedMultiplier", 4f), "taming multiplier");
var overrides = Import("Tame - General", "Creature Overrides", "{}");
Equal(true, overrides.Contains("Wolf,Boar"), "shared rules stored and synchronized only once");
var animals = AllInOne.Domestication.TameRules.Parse(overrides);
var keysRule = AllInOne.Domestication.TameRules.Parse("""{"*":{"requiredWorldKeys":"one :two, ,three"},"Wolf":{"requiredWorldKeys":"four"}}""");
Equal("one,two,three", string.Join(",", keysRule["Boar"].Keys), "mixed separators and empty keys");
Equal("four", string.Join(",", keysRule["Wolf"].Keys), "species override replaces parsed keys");
var parsed = keysRule["Wolf"].Keys;
Equal(true, ReferenceEquals(parsed, keysRule["Wolf"].Keys), "no repeated parsing");
keysRule["Wolf"].requiredWorldKeys = "";
Equal(0, keysRule["Wolf"].Keys.Length, "resetting requirements");
Equal(200f, animals["Wolf"].tamingTime, "taming default");
Equal(4f, animals["Boar"].size, "later group wins");
Equal("DeerMeat", animals["Boar"].consumeItems, "species override");
Equal(3f, Import("FastSwap - Balance", "SprintStaminaCost", 3f), "NaN rejected");
Equal(true, Import("ExtraSlots - Extra slots", "Slots progression enabled", false), "prior value beats preset");
Equal(false, Import("Network - 1 - General", "Enabled", true), "network flag");
Equal(0.00001f, Import("9. Inventory", "StackSizeMultiplier", 2f), "legacy zero");
Equal("Backspace + LeftAlt", Import("Reclaim - 2 - Inventory Recycle", "DiscardHotkey(s)", KeyboardShortcut.Empty).ToString(), "shortcut");
Equal(0f, Import("19. Building", "AreaRepairRadius", 15f), "disabled area repair");
Equal("BelowCompass", Import("Sailing - Ships", "HudPosition", ""), "HUD anchor");
Equal("KilometersPerHour", Import("Sailing - Ships", "SpeedUnit", ""), "upgrade generated ship speed unit");
file[Settings.Definition("Sailing - Ships", "SpeedUnit")].BoxedValue = "Knots";
Equal(true, Import("Sailing - Ships", "TailwindRequiresRudder", false), "rudder requirement");
Equal(false, Import("Sailing - Ships", "Boat dismantling", true), "dismantling");
Equal(18f, Import("Logistics", "Pause range", 15f), "ground collection pause range");
Equal(true, Import("Logistics", "Ground collection", false), "ground storage");
Equal(17, Import("Logistics", "Pause seconds", 10), "pickup pause");
Equal(3f, Import("Logistics", "Unload highlight duration", 5f), "legacy misspelling");
Equal("F1", Import("ExtraSlots - Hotkeys", "Quickslot 1", KeyboardShortcut.Empty).ToString(), "equipment shortcut");
Equal(true, Import("Pantry - Feeding", "Disable Feeding", false), "feeding switch inverted");
Equal(7f, Import("Automation - 03- Beehive", "Radius", 2f), "beehive range");
Equal(Switch.Off, Import("Automation - 03- Beehive", "Enable", Switch.On), "beehive pickup");
Equal(Switch.Off, Import("Automation - 12- Smelter", "Enable", Switch.On), "both disabled");
Equal("Deposit", Import("Automation - 14- Stone Oven", "Automation", "Both"), "collection only");
Equal("Fuel", Import("Automation - 10- Kiln", "Automation", "Both"), "refuel only");
Equal(14f, Import("Stack - 2.1 - Quick Stacking", "QuickStackToNearbyRange", 10f), "shared stack range");
Equal(14f, Import("Stack - 2.2 - Quick Restocking", "RestockFromNearbyRange", 10f), "shared restock range");
Equal(false, Import("MorePrefabs - General", "ComfortPatches", true), "prefab restart suffix");
Equal(false, Import("MorePrefabs - General", "CreativeMode", false), "individual prefab must not enable global creative mode");
Equal(8f, Import("Pantry - Feeding", "ContainerRange", 15f), "pet range");
Equal(true, Import("Pantry - Feeding", "Require Only Food", false), "feeding toggle");
Equal(false, Import("Compass - General", "Visible", true), "compass visibility");
Equal(3f, Import("Compass - General", "CombatDelay", 2f), "compass delay");
Equal(14, Import("Compass - Naming", "Limit", 15), "vehicle name limit");
Equal(10, Import("Redecorate - General", "Max Carry Range", 35), "carrying");
Equal(7f, Import("BatchCraft - Pins - 03 - Chest Scanner", "ChestScanRange", 25f), "pinned recipe scan");
Equal(false, Import("BuildMenu - HammerTime", "Disable Hammer Recipes", true), "hammer");
Equal(false, Import("Transport - General", "Enable Mod", true), "creature transport");
Equal(4f, Import("Terrain - Radius", "Max Radius", 10f), "terrain");
Equal(true, Import("1. Death", "KeepGearOnDeath", false), "Unbound death setting");
Equal(7, Import("9. Inventory", "InventoryRowCount", 4), "Unbound inventory rows");
Equal(1.5f, Import("14. Skills", "RateWoodCutting", 1f), "Unbound per-skill multiplier");
Equal(true, Import("23. Map", "AutoPinDungeons", false), "Unbound map");
Equal(13f, Import("36. Production", "ProductionChestRange", 10f), "Unbound production");
Equal(false, Import("36. Production", "AutoFuel", true), "Unbound automation");
Equal(1f, Import("14. Skills", "RateUnknown", 1f), "unknown skill excluded");
Equal("", Import("23. Map", "RevealPlacesKey", ""), "AllInOne-only key excluded");
Equal(10f, Import("5. Quick Stack", "QuickStackRange", 10f), "retired Unbound key excluded");
Equal(false, Import("1. Death", "保留技能", false), "translated key excluded");
LegacyModuleConfig.End();
file.Save();
Equal(true, AllInOnePlugin.Log.Warnings.Any(x => x.Contains("Unexpected")), "unknown key reported");
Equal(true, AllInOnePlugin.Log.Warnings.Any(x => x.Contains("SprintStaminaCost")), "invalid key reported");
Equal(true, AllInOnePlugin.Log.Warnings.Any(x => x.Contains("Skill Loss Mode")), "removed rule reported");
Equal(false, AllInOnePlugin.Log.Warnings.Any(x => x.Contains("private-test-value")), "values not logged");
Equal("[Extra slots]\nSlots progression enabled = true", File.ReadAllText(dir.PathOf("shudnal.ExtraSlots")), "source unchanged");
var newFile = dir.PathOf("fresh");
var saved = File.ReadAllLines(newFile);
Equal(false, saved.Any(x => x.EndsWith(" = stale") || x.StartsWith("QuickStackLabelCharacter =") ||
    x.StartsWith("SortLabelCharacter =")), "retired translations removed and not reimported");
Equal(false, AllInOnePlugin.Log.Warnings.Any(x => x.Contains("SortLabelCharacter")), "retired labels ignored on import");
foreach (var option in new[] { "ShowQuickStackResultMessage = false", "ResourceCostString = {1}/{0}",
    "DisplayTooltipHint = false", "EnableDynamicStatusText = false", "ShowStatusEffect = false",
    "TimeFormatGameAndRealTime = {1} {0}" })
    Equal(true, saved.Contains(option), "preserve display setting " + option);
Equal(false, saved.Any(x => x.StartsWith("AdaptiveWorkCeiling =") || x.StartsWith("SceneCreationBudget =") ||
    x.StartsWith("DisplayWorkBudget =") || x.StartsWith("BaseGameFloatingObjectsSentLessOften =")), "retired tuning keys removed");
Equal(false, saved.Any(x => x.Contains("private-test-value")), "no orphans");
Equal(false, saved.Any(x => x.Contains("EnableUnlockMessages")), "retired notification toggle removed");
Equal(false, saved.Any(x => x.StartsWith("ShowCrewHud =") || x.StartsWith("ShowTailwindBadge =")), "retired ship HUD toggles removed");
Equal(1, saved.Count(x => x.StartsWith("LogLevel =")), "one local log level");
Equal(true, saved.Contains("LogLevel = Off"), "local logging opt-out preserved");
Equal(false, saved.Any(x => x.StartsWith("LoggingEnabled =") || x.StartsWith("Diagnostics =") ||
    x.StartsWith("PerformanceDiagnostics =") || x.StartsWith("ShowDebugLogs =")), "old log keys removed");
Equal(true, saved.Contains("ResetAllFavoritingData = No"), "unrelated option in old debugging section preserved");
string group = "";
File.WriteAllLines(newFile, saved.Where(line =>
{
    if (line.StartsWith("[")) group = line;
    return group != "[Crafting.Containers]" || !line.StartsWith("RangeMeters =");
}));
file = dir.Open();
LegacyModuleConfig.Begin(file);
Equal(false, Import(warehouse, "Auto show", true), "keep later warehouse opt-out across restarts");
Equal("Knots", Import("Sailing - Ships", "SpeedUnit", ""), "keep later ship speed choice across restarts");
Equal(true, Import("ImpactfulSkills - Client config", "ShowUnlockMessages", false), "notification migration only runs once");
Equal(25f, Import("4. Craft from Containers", "CraftRange", 25f), "deleted key not resurrected");
Equal(4f, Import("Automation - 10- Kiln", "Radius", 2f, radius), "save and reread");
LegacyModuleConfig.End();
Source("fresh", "[Weight]\nNoWeightLimit = true\nMaxCarryWeight = 720");
file = dir.Open();
LegacyModuleConfig.Begin(file);
Equal(true, Import(weight, "CustomCarryWeightEnabled", false), "old pack switch takes priority over Unbound");
Equal(720f, Import(weight, "MaxCarryWeight", 600f), "preserve local custom limit");
Equal(false, Import(weight, "UnlimitedCarryWeight", false), "old true must never mean unlimited");
LegacyModuleConfig.End();
Source("fresh", "[Weight]\nNoWeightLimit = true\nCustomCarryWeightEnabled = false\nUnlimitedCarryWeight = true\n[Storage.Logistics.NearbyStorage]\nAutoShow = false\n[Storage.Logistics]\nWarehouseRange = 27");
file = dir.Open();
LegacyModuleConfig.Begin(file);
Equal(false, Import(weight, "CustomCarryWeightEnabled", true), "new weight key wins");
Equal(true, Import(weight, "UnlimitedCarryWeight", false), "preserve explicit unlimited choice");
Equal(false, Import(warehouse, "Auto show", true), "partial local opt-out");
Equal(27f, Import("Logistics", "Pause range", 15f), "migrate previous AllInOne ground pause distance");
LegacyModuleConfig.End();
Source("fresh", "[Sailing.Ships]\nShipHud = true\nShowSpeed = true\nSpeedUnit = MetersPerSecond");
file = dir.Open();
LegacyModuleConfig.Begin(file);
Equal("MetersPerSecond", Import("Sailing - Ships", "SpeedUnit", ""), "keep custom ship speed unit");
LegacyModuleConfig.End();
Source("fresh", "");
Source("muindor.DeathTweaks", "[General]\nEnabled = false");
Source("org.bepinex.plugins.network", "broken");
File.WriteAllText(Path.Combine(Path.GetDirectoryName(dir.PathOf("fresh"))!, "LetMeTameYou_Conflict.yml"), "Wolf:\n  size: 0");
file = dir.Open();
LegacyModuleConfig.Begin(file);
Equal(true, Import(warehouse, "Auto show", true), "fresh warehouse default");
Equal("{}", Import("Tame - General", "Creature Overrides", "{}"), "conflicting lists cannot be partly imported");
Equal(true, AllInOnePlugin.Log.Warnings.Any(x => x.Contains("LetMeTameYou_*.yml")), "conflicting lists reported");
Equal(true, AllInOnePlugin.Log.Warnings.Any(x => x.Contains("org.bepinex.plugins.network.cfg")), "corrupt config reported");
Equal(false, Import("1. Death", "KeepFood", true), "disabled plugin even without per-rule settings");
Equal(false, Import("1. Death", "KeepInventory", true), "disabled inventory keep");
Equal(false, Import("1. Death", "KeepSkills", true), "disabled skills keep");
LegacyModuleConfig.End();
// Optional: git show 95ac17d:profiles/config/LetMeTameYou_DefaultTameList.yml |
// dotnet run --project scripts/MigrationTests -- --historical-yaml
if (args.Contains("--historical-yaml"))
{
    using var historical = new Fixture();
    File.WriteAllText(Path.Combine(Path.GetDirectoryName(historical.PathOf("fresh"))!, "LetMeTameYou_DefaultTameList.yml"), Console.In.ReadToEnd());
    var imported = AllInOne.Domestication.TameRules.Parse(LegacyTameList.Read(Path.GetDirectoryName(historical.PathOf("fresh"))!));
    var baseline = AllInOne.Domestication.TameRules.Parse("{}");
    Equal(baseline.Count, imported.Count, "original creature count");
    foreach (var pair in baseline)
        foreach (var property in typeof(AllInOne.Domestication.TameRules).GetProperties())
            Equal(property.GetValue(pair.Value), property.GetValue(imported[pair.Key]), pair.Key + "." + property.Name);
}
Console.WriteLine($"{cases} migration checks passed");

enum Override { Inherit, Off, On }
enum Switch { Off, On }

sealed class Fixture : IDisposable
{
    readonly DirectoryInfo root = Directory.CreateTempSubdirectory("aio-migration-");
    public string PathOf(string name) => Path.Combine(root.FullName, name + ".cfg");
    public ConfigFile Open() => new(PathOf("fresh"), false) { SaveOnConfigSet = false };
    public void Dispose() => root.Delete(true);
}

namespace AllInOne
{
    sealed class LocalizedDescriptionAttribute(string key) : System.ComponentModel.DescriptionAttribute(key);
    static class ExtensionSettings
    {
        internal static ConfigFile File;
        internal static readonly Dictionary<string, bool> Switches = new();
        internal static ConfigEntry<T> Bind<T>(string module, string section, string key, T value,
            AcceptableValueBase range = null, bool local = false)
        {
            var id = Settings.Definition(module + " - " + section, key);
            if (id.Section == "World.Patches.Fixes.Performance")
            {
                if (typeof(T) != typeof(bool)) throw new Exception("Numeric performance setting " + id);
                Switches.Add(id.Key, local);
            }
            return File.Bind(id, value, new ConfigDescription("", range));
        }
    }
    static class Settings
    {
        public static bool Ready => true;
        public static ConfigDefinition Definition(string section, string key)
        {
            var id = ConfigSchema.Resolve(section, key);
            return new(id.Section, id.Key);
        }
    }
    static class Loc
    {
        public static string T(string key, params object[] args) => key + " " + string.Join(" ", args);
        public static string TranslateChoice(string saved, string[] choices) => saved;
    }
    static class AllInOnePlugin
    {
        public static readonly Reporter Log = new();
        public sealed class Reporter
        {
            public List<string> Warnings { get; } = new();
            public void LogInfo(string msg) { }
            public void LogWarning(string msg) => Warnings.Add(msg);
        }
    }
}

namespace AllInOne.CommunityPatch.Client
{
    static class Snow { internal static void Initialize() { } }
}
