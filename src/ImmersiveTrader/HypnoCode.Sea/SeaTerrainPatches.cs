using System;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaTerrainPatches
{
	[HarmonyPatch(typeof(WorldGenerator), "Initialize")]
	internal static class Init
	{
		private static void Postfix()
		{
			SeaTerrain.Rebuild();
		}
	}

	[HarmonyPatch(typeof(WorldGenerator), "GetBiome", new Type[]
	{
		typeof(float),
		typeof(float),
		typeof(float),
		typeof(bool)
	})]
	internal static class Biome
	{
		private static void Postfix(float wx, float wy, bool waterAlwaysOcean, ref Heightmap.Biome __result)
		{
			if (SeaTerrain.Active && SeaTerrain.InBiome(wx, wy, SeaTerrain.BiomeDistance, out var site, out var lx, out var lz))
			{
				__result = ((waterAlwaysOcean && site.Land.Height(lx, lz) <= 0f) ? Heightmap.Biome.Ocean : site.Biome);
			}
		}
	}

	[HarmonyPatch(typeof(WorldGenerator), "GetBiomeHeight")]
	internal static class BiomeHeight
	{
		private static void Postfix(float wx, float wy, ref float __result, ref Color mask)
		{
			if (SeaTerrain.Active)
			{
				SeaTerrain.Height(wx, wy, ref __result, ref mask);
			}
		}
	}

	[HarmonyPatch(typeof(WorldGenerator), "GetBiomeSector", new Type[]
	{
		typeof(int),
		typeof(int),
		typeof(bool)
	})]
	internal static class Sector
	{
		private static void Postfix(int gridx, int gridy, ref BiomeSector __result)
		{
			if (SeaTerrain.Active)
			{
				float wx = AltBiomeWorldData.MapSpaceToWorldSpace(gridx);
				float wz = AltBiomeWorldData.MapSpaceToWorldSpace(gridy);
				if (SeaTerrain.InBiome(wx, wz, SeaTerrain.SectorDistance, out var site, out var _, out var _))
				{
					__result = site.Sector ?? BiomeSector.EmptyMeadows;
				}
			}
		}
	}

	[HarmonyPatch(typeof(SpawnSystem), "UpdateSpawnList")]
	internal static class NoSpawns
	{
		private static bool Prefix(SpawnSystem __instance)
		{
			if (SeaTerrain.Active)
			{
				return !SeaTerrain.NearIsland(__instance.transform.position, 70f);
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(ZoneSystem), "InsideClearArea")]
	internal static class ClearOfPlants
	{
		private static void Postfix(Vector3 point, ref bool __result)
		{
			if (__result || !SeaTerrain.Active)
			{
				return;
			}
			TerrainSite[] table = SeaTerrain.Table;
			for (int i = 0; i < table.Length; i++)
			{
				if (SeaTerrain.Locate(table[i], point.x, point.z, out var lx, out var lz) && table[i].Land.NoPlants(lx, lz))
				{
					__result = true;
					break;
				}
			}
		}
	}
}
