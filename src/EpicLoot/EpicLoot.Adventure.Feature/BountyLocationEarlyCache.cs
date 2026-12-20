using System;
using System.Collections;
using EpicLoot.Biomes;
using UnityEngine;

namespace EpicLoot.Adventure.Feature;

internal static class BountyLocationEarlyCache
{
	private const float IndexWaitTimeoutSeconds = 30f;

	public static void Reset()
	{
		AdventureCacheDriver.StopAll();
		WorldBiomeIndex.Reset();
	}

	public static IEnumerator TryGetBiomePoint(Heightmap.Biome biome, Action<bool, Vector3> onComplete)
	{
		if (biome == Heightmap.Biome.None || biome == Heightmap.Biome.All)
		{
			EpicLoot.LogErrorForce("Asked for an adventure spawn point in biome '" + BiomeDataManager.GetName(biome) + "', which is not a single biome. This is a configuration or caller error.");
			Fail(biome, "$mod_epicloot_adventure_locatefailed", onComplete);
			yield break;
		}
		WorldBiomeIndex.EnsureBuilt();
		float deadline = Time.unscaledTime + 30f;
		while (WorldBiomeIndex.State == BiomeIndexState.Building && Time.unscaledTime < deadline)
		{
			yield return null;
		}
		if (WorldBiomeIndex.State != BiomeIndexState.Ready)
		{
			EpicLoot.LogWarningForce("Cannot pick an adventure spawn point: the world biome index " + $"is {WorldBiomeIndex.State} after waiting {30f:0}s.");
			Fail(biome, "$mod_epicloot_adventure_locateunavailable", onComplete);
			yield break;
		}
		GetRadiusBand(biome, out var min, out var max);
		if (WorldBiomeIndex.TryFindPoint(biome, min, max, requireBand: true, out var point, out var candidatesTried))
		{
			EpicLoot.Log($"Picked {BiomeDataManager.GetName(biome)} spawn at ({point.x:0}, {point.z:0}) " + $"r={new Vector2(point.x, point.z).magnitude:0} ({candidatesTried} candidates)");
			onComplete?.Invoke(arg1: true, point);
		}
		else if (WorldBiomeIndex.TryFindPoint(biome, min, max, requireBand: false, out point, out candidatesTried))
		{
			float magnitude = new Vector2(point.x, point.z).magnitude;
			EpicLoot.LogWarning("No usable " + BiomeDataManager.GetName(biome) + " point inside the configured " + $"{min:0}-{max:0}m band ({WorldExtent.Describe()}); " + $"using the nearest at {magnitude:0}m instead ({candidatesTried} candidates).");
			onComplete?.Invoke(arg1: true, point);
		}
		else
		{
			EpicLoot.LogWarningForce("The world biome index has no usable " + BiomeDataManager.GetName(biome) + " location at a " + $"{WorldBiomeIndex.CellSize:0.#}m sample spacing " + $"({WorldBiomeIndex.CountCells(biome)} cells indexed, band {min:0}-{max:0}m). " + WorldBiomeIndex.DescribeRejections(biome, min, max) + ".");
			Fail(biome, "$mod_epicloot_adventure_locatefailed", onComplete);
		}
	}

	private static void Fail(Heightmap.Biome biome, string token, Action<bool, Vector3> onComplete)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null)
		{
			string text = Localization.instance.Localize(BiomeDataManager.GetLocalizationToken(biome));
			localPlayer.Message(MessageHud.MessageType.Center, Localization.instance.Localize(token, text));
		}
		onComplete?.Invoke(arg1: false, Vector3.zero);
	}

	internal static void GetRadiusBand(Heightmap.Biome biome, out float min, out float max)
	{
		float totalRadius = WorldExtent.TotalRadius;
		TreasureMapBiomeInfoConfig biomeInfoConfig = GetBiomeInfoConfig(biome);
		if (biomeInfoConfig == null)
		{
			EpicLoot.LogWarning("No adventure BiomeInfo entry for " + BiomeDataManager.GetName(biome) + "; searching the whole world for a spawn point. Add a TreasureMap.BiomeInfo entry to gate how far out this biome's bounties and maps are placed.");
			min = 0f;
			max = WorldExtent.PlayableRadius;
			return;
		}
		float num = (AdventureDataManager.Config.TreasureMap.ScaleRadiiToWorldSize ? WorldExtent.RadiusScale : 1f);
		min = Mathf.Clamp(Mathf.Min(biomeInfoConfig.MinRadius, biomeInfoConfig.MaxRadius) * num, 0f, totalRadius);
		max = Mathf.Clamp(Mathf.Max(biomeInfoConfig.MinRadius, biomeInfoConfig.MaxRadius) * num, 0f, totalRadius);
		if (max <= min)
		{
			EpicLoot.LogWarning("Adventure radius band for " + BiomeDataManager.GetName(biome) + " is empty after scaling " + $"({biomeInfoConfig.MinRadius}-{biomeInfoConfig.MaxRadius} x {num:0.###}); " + "searching the whole world instead.");
			min = 0f;
			max = WorldExtent.PlayableRadius;
		}
	}

	private static TreasureMapBiomeInfoConfig GetBiomeInfoConfig(Heightmap.Biome biome)
	{
		return AdventureDataManager.Config.TreasureMap.BiomeInfo.Find((TreasureMapBiomeInfoConfig x) => x.GetBiome() == biome);
	}
}
