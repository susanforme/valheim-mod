using System;
using System.IO;
using System.Text.Json;

static void Require(bool ok, string message)
{
	if (!ok) throw new InvalidOperationException(message);
}

var source = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../src/AllInOne"));
using var profile = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "valheim.json")));
var configs = profile.RootElement.GetProperty("configs");
var horse = configs.GetProperty("Raelaziel.OdinHorse.cfg").GetProperty("Horse");
Require(horse.GetProperty("Running Speed").GetInt32() == 15, "Incorrect horse running speed");
Require(horse.GetProperty("Stamina").GetInt32() == 480, "Incorrect horse base stamina");
Require(horse.GetProperty("Stamina Per Star").GetInt32() == 20, "Incorrect horse stamina per star");
Require(horse.GetProperty("Stamina Regen").GetSingle() == 3f, "Incorrect horse stamina regeneration");
Require(horse.GetProperty("Stamina Regen Hungry").GetSingle() == 1.5f, "Incorrect hungry horse stamina regeneration");
Require(!configs.TryGetProperty("Anonymous.AllInOne.cfg", out _), "The installer must never seed the live user file.");
var defaults = configs.GetProperty("Anonymous.AllInOne.defaults.cfg");
using var spawns = JsonDocument.Parse(defaults.GetProperty("World.Spawning").GetProperty("Rules").GetString());
using var originalSpawns = JsonDocument.Parse(File.ReadAllText(Path.Combine(source, "Features/World/WorldSpawns.json")));
foreach (var row in originalSpawns.RootElement.EnumerateObject())
{
	var preset = spawns.RootElement.GetProperty(row.Name);
	var prefab = row.Value.GetProperty("PrefabName").GetString();
	if (prefab is "ForestSpider" or "FrostSpider" or "FrigidSpider")
		Require(preset.GetProperty("PrefabName").GetString() == prefab && !preset.GetProperty("Enabled").GetBoolean(),
			$"Expected disabled spawn for {prefab}");
	else
		Require(JsonElement.DeepEquals(preset, row.Value), $"Unexpected change to {prefab} spawn");
}
Require(profile.RootElement.GetProperty("configOwners").GetProperty("MonsterLabZ.cfg").GetString() == "MonsterLabZFix-MonsterLabZ",
	"MonsterLabZ spawn settings must ship with the mod.");
// Headless MonsterLabZ uses the untranslated names as section IDs.
foreach (var spider in new[] { "enemy_jumpingspider", "enemy_treespider", "Jumping Spider", "Tree Spider" })
	Require(configs.GetProperty("MonsterLabZ.cfg").GetProperty(spider).GetProperty("Spawn").GetString() == "Disabled",
		$"Expected disabled spawn for {spider}");
Require(defaults.GetProperty("Sailing").GetProperty("BoatSpeed").GetInt32() == 125, "Expected 1.25x ship speed.");
Require(defaults.GetProperty("Sailing.Ships").GetProperty("MaxRowSpeedRatio").GetSingle() == 0, "Full sail must still allow extra crew thrust.");
Require(defaults.GetProperty("World.HearthBelow.DigControls").GetProperty("DigPreview").GetString() == "Off", "Preserve disabled preview on clean installs.");
Require(defaults.GetProperty("Display.Menu").GetProperty("LogLevel").GetString() == "Warning",
	"Fresh installs must keep AllInOne warnings without enabling diagnostic sampling.");
var loader = configs.GetProperty("BepInEx.cfg");
var disk = loader.GetProperty("Logging.Disk");
Require(disk.GetProperty("WriteUnityLog").GetBoolean(), "Keep Unity warnings and errors in the log file.");
foreach (var name in new[] { "Logging.Console", "Logging.Disk" })
{
	var output = loader.GetProperty(name);
	Require(output.GetProperty("Enabled").GetBoolean() &&
		output.GetProperty("LogLevels").GetString() == "Fatal, Error, Warning",
		$"{name} must report warnings and errors only on a fresh install.");
}
Require(!defaults.GetProperty("Crafting.Encyclopedia").GetProperty("Enabled").GetBoolean(), "The item encyclopedia must be opt-in.");
Require(defaults.GetProperty("Gathering.Angling.Minigame").GetProperty("Enabled").GetString() == "On", "Hooked should be enabled on a fresh install.");
Require(defaults.GetProperty("Crafting.Containers").GetProperty("RangeMeters").GetInt32() == 0, "Crafting should inherit the shared range on a fresh install");
Require(defaults.GetProperty("Production.Kiln").GetProperty("RangeMeters").GetInt32() == 5, "Incorrect kiln range");
Require(defaults.GetProperty("Teleport.Portals").GetProperty("UnrestrictedPortals").GetBoolean() &&
	!defaults.GetProperty("Teleport.Map").GetProperty("PortalMapRestrictItems").GetBoolean(), "Portal item restrictions");
foreach (string vehicle in new[] { "Boats", "Carts" })
{
	var section = AllInOne.ConfigSchema.Resolve("Transport - Server " + vehicle, "Teleport.Portals.Enabled");
	var rules = defaults.GetProperty(section.Section);
	Require(rules.GetProperty("Enabled").GetBoolean() && rules.GetProperty(section.Key).GetBoolean(), "Vehicle travel");
}
foreach (var mod in profile.RootElement.GetProperty("mods").EnumerateArray())
	Require(mod.GetProperty("name").GetString() != "Ketanol-DreadRifts", "Retired rift plugin");
Require(defaults.GetProperty("Production.Kiln").GetProperty("ProductThreshold").GetInt32() == 150, "Pause kiln loading at 150 coal.");
Require(defaults.GetProperty("Production").GetProperty("ProductionCapacity").GetSingle() == 4, "Quadruple production capacity.");
Require(defaults.GetProperty("Production").GetProperty("ProductionSpeed").GetSingle() == 1.5f, "Increase production speed by 50%.");
Require(defaults.GetProperty("Production").GetProperty("ShowProductionTime").GetBoolean(), "Show station timers.");
Require(defaults.GetProperty("Building").GetProperty("NoRainDamage").GetBoolean(), "Protect buildings from rain.");
Require(defaults.GetProperty("Building").GetProperty("ProductionGroundOnly").GetBoolean(), "Enable physical station footing in the pack.");
Require(!defaults.GetProperty("Building").TryGetProperty("IgnoreStructuralIntegrity", out _), "Do not bypass support for ordinary buildings.");
Require(defaults.GetProperty("Inventory").GetProperty("ShowChestSlots").GetBoolean(), "Show chest capacity.");
Require(defaults.GetProperty("Inventory").GetProperty("ShowUsedIn").GetBoolean(), "Show known uses for materials.");
Require(defaults.GetProperty("Loot").GetProperty("AutoPickupRange").GetSingle() == 4, "Expected a 4 m pickup radius.");
Require(defaults.GetProperty("Farming").GetProperty("ShowRegrowTime").GetBoolean(), "Show regrowth timers.");
Require(defaults.GetProperty("Farming.Flora.Difficulty").GetProperty("ResourcesSpawnEmpty").GetBoolean(),
	"Newly planted resources should await their first regrowth.");
Require(defaults.GetProperty("Taming.Pets").GetProperty("ShowTameInfo").GetBoolean(), "Show animal and egg timers.");
Require(defaults.GetProperty("Taming.Pets").GetProperty("TamedBuildDamage").GetSingle() == 0, "Protect buildings from tamed animals.");
var feeding = defaults.GetProperty("Taming.Pantry.Feeding");
Require(feeding.GetProperty("RangeMeters").GetSingle() == 8, "Expected an 8 m feeding radius.");
Require(feeding.GetProperty("RequireOnlyFood").GetBoolean(), "Skip mixed storage when feeding animals.");
Require(defaults.GetProperty("Storage.Logistics").GetProperty("CollectionDelay").GetSingle() == 5, "Wait 5 seconds before storing drops.");
Require(defaults.GetProperty("Production").GetProperty("InfiniteFireFuel").GetBoolean(), "Pack fires should not run out of fuel.");
Require(defaults.GetProperty("Equipment.Durability").GetProperty("AutoRepair").GetBoolean(), "Pack should repair equipment when opening a crafting station.");
Require(defaults.GetProperty("Death").GetProperty("KeepSkills").GetBoolean(), "Incorrect skill policy");
var rescue = defaults.GetProperty("Death");
Require(rescue.GetProperty("ReviveHealthPercent").GetInt32() == 70 &&
	rescue.GetProperty("ReviveStaminaPercent").GetInt32() == 70 &&
	rescue.GetProperty("WoundedSeconds").GetInt32() == 20 &&
	!rescue.GetProperty("InterruptOnDamage").GetBoolean(), "Wrong team rescue presets");
var weight = defaults.GetProperty("Weight");
Require(weight.GetProperty("CustomCarryWeightEnabled").GetBoolean(), "Custom carry limit should be on");
Require(weight.GetProperty("MaxCarryWeight").GetInt32() == 600, "Expected base carry limit of 600");
Require(!weight.GetProperty("UnlimitedCarryWeight").GetBoolean(), "Unlimited carrying must be opt-in");
Require(!weight.TryGetProperty("NoWeightLimit", out _), "Retired carry toggle in pack defaults");
var stamina = defaults.GetProperty("Stamina");
Require(stamina.GetProperty("StaminaCost").GetInt32() == 75, "Incorrect stamina cost");
Require(stamina.GetProperty("StaminaRegenPercent").GetInt32() == 150, "Incorrect stamina regeneration");
Require(stamina.GetProperty("StaminaRegenDelayPercent").GetInt32() == 75, "Incorrect stamina regeneration delay");
Require(stamina.GetProperty("BuildStaminaRate").GetInt32() == 0, "Incorrect building stamina cost");
Require(defaults.GetProperty("Food").GetProperty("NoFoodDecay").GetBoolean(), "Food bonuses should stay at full strength");
Require(defaults.GetProperty("Skills.General").GetProperty("GlobalXPMultiplier").GetInt32() == 2, "Incorrect global skill XP multiplier");
Require(defaults.GetProperty("Movement").GetProperty("RunStaminaPercent").GetInt32() == 25, "Incorrect running stamina cost");

Require(defaults.GetProperty("Resources").GetProperty("RangeMeters").GetInt32() == 25, "Incorrect shared range");
Require(defaults.GetProperty("Resources").GetProperty("LeaveOne").GetBoolean(), "Keep the last item when crafting from containers.");
Require(defaults.GetProperty("Crafting.Containers").GetProperty("LeaveOne").GetString() == "Inherit", "Crafting reserve must inherit");
Require(defaults.GetProperty("Production.General").GetProperty("LeaveOne").GetString() == "On", "Keep independent production reserve");
var samples = new (string oldSection, string oldKey, string section, string key)[] {
	("Logistics", "Ground collection requires a match", "Storage.Logistics", "GroundCollectionRequiresAMatch"),
	("Building.Materials", "LeaveOne", "Building.Materials", "LeaveOne"),
	("2. Portals", "UnrestrictedPortals", "Teleport.Portals", "UnrestrictedPortals"),
	("28. Map Teleport", "PortalMapRestrictItems", "Teleport.Map", "PortalMapRestrictItems"),
	("Transport - Server Carts", "Enabled", "Teleport.Transport.ServerCarts", "Enabled"),
	("Transport - Server Carts", "Teleport.Portals.Enabled", "Teleport.Transport.ServerCarts", "TeleportPortalsEnabled"),
	("Transport - Server Boats", "Enabled", "Teleport.Transport.ServerBoats", "Enabled"),
	("Transport - Server Boats", "Teleport.Portals.Enabled", "Teleport.Transport.ServerBoats", "TeleportPortalsEnabled"),
	("Flora - General", "EnableMiscFlora", "Farming.Flora.General", "EnableMiscFlora"),
	("Flora - General", "EnableDebris", "Farming.Flora.General", "EnableDebris"),
	("Flora - Difficulty", "ResourcesSpawnEmpty", "Farming.Flora.Difficulty", "ResourcesSpawnEmpty"),
	("Flora - Berries", "BlueberryCost", "Farming.Flora.Berries", "BlueberryCost"),
	("Planting - General", "Rows", "Farming.Planting.General", "Rows"),
	("Planting - General", "Columns", "Farming.Planting.General", "Columns"),
	("Planting - Performance", "BulkPlantingBatchSize", "Farming.Planting.Performance", "BulkPlantingBatchSize"),
	("ExtraSlots - Extra slots - Death tweaks", "Keep items at equipment slots", "Inventory.Slots.DeathTweaks", "KeepItemsAtEquipmentSlots"),
	("ExtraSlots - Extra slots - Death tweaks", "Keep equipped state", "Inventory.Slots.DeathTweaks", "KeepEquippedState"),
	("34. Sailing", "BoatSpeed", "Sailing", "BoatSpeed"),
	("Sailing - Ships", "MaxRowSpeedRatio", "Sailing.Ships", "MaxRowSpeedRatio"),
	("0. Menu", "LogLevel", "Display.Menu", "LogLevel"),
	("SpawnThat - World", "Rules", "World.Spawning", "Rules"),
	("HearthBelow - 4 - Dig Controls", "Dig Preview", "World.HearthBelow.DigControls", "DigPreview"),
	("Resources", "RangeMeters", "Resources", "RangeMeters"),
	("Resources", "LeaveOne", "Resources", "LeaveOne"),
	("Hooked - 2 - Minigame", "Enabled", "Gathering.Angling.Minigame", "Enabled"),
	("Containers - General", "LeaveOne", "Crafting.Containers", "LeaveOne"),
	("Automation - 02- General", "Leave One", "Production.General", "LeaveOne"),
	("1. Death", "KeepInventory", "Death", "KeepInventory"),
	("1. Death", "KeepSkills", "Death", "KeepSkills"),
	("1. Death", "KeepFood", "Death", "KeepFood"),
	("1. Death", "ReviveHealthPercent", "Death", "ReviveHealthPercent"),
	("1. Death", "ReviveStaminaPercent", "Death", "ReviveStaminaPercent"),
	("1. Death", "WoundedSeconds", "Death", "WoundedSeconds"),
	("1. Death", "InterruptOnDamage", "Death", "InterruptOnDamage"),
	("4. Craft from Containers", "CraftFromContainers", "Crafting.Containers", "Enabled"),
	("4. Craft from Containers", "CraftRange", "Crafting.Containers", "RangeMeters"),
	("19. Building", "AreaRepairRadius", "Building.Repair", "RangeMeters"),
	("19. Building", "NoRainDamage", "Building", "NoRainDamage"),
	("19. Building", "ProductionGroundOnly", "Building", "ProductionGroundOnly"),
	("Logistics", "Collection delay", "Storage.Logistics", "CollectionDelay"),
	("BuildMenu - Display", "Enable Recipe Pinning", "Building.Menu.Display", "EnableRecipePinning"),
	("BuildMenu - Display", "Show Pin Indicator", "Building.Menu.Display", "ShowPinIndicator"),
	("BuildMenu - Display", "Pinned Tab", "Building.Menu.Display", "PinnedTab"),
	("36. Production", "PerStationAutomation", "Production", "PerStationAutomation"),
	("36. Production", "InfiniteFireFuel", "Production", "InfiniteFireFuel"),
	("36. Production", "ProductionCapacity", "Production", "ProductionCapacity"),
	("36. Production", "ProductionSpeed", "Production", "ProductionSpeed"),
	("36. Production", "ShowProductionTime", "Production", "ShowProductionTime"),
	("6. Durability", "AutoRepair", "Equipment.Durability", "AutoRepair"),
	("FastSwap - General", "Enabled", "Equipment.FastSwap.General", "Enabled"),
	("FastSwap - Balance", "SprintStaminaCost", "Equipment.FastSwap.Balance", "SprintStaminaCost"),
	("FastSwap - Features", "AllowAttackCancel", "Equipment.FastSwap.Features", "AllowAttackCancel"),
	("FastSwap - Features", "AllowWeaponSwitchWhileRunning", "Equipment.FastSwap.Features", "AllowWeaponSwitchWhileRunning"),
	("FastSwap - Features", "LimitSlowdownRemovalToEquipmentAndConsumables", "Equipment.FastSwap.Features", "LimitSlowdownRemovalToEquipmentAndConsumables"),
	("Automation - 10- Kiln", "Radius", "Production.Kiln", "RangeMeters"),
	("Automation - 10- Kiln", "Product Threshold", "Production.Kiln", "ProductThreshold"),
	("Achievements - General", "Enabled", "Achievements.General", "Enabled"),
	("Reclaim - 2 - Inventory Recycle", "DiscardHotkey(s)", "Crafting.Reclaim.InventoryRecycle", "DiscardHotkey"),
	("Tame - General", "TamedFedMultiplier", "Taming.General", "TamedFedMultiplier"),
	("Pantry - Feeding", "ContainerRange", "Taming.Pantry.Feeding", "RangeMeters"),
	("Pantry - Feeding", "Require Only Food", "Taming.Pantry.Feeding", "RequireOnlyFood"),
	("32. Pets", "TamedBuildDamage", "Taming.Pets", "TamedBuildDamage"),
	("32. Pets", "ShowTameInfo", "Taming.Pets", "ShowTameInfo"),
	("37. Planting", "ShowRegrowTime", "Farming", "ShowRegrowTime"),
	("27. Loot", "AutoPickupRange", "Loot", "AutoPickupRange"),
	("ExtraSlots - Extra slots", "Slots progression enabled", "Inventory.Slots", "SlotsProgressionEnabled"),
	("9. Inventory", "ChestSizeEnabled", "Inventory", "ChestSizeEnabled"),
	("9. Inventory", "ShowChestSlots", "Inventory", "ShowChestSlots"),
	("9. Inventory", "ShowUsedIn", "Inventory", "ShowUsedIn"),
	("9. Inventory", "ChestRows", "Inventory", "ChestRows"),
	("9. Inventory", "InventoryRows", "Inventory", "InventoryRows"),
	("9. Inventory", "InventoryRowCount", "Inventory", "InventoryRowCount"),
	("9. Inventory", "BigStacks", "Inventory", "BigStacks"),
	("9. Inventory", "StackSizeMultiplier", "Inventory", "StackSizeMultiplier"),
	("9. Inventory", "ItemWeightRules", "Inventory", "ItemWeightRules"),
	("9. Inventory", "ItemWeightMultiplier", "Inventory", "ItemWeightMultiplier"),
	("3. Weight", "MaxCarryWeight", "Weight", "MaxCarryWeight"),
	("3. Weight", "CustomCarryWeightEnabled", "Weight", "CustomCarryWeightEnabled"),
	("3. Weight", "UnlimitedCarryWeight", "Weight", "UnlimitedCarryWeight"),
	("29. Stamina", "StaminaCost", "Stamina", "StaminaCost"),
	("29. Stamina", "StaminaRegenPercent", "Stamina", "StaminaRegenPercent"),
	("29. Stamina", "StaminaRegenDelayPercent", "Stamina", "StaminaRegenDelayPercent"),
	("29. Stamina", "BuildStaminaRate", "Stamina", "BuildStaminaRate"),
	("33. Food", "NoFoodDecay", "Food", "NoFoodDecay"),
	("BalrondExtraSkills - 00 - General", "Global XP Multiplier", "Skills.General", "GlobalXPMultiplier"),
	("44. Movement", "RunStaminaPercent", "Movement", "RunStaminaPercent"),
	("ExtraSlots - Extra slots - Item weight factor", "Equipment slots", "Inventory.Slots.ItemWeightFactor", "EquipmentSlots"),
	("ExtraSlots - Extra slots - Item weight factor", "Food slots", "Inventory.Slots.ItemWeightFactor", "FoodSlots"),
	("ExtraSlots - Extra slots - Item weight factor", "Ammo slots", "Inventory.Slots.ItemWeightFactor", "AmmoSlots"),
	("Encyclopedia", "Enabled", "Crafting.Encyclopedia", "Enabled"),
	("23. Map", "AutoPinPortals", "Map", "AutoPinPortals")
};
foreach (var group in defaults.EnumerateObject())
    foreach (var option in group.Value.EnumerateObject())
        Require(Array.Exists(samples, s => s.section == group.Name && s.key == option.Name),
            $"Untested preset {group.Name}.{option.Name}");
foreach (var culture in new[] { "tr-TR", "zh-CN", "en-US" })
{
	System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo(culture);
	foreach (var (oldSection, oldKey, section, key) in samples)
	{
		var mapped = AllInOne.ConfigSchema.Resolve(oldSection, oldKey);
		Require(mapped == (section, key), $"Expected {section}.{key}, got {mapped} for {oldSection}.{oldKey}");
		Require(AllInOne.ConfigSchema.Resolve(section, key) == mapped, $"Canonical key was rewritten: {mapped}");
		Require(defaults.GetProperty(section).TryGetProperty(key, out _), $"Preset missing: {mapped}");
	}
}

Require(AllInOne.ConfigSchema.Resolve("BetterArchery - Recipes", "Rules") == ("Combat.Bows.Recipes", "Rules"), "Recipe rules must resolve consistently");
Require(AllInOne.ConfigSchema.Resolve("Transport - Server Carts", "Placement.Offset") !=
	AllInOne.ConfigSchema.Resolve("Transport - Player Carts", "Placement.Offset"), "Player and server transport rules overlap");
Require(AllInOne.ConfigSchema.InGroup("Storage.Stack.General", AllInOne.ConfigSchema.Stack) &&
	!AllInOne.ConfigSchema.InGroup("Storage.Stacked", AllInOne.ConfigSchema.Stack), "Ambiguous module match");
// Imported settings keep independent controls but share the feature section.
foreach (var (extra, effect, group) in new[] {
    ("15 - BES - Hauling", "Hauling", "Hauling"),
    ("16 - BES - Sailing", "Voyager", "Sailing"),
    ("17 - BES - Taming", "AnimalHandling", "Taming"),
    ("30 - Vanilla - Pickaxes", "Mining", "Mining"),
    ("31 - Vanilla - Wood Cutting", "Woodcutting", "Woodcutting"),
    ("32 - Vanilla - Sneak", "Sneak", "Sneak"),
    ("33 - Vanilla - Farming & Foraging", "Farming", "Farming"),
    ("50 - Crafting", "Crafting", "Crafting"),
    ("51 - Cooking", "Cooking", "Cooking")
})
{
    foreach (string old in new[] { "BalrondExtraSkills - " + extra, "ImpactfulSkills - " + effect })
        Require(AllInOne.ConfigSchema.Resolve(old, "Enabled").Section == "Skills." + group, "Unmerged skill section " + old);
}
var groups = new System.Collections.Generic.Dictionary<(string, string), (string, string)>();
void CheckMapping((string Section, string Key) original)
{
	var mapped = AllInOne.ConfigSchema.Resolve(original.Section, original.Key);
	Require(!groups.TryGetValue(mapped, out var prior) || original == prior, $"{original} and {prior} both map to {mapped}");
	groups[mapped] = original;
}

// Also cover module registrations routed through ExtensionSettings.Bind, which
// receive their section and key dynamically from the original module adapters.
using var translations = JsonDocument.Parse(File.ReadAllText(Path.Combine(source, "Localization/Translations/en.json")));
foreach (var item in translations.RootElement.EnumerateObject())
{
	if (!item.Name.EndsWith(".name", StringComparison.Ordinal)) continue;
	var field = item.Name[..^5];
	int first = field.IndexOf('.');
	int last = field.LastIndexOf('.');
	if (first <= 0 || last <= first || !translations.RootElement.TryGetProperty(field[..last] + ".group", out _)) continue;
	CheckMapping((field[..first] + " - " + field[(first + 1)..last], field[(last + 1)..]));
}
var literal = new System.Text.RegularExpressions.Regex("""Settings\.(?:Module|Bind)(?:<\w+>)?\(\s*"([^"]+)"\s*,\s*"([^"]+)"\s*,""");
foreach (var file in Directory.EnumerateFiles(source, "*.cs", SearchOption.AllDirectories))
{
	foreach (System.Text.RegularExpressions.Match call in literal.Matches(File.ReadAllText(file)))
		CheckMapping((call.Groups[1].Value, call.Groups[2].Value));
}
Require(groups.Count > 1000, "Source scan did not cover config bindings.");
Console.WriteLine($"{samples.Length} preset mappings, 3 locales, {groups.Count} unique registration names passed.");

// Representative delta load. Keep the section/key pair separate even where the
// old concatenated IDs would alias, and never index a local preference.
var schema = new AllInOne.ConfigSchemaSync();
object setting = new(), other = new();
schema.Register("A_B", "C", setting, typeof(float), true);
schema.Register("A", "B_C", other, typeof(int), true);
schema.Register("A", "Local", new(), typeof(bool), false);
Require(schema.Count == 2, "Local preferences entered the network schema");
Require(schema.Lookup("A_B", "C", typeof(float)) == setting, "Ambiguous wire key");
Require(schema.Lookup("A", "B_C", typeof(int)) == other, "Ambiguous section");
Require(schema.Lookup("A", "B_C", typeof(string)) == null, "Wrong wire type accepted");
Require(schema.Lookup("A", "Local", typeof(bool)) == null, "Local preference accepted from server");
Require(schema.Lookup("A", "Unknown", typeof(int)) == null, "Unknown delta accepted");
schema.Register("A", "B_C", other, typeof(int), false);
Require(schema.Count == 1 && schema.Lookup("A", "B_C", typeof(int)) == null, "Disabled registration remained cached");
schema.Register("A", "B_C", other, typeof(int), true);
Require(schema.Count == 2 && schema.Lookup("A", "B_C", typeof(int)) == other, "New registration unavailable");
object server = new(), staleServer = new();
Require(AllInOne.ConfigSchemaSync.FromServer(server, server, null), "Handshake rejected before PeerInfo");
Require(AllInOne.ConfigSchemaSync.FromServer(server, server, server), "Current server rejected");
Require(!AllInOne.ConfigSchemaSync.FromServer(staleServer, server, null), "Foreign sender accepted");
Require(!AllInOne.ConfigSchemaSync.FromServer(staleServer, staleServer, server), "Old server accepted");
Require(!AllInOne.ConfigSchemaSync.FromServer(server, null, null), "Session cleared but server still accepted");
Require(AllInOne.ConfigSchemaSync.CanPublish(server, server, true, true), "Successful login did not send a snapshot.");
Require(!AllInOne.ConfigSchemaSync.CanPublish(server, server, false, true), "Canceled PeerInfo sent a snapshot.");
Require(!AllInOne.ConfigSchemaSync.CanPublish(server, server, true, false), "Pending PeerInfo sent a snapshot.");
Require(!AllInOne.ConfigSchemaSync.CanPublish(server, staleServer, true, true), "A queued snapshot reached another world.");
var versions = new AllInOne.ConfigSchemaSync.ClientVersions<object>();
versions.Update(server, "4.7.0", "4.7.0", "4.7.0", "4.7.0");
versions.Update(server, "4.7.0", "4.7.0", "4.7.0", "4.7.0");
Require(versions.Contains(server), "Repeated valid handshake lost authorization.");
versions.Remove(server);
Require(!versions.Contains(server), "A repeated handshake survived disconnect.");
versions.Update(server, "4.7.0", "4.7.0", "4.7.0", "4.7.0");
versions.Update(other, "4.7.0", "4.7.0", "4.7.0", "4.7.0");
versions.Update(server, "4.7.0", "4.7.0", "4.6.0", "4.6.0");
Require(!versions.Contains(server) && versions.Contains(other), "A peer retained approval after changing to an older version.");
versions.Update(server, "4.7.0", "4.7.0", "4.8.0", "4.8.0");
Require(!versions.Contains(server), "A client requiring a newer server was accepted.");
versions.Update(server, "4.7.0", "4.7.0", "invalid", "4.7.0");
Require(!versions.Contains(server), "Malformed version accepted.");
versions.Clear();
Require(!versions.Contains(other), "Approval survived world switch.");
for (int n = schema.Count; n < 2400; n++)
	schema.Register("Registry", n.ToString(), new(), typeof(int), true);
long before = GC.GetAllocatedBytesForCurrentThread();
for (int n = 0; n < 10000; n++)
	Require(schema.Lookup("A", "B_C", typeof(int)) == other, "Registration lost during repeated partial updates");
long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
Require(bytes < 1024, $"Unnecessary allocation per lookup: {bytes} bytes");
Console.WriteLine($"Sync registry: 2400 settings, 10000 lookups, {bytes} bytes allocated.");
Require(schema.ValidCount(true, 2401, true), "Versioned snapshot rejected");
Require(schema.ValidCount(true, 2400, false), "Unversioned snapshot rejected");
Require(!schema.ValidCount(true, 2400, true), "Incomplete snapshot accepted");
Require(!schema.ValidCount(true, 2402, true), "Oversized snapshot accepted");
Require(schema.ValidCount(false, 1, true), "Single-key hot reload rejected");
Require(!schema.ValidCount(false, 2401, true), "Extra delta key accepted");
Require(!schema.ValidCount(false, 0, true), "Empty delta accepted");
Require(!schema.ValidCount(false, -1, false), "Negative count accepted");
var parts = new AllInOne.ConfigSchemaSync.Fragments(2);
Require(parts.Add(1, 2, new byte[] { 3 }) == null, "Incomplete fragment sequence accepted");
void InvalidFragment(int index, int total)
{
	try { parts.Add(index, total, new byte[] { 9 }); }
	catch (InvalidDataException) { return; }
	throw new Exception($"Invalid fragment accepted: {index}/{total}");
}
InvalidFragment(1, 2);
InvalidFragment(-1, 2);
InvalidFragment(2, 2);
InvalidFragment(0, 3);
Require(parts.Add(0, 2, new byte[] { 1, 2 }).AsSpan().SequenceEqual(new byte[] { 1, 2, 3 }), "Out-of-order packet rebuilt incorrectly");
Console.WriteLine("Snapshot, delta and fragment validation passed.");
var timer = new AllInOne.ConfigSchemaSync.ReceiveTimeout();
Require(!timer.Expired(700), "Version negotiation must not trigger config timeouts");
timer.Wait(700);
timer.Wait(740);
Require(!timer.Expired(759) && timer.Expired(760), "An unrelated delta indefinitely delayed an incomplete snapshot");
timer.Clear();
Require(!timer.Expired(800), "An old timeout survived a session switch");
timer.Wait(800);
timer.Clear();
Require(!timer.Expired(900), "Completed packet failed after receipt");
