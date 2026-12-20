// Adapted from Chistix Dry Pits 1.0.0 (plugin 0.3.0), with permission.
using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Terrain.Water;

[HarmonyPatch]
internal static class WaterPatches
{
	private static float nextReport;
	internal static void Report(string where, Exception error)
	{
		if (Time.realtimeSinceStartup < nextReport) return;
		nextReport = Time.realtimeSinceStartup + 10f;
		AllInOnePlugin.Log.LogError(string.Format("Local water failed in {0}. {1}", where, error.Message));
	}

	// Capture after world generation and before player edits. The original
	// terrain determines which submerged samples are permanent ocean sources.
	[HarmonyPrefix, HarmonyPatch(typeof(TerrainComp), "ApplyToHeightmap")]
	private static void Capture(float[] baseHeights, Heightmap hm) => WaterSystem.CaptureBase(hm, baseHeights);

	internal static void TerrainChanged(Heightmap __instance)
	{
		try { WaterSystem.HeightsChanged(__instance); }
		catch (Exception e) { Report(nameof(TerrainChanged), e); }
	}

	// Vanilla Floating, swimming, ships, fish, buildings and the camera all
	// read this volume. Leave custom river and pond volumes alone.
	[HarmonyPostfix, HarmonyPatch(typeof(WaterVolume), "GetWaterSurface")]
	private static void AllInOne_Surface(WaterVolume __instance, Vector3 point, ref float __result)
	{
		if (!WaterSystem.Active || (!WaterSystem.QueryActive && DungeonVolumes.Count == 0)
			|| (object)__instance.m_heightmap == null || TerrainTools.RiverWater.Owns(__instance)) return;
		if (DungeonVolumes.Contains(point, .3f))
			__result = -10000f;
		else if (WaterSystem.QueryActive && WaterSystem.Grid.Query(point.x, point.z, out bool wet, out float level))
		{
			if (!wet) { __result = -10000f; return; }
			// Retain the ocean wave at the mouth, not in a disconnected pit
			// or high channel where a wave can lift the entire water column.
			float sea = ZoneSystem.instance.m_waterLevel;
			float blend = Mathf.Abs(level) / TerrainTools.RiverWater.SeaBlend;
			__result = Mathf.Lerp(__result, sea, blend) + level;
		}
	}

	[HarmonyPostfix, HarmonyPatch(typeof(DungeonGenerator), "Generate", typeof(int), typeof(ZoneSystem.SpawnMode))]
	private static void DungeonGenerated(DungeonGenerator __instance, ZoneSystem.SpawnMode mode)
	{
		if (mode == ZoneSystem.SpawnMode.Full) DungeonLoaded(__instance);
	}

	[HarmonyPostfix, HarmonyPatch(typeof(DungeonGenerator), "Spawn")]
	private static void DungeonLoaded(DungeonGenerator __instance)
	{
		try { DungeonVolumes.FromGenerator(__instance); }
		catch (Exception e) { Report(nameof(DungeonLoaded), e); }
	}

	[HarmonyPrefix, HarmonyPatch(typeof(DungeonGenerator), "OnDestroy")]
	private static void DungeonUnloaded(DungeonGenerator __instance) => DungeonVolumes.Remove(__instance.gameObject);

	[HarmonyPostfix, HarmonyPatch(typeof(Location), "Awake")]
	private static void LocationLoaded(Location __instance)
	{
		try { DungeonVolumes.FromLocation(__instance); }
		catch (Exception e) { Report(nameof(LocationLoaded), e); }
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Location), "OnDestroy")]
	private static void LocationUnloaded(Location __instance) => DungeonVolumes.Remove(__instance.gameObject);

	[HarmonyPrefix, HarmonyPatch(typeof(ZNetView), "ResetZDO")]
	private static void BeforeViewReset(ZNetView __instance)
	{
		try { WaterSystem.BeforeViewReset(__instance); }
		catch (Exception e) { Report(nameof(BeforeViewReset), e); }
	}
}

[HarmonyPatch(typeof(BaseAI), "IsValidRandomMovePoint")]
internal static class DryDungeonFloors
{
	private static void Prefix(BaseAI __instance, Vector3 point, out bool __state)
	{
		__state = __instance.m_avoidWater && WaterSystem.Active && DungeonVolumes.Contains(point, 1f);
		if (__state) __instance.m_avoidWater = false;
	}

	private static void Finalizer(BaseAI __instance, bool __state)
	{
		if (__state) __instance.m_avoidWater = true;
	}
}
