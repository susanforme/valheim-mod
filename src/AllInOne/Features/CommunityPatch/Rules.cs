using BepInEx.Configuration;

namespace AllInOne.CommunityPatch;

internal enum ShoreGround
{
	[LocalizedDescription("CommunityPatch.shore.BlackForest")] BlackForest,
	[LocalizedDescription("CommunityPatch.shore.Ashlands")] Ashlands
}

internal static class Rules
{
	internal static ConfigEntry<bool> Stamina, Icons, Items, Amount, Discovery, Spawners, Patrol,
		StandEffects, StandSlots, Cloth, Unlock, Grid, Sleep, Dirty, Rotation, Duplicate, Evict,
		Repellent, Attraction, Aspects, Paint, Compiler, Lookups, Unload, Water, Tabs, Bed, Map, Trigger, Graphics, Projectile, Orphans, PortalDelay;
	internal static ConfigEntry<int> Grass, Lod, Sweep, Zones, Cooldown, Locations, UnloadLimit, Burst;
	internal static ConfigEntry<float> MaxDelay, Flicker, BossRange;
	internal static ConfigEntry<float> Retention;

	internal static ConfigEntry<bool> Batch, HeightEdges, PaintEdges, Normals, Shore, Shine, ParallelMap;
	internal static ConfigEntry<float> ShoreWidth, ForestWidth;
	internal static ConfigEntry<ShoreGround> Ground;

	internal static bool AddedIn471(string id, ConfigDefinition key) => id == "valheimmods.ValPerfPatcher"
		? key.Section == "Fixes" && key.Key == "Base game: biome map on all CPU cores"
		: key.Section == "Client config" && key.Key == "Building Render Batching" ||
		  key.Section == "Fixes - Terrain" && key.Key is "Fix Terrain Height Seams" or "Fix Terrain Paint Seams" or
			  "Fix Terrain Seams" or "Fix Swamp Plains Shore Seams" or "Fix Plains Border Shine" or
			  "Swamp Plains Blend Sharpness" or "Black Forest Plains Blend Sharpness" or "Swamp Plains Bridge Ground";

	internal static void Initialize()
	{
		Performance.Initialize();
		const string correctness = "Fixes - Correctness";
		const string terrain = "Fixes - Terrain";
		const string performance = "Fixes - Performance";
		const string memory = "Fixes - Server Memory";
		ConfigEntry<bool> Fix(string key, string group = correctness, bool enabled = true, bool local = false) =>
			ExtensionSettings.Bind("CommunityPatch", group, key, enabled, local: local);

		ParallelMap = ExtensionSettings.Bind("CommunityPatch", "Fixes", "Base game: biome map on all CPU cores", true);
		Batch = ExtensionSettings.Bind("CommunityPatch", "Client config", "Building Render Batching", true, local: true);
		HeightEdges = Fix("Fix Terrain Height Seams", terrain, local: true);
		PaintEdges = Fix("Fix Terrain Paint Seams", terrain, local: true);
		Normals = Fix("Fix Terrain Seams", terrain, local: true);
		Shore = Fix("Fix Swamp Plains Shore Seams", terrain, local: true);
		Shine = Fix("Fix Plains Border Shine", terrain, local: true);
		ShoreWidth = ExtensionSettings.Bind("CommunityPatch", terrain, "Swamp Plains Blend Sharpness", 3f, new AcceptableValueRange<float>(1, 8), true);
		ForestWidth = ExtensionSettings.Bind("CommunityPatch", terrain, "Black Forest Plains Blend Sharpness", 3f, new AcceptableValueRange<float>(1, 8), true);
		Ground = ExtensionSettings.Bind("CommunityPatch", terrain, "Swamp Plains Bridge Ground", ShoreGround.BlackForest, local: true);

		Stamina = Fix("Fix Negative Stamina");
		Icons = Fix("Fix Item Icon Crash", local: true);
		Items = Fix("Fix Non-Item ObjectDB Entries");
		Amount = Fix("Fix Recipe Amount Crash");
		Discovery = Fix("Fix Recipe Discovery");
		Spawners = Fix("Fix Spawner Null Prefabs");
		Patrol = Fix("Clear Patrol Point On Taming");
		StandEffects = Fix("Fix Armor Stand Poses");
		StandSlots = Fix("Fix Old Armor Stand Slots");
		Cloth = Fix("Fix Cloth Wind Shelter Errors", local: true);
		Unlock = Fix("Fix Unlock Message Error On Death", local: true);
		Grid = Fix("Fix Container Grid Alignment", local: true);
		Sleep = Fix("Fix Slow Sleep Skip");
		Dirty = Fix("Fix Unsaved Client Changes");
		Rotation = Fix("Repair Saved Rotations", enabled: false);
		Duplicate = Fix("Tolerate Duplicate ZDOs On Load");
		Repellent = Fix("Fix Anti-Sting Concoction");
		Attraction = Fix("Fix Love Potion Spawns");
		Aspects = Fix("Fix Kall Aspect Phase");
		Paint = Fix("Fix Terrain Paint Mask Indexing", terrain);
		Compiler = Fix("Fix Terrain Compiler Init Race", terrain);
		Evict = Fix("Evict Dead ZDO Records", memory, false);
		Retention = ExtensionSettings.Bind("CommunityPatch", memory, "Dead ZDO Retain Seconds", 600f,
			new AcceptableValueRange<float>(60f, 3600f));
		Water = Fix("Fix Unbuilt Water Depth", local: true);
		Bed = Fix("Fix Lost Bed Spawn Point");
		Map = Fix("Fix Map Auto-Close", local: true);
		BossRange = ExtensionSettings.Bind("CommunityPatch", correctness, "Map Auto-Close Boss Range", 100f,
			new AcceptableValueRange<float>(0f, 1000f), local: true);
		Trigger = Fix("Fix Area Damage Log Spam");
		Graphics = Fix("Fix Settings Window Disconnect", local: true);
		Projectile = Fix("Fix Projectile Rotation Spam");
		Orphans = Fix("Fix Object Unload Crash");
		Tabs = Fix("Fix Build Menu Tab Keys", local: true);
		Lookups = Fix("Index ObjectDB", performance);
		PortalDelay = Fix("Fix Portal Destination Send Delay", performance);
		Unload = Fix("Fix Hourly Server Freeze", performance);
		MaxDelay = ExtensionSettings.Bind("CommunityPatch", performance, "Asset Unload Max Delay", 12f,
			new AcceptableValueRange<float>(0f, 168f));
		Flicker = ExtensionSettings.Bind("CommunityPatch", "Client config", "Light Flicker Distance", 45f,
			new AcceptableValueRange<float>(10f, 200f), local: true);

		ConfigEntry<int> Budget(string key, int value, int min, int max) =>
			ExtensionSettings.Bind("CommunityPatch", performance, key, value, new AcceptableValueRange<int>(min, max));
		UnloadLimit = Budget("Object Unload Frame Budget", 250, 0, 20000);
		Burst = Budget("Spawn Burst Divisor", 100, 10, 2000);
		Grass = Budget("Grass Rebuild Budget", 8, 1, 64);
		Lod = Budget("Distant Terrain Rebuild Budget", 3, 1, 9);
		Sweep = Budget("Object Unload Sweep Interval", 100, 0, 1000);
		Zones = Budget("Zone Generation Frame Budget", 30, 10, 100);
		Cooldown = Budget("Zone Generation Cooldown Ticks", 2, 0, 10);
		Locations = Budget("Location Spawn Budget", 4, 0, 50);
	}

	internal static bool Active(this ConfigEntry<bool> rule) => rule.Value && Settings.Ready;
}
