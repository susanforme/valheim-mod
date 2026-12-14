// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;

namespace AllInOne.Flora;

internal static class StaticMembers
{
	internal static ManualLogSource ModLogger => AllInOnePlugin.Log;

	internal static ModConfig config;

	private static string customConfigPath;

	internal static readonly Dictionary<string, GameObject> prefabRefs = new Dictionary<string, GameObject>();

	internal static List<PieceDB> pieceRefs = new List<PieceDB>();

	internal static List<SaplingDB> saplingRefs = new List<SaplingDB>();

	internal static List<ModdedPlantDB> moddedCropRefs = new List<ModdedPlantDB>();

	internal static List<ModdedPlantDB> moddedSaplingRefs = new List<ModdedPlantDB>();

	internal static List<ExtraResource> deserializedExtraResources = new List<ExtraResource>();

	internal static bool piecesInitialized = false;

	internal static bool saplingsInitialized = false;

	internal static bool resolveMissingReferences = false;

	internal static bool isDedicatedServer = false;

	internal static AssetBundle assetBundle;

	internal static readonly Dictionary<string, Texture2D> cachedTextures = new Dictionary<string, Texture2D>();

	internal static readonly Dictionary<Texture2D, Sprite> cachedSprites = new Dictionary<Texture2D, Sprite>();

	internal const Heightmap.Biome TemperateBiomes = Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains;

	internal const Heightmap.Biome StandardCropBiomes = Heightmap.Biome.Meadows | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains | Heightmap.Biome.AshLands;

	internal const Heightmap.Biome HardyCropBiomes = Heightmap.Biome.Meadows | Heightmap.Biome.Swamp | Heightmap.Biome.BlackForest | Heightmap.Biome.Plains | Heightmap.Biome.AshLands | Heightmap.Biome.Mistlands;

	internal static Heightmap.Biome AllBiomes = PluginUtils.GetBiomeMask((Heightmap.Biome[])Enum.GetValues(typeof(Heightmap.Biome)));

	internal static readonly int PlaceAnywhereHash = SaveKeys.FloraPlaceAnywhere.GetStableHashCode();

	internal static string[] layersForPieceRemoval = new string[4] { "item", "piece_nonsolid", "Default_small", "Default" };

	internal static string CustomConfigPath => customConfigPath ?? (customConfigPath = PluginUtils.SetupConfigDirectory());

	internal static void Dbgl(string message, bool forceLog = false, LogLevel level = LogLevel.Info)
	{
		if (forceLog || config.EnableDebugMessages)
		{
			ModLogger.Log(level, message);
		}
	}
}
