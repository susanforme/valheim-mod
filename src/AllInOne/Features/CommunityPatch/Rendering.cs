using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch.Client;

[HarmonyPatch(typeof(ClutterSystem), "GeneratePatches")]
internal static class Grass
{
	[HarmonyPrefix, HarmonyPriority(Priority.Last)]
	private static bool AllInOne_Grass(ClutterSystem __instance, Vector3 center, bool rebuildAll)
	{
		if (!Settings.Ready || !Rules.Visuals.Value || __instance.m_menuHack || __instance.m_grassPatchSize <= 0) return true;
		bool adaptive = FrameBudget.Adaptive;
		if (!adaptive && !rebuildAll) return true;
		using FrameBudget.Slice? slice = adaptive ? FrameBudget.Enter() : null;
		long deadline = adaptive ? DisplayWork.Deadline(slice.Value) : long.MaxValue;
		var origin = __instance.GetVegPatch(center);
		float size = __instance.m_grassPatchSize;
		int radius = Mathf.CeilToInt((__instance.m_distance - size / 2f) / size);
		int remaining = rebuildAll ? Rules.Grass : 1;
		if (adaptive) remaining = DisplayWork.GrassSlots(slice.Value, deadline, remaining);
		// Continue visiting live patches after the budget runs out to refresh their lifetime.
		void Visit(int x, int y)
		{
			bool generated = remaining == 0;
			__instance.GeneratePatch(center, new Vector2Int(origin.x + x, origin.y + y), ref generated, false);
			if (remaining > 0 && generated)
				remaining = adaptive ? DisplayWork.GrassGenerated(remaining, deadline) : remaining - 1;
		}
		Visit(0, 0);
		for (int ring = 1; ring <= radius; ++ring)
		{
			for (int x = -ring; x <= ring; ++x) { Visit(x, -ring); Visit(x, ring); }
			for (int y = 1 - ring; y < ring; ++y) { Visit(-ring, y); Visit(ring, y); }
		}
		if (rebuildAll && remaining == 0) __instance.m_forceRebuild = true;
		return false;
	}
}

[HarmonyPatch(typeof(TerrainLod))]
internal static class DistantTerrain
{
	[HarmonyPrefix, HarmonyPriority(Priority.Last), HarmonyPatch("RebuildAllHeightmaps")]
	private static bool AllInOne_Rebuild(TerrainLod __instance)
	{
		int left = Rules.Lod;
		if (!Settings.Ready || !Rules.Visuals.Value) return true;
		using var slice = FrameBudget.Enter();
		long deadline = DisplayWork.Deadline(slice);
		bool started = false;
		foreach (var tile in __instance.m_heightmaps)
		{
			if (tile.m_state == TerrainLod.HeightmapState.Done) continue;
			if (left-- == 0 || !DisplayWork.AllowLod(deadline, !started)) return false;
			started = true;
			__instance.RebuildHeightmap(tile);
		}
		__instance.m_heightmapState = TerrainLod.HeightmapState.Done;
		return false;
	}

	[HarmonyPrefix, HarmonyPatch("IsTerrainReady", typeof(TerrainLod.HeightmapWithOffset))]
	private static bool Ready(TerrainLod.HeightmapWithOffset heightmapWithOffset, ref bool __result)
	{
		if (heightmapWithOffset.m_state != TerrainLod.HeightmapState.Done) return true;
		__result = true;
		return false;
	}
}

[HarmonyPatch(typeof(LightFlicker))]
internal static class DistantLights
{
	private sealed class Sample
	{
		internal int Next;
		internal bool Visible;
		internal LightLod Lod;
	}
	private static readonly ConditionalWeakTable<LightFlicker, Sample> Samples = new();
	private static Vector3 origin;
	private static int frame = -1;

	[HarmonyPrefix, HarmonyPatch("CustomUpdate")]
	private static bool AllInOne_Visible(LightFlicker __instance)
	{
		if (__instance.m_ttl > 0 || !Player.m_localPlayer || !Rules.Visuals.Value) return true;
		if (!Samples.TryGetValue(__instance, out var sample))
		{
			Samples.Add(__instance, new Sample { Lod = __instance.GetComponent<LightLod>() });
			return true;
		}
		int now = Time.frameCount;
		if (sample.Next > now) return sample.Visible;
		if (frame != now) { origin = Player.m_localPlayer.transform.position; frame = now; }
		float distance = Rules.Flicker;
		if (sample.Lod && sample.Lod.m_lightLod) distance = Mathf.Max(distance, sample.Lod.m_lightDistance);
		sample.Next = now + 10;
		return sample.Visible = (__instance.transform.position - origin).sqrMagnitude <= distance * distance;
	}

	[HarmonyPostfix, HarmonyPatch("ApplySettings")]
	private static void Changed(LightFlicker __instance) => Samples.Remove(__instance);

	[HarmonyPostfix, HarmonyPatch("OnDisable")]
	private static void Disabled(LightFlicker __instance) => Samples.Remove(__instance);
}

[HarmonyPatch]
internal static class WaterDepth
{
	private static readonly ConditionalWeakTable<Heightmap, System.Collections.Generic.List<WaterVolume>> Waiting = new();

	[HarmonyPostfix, HarmonyPatch(typeof(WaterVolume), "DetectWaterDepth")]
	private static void Detect(WaterVolume __instance)
	{
		var tile = __instance.m_heightmap;
		if (!tile || !Rules.Water.Value || tile.m_heights.Count == (tile.m_width + 1) * (tile.m_width + 1)) return;
		var list = Waiting.GetOrCreateValue(tile);
		if (!list.Contains(__instance)) list.Add(__instance);
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Heightmap), "UpdateCornerDepths")]
	private static void Built(Heightmap __instance)
	{
		if (!Waiting.TryGetValue(__instance, out var list)) return;
		Waiting.Remove(__instance);
		if (!Rules.Water.Value) return;
		foreach (var water in list)
		{
			if (!water || water.m_heightmap != __instance) continue;
			water.m_oneDepth = -1;
			water.DetectWaterDepth();
			water.SetupMaterial();
		}
	}
}
