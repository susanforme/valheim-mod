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
	internal static ConfigEntry<bool> Scene, Generation, Simulation, Structures, Persistence, Visuals;
	// The server synchronizes the feature switches. Tuning is identical in
	// every copy of this version, including the headless build.
	internal const int Grass = 8, Lod = 3, Zones = 30, Cooldown = 2;
	internal const float MaxDelay = 12f, Flicker = 45f;
	internal static float AdaptiveCeiling => Scene.Value || Generation.Value || TerrainJobs.Value ? 4f : 0f;
	internal static int Creation => Scene.Value ? 4 : 0;
	internal static int CreationLimit => Scene.Value ? 12 : 0;
	internal static int Removal => Scene.Value ? 2 : 0;
	internal static int UnloadLimit => Scene.Value ? 250 : 0;
	internal static int Sweep => Scene.Value ? 100 : 0;
	internal static int Locations => Generation.Value ? 4 : 0;
	internal static int QueuedTiles => TerrainJobs.Value ? 1 : 0;

	internal static ConfigEntry<float> BossRange;
	internal static ConfigEntry<float> Retention;

	internal static ConfigEntry<bool> SceneQueries, SpawnQueries, SupportGroups, TerrainJobs, SaveJobs;
	internal static ConfigEntry<bool> NavigationTiles, SolidHeights, SupportPairs;
	internal static ConfigEntry<bool> MeshBake, VertexColors, WorldLoading;
	internal static ConfigEntry<bool> FieldReads, ActiveAreas, MistQueries, VegetationSamples;
	internal static ConfigEntry<bool> ZoneOccupancy, LocationZones, ZdoWrites;
	internal static ConfigEntry<bool> AiPerception;
	internal static ConfigEntry<bool> Batch, HeightEdges, PaintEdges, Normals, Shore, Shine, ParallelMap;
	internal static ConfigEntry<float> ShoreWidth, ForestWidth;
	internal static ConfigEntry<ShoreGround> Ground;

	internal static void Initialize()
	{
		const string correctness = "Fixes - Correctness";
		const string terrain = "Fixes - Terrain";
		const string performance = "Fixes - Performance";
		const string memory = "Fixes - Server Memory";
		ConfigEntry<bool> Fix(string key, string group = correctness, bool enabled = true, bool local = false) =>
			ExtensionSettings.Bind("CommunityPatch", group, key, enabled, local: local);
		Scene = Fix("Scene streaming", performance);
		Generation = Fix("World generation", performance);
		TerrainJobs = Fix("Terrain and caves", performance);
		Simulation = Fix("World simulation", performance);
		Structures = Fix("Building support", performance);
		Persistence = Fix("World storage", performance);
		Visuals = Fix("Display optimization", performance, local: true);
		// Use the same entry for every sub-feature so live server changes
		// reach all existing guards without copying or caching option values.
		SceneQueries = ZoneOccupancy = Scene;
		VegetationSamples = LocationZones = ParallelMap = Generation;
		MeshBake = VertexColors = TerrainJobs;
		FieldReads = ActiveAreas = MistQueries = ZdoWrites = NavigationTiles =
			AiPerception = SolidHeights = SpawnQueries = Lookups = PortalDelay = Simulation;
		SupportPairs = SupportGroups = Structures;
		WorldLoading = SaveJobs = Unload = Persistence;
		Performance.Initialize();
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
	}

	internal static bool Active(this ConfigEntry<bool> rule) => rule.Value && Settings.Ready;
}
