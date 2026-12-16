using AllInOne.Terrain.Caves.Voxels;
using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

[HarmonyPatch(typeof(TerrainComp), "Update")]
internal static class DeferredTerrain
{
	private static void Postfix(TerrainComp __instance)
	{
		if (__instance.m_initialized && __instance.m_hmap)
			VoxelWorld.PollComp(__instance);
	}

	private sealed class Retry { internal float After; }
	private static readonly ConditionalWeakTable<TerrainComp, Retry> Waiting = new();

	private static bool Prefix(TerrainComp __instance)
	{
		if ((__instance.m_initialized && __instance.m_hmap) || !Rules.Compiler.Active()) return true;
		var retry = Waiting.GetOrCreateValue(__instance);
		if (Time.time < retry.After) return false;
		retry.After = Time.time + 0.5f;
		var view = __instance.m_nview;
		if (!view || !view.IsValid()) return false;
		var position = __instance.transform.position;
		var map = __instance.m_hmap ? __instance.m_hmap : Heightmap.FindHeightmap(position);
		if (!map) return false;
		// Leave a competing compiler and both saved ZDOs intact.
		var existing = TerrainComp.FindTerrainCompiler(position);
		if (existing && existing != __instance) return false;
		retry.After = float.PositiveInfinity;
		__instance.m_hmap = map;
		if (!TerrainComp.s_instances.Contains(__instance)) TerrainComp.s_instances.Add(__instance);
		if (!__instance.m_initialized)
		{
			view.Register<ZPackage>("RPC_ApplyOperation", __instance.RPC_ApplyOperation);
			__instance.Initialize();
		}
		__instance.CheckLoad();
		Waiting.Remove(__instance);
		return false;
	}
}

[HarmonyPatch]
internal static class TerrainPaint
{
	[HarmonyPrefix, HarmonyPatch(typeof(Heightmap), "SetPaintMask")]
	private static bool Pixel(Heightmap __instance, int x, int y, Color paint)
	{
		if (!Rules.Paint.Active()) return true;
		if ((uint)x <= __instance.m_width && (uint)y <= __instance.m_width && __instance.m_paintMask)
			__instance.m_paintMask.SetPixel(x, y, paint);
		return false;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(TerrainComp), "UpdatePaintMask")]
	private static bool Apply(TerrainComp __instance, Heightmap hmap)
	{
		if (!Rules.Paint.Active()) return true;
		if (!__instance.m_initialized || !__instance.m_nview || !__instance.m_nview.IsValid() ||
			!__instance.m_nview.IsOwner()) return false;
		int side = __instance.m_width + 1;
		if (__instance.m_modifiedPaint.Length < side * side || __instance.m_paintMask.Length < side * side) return true;
		for (int i = 0; i < side * side; ++i)
			if (__instance.m_modifiedPaint[i]) __instance.m_paintMask[i].a = hmap.GetPaintMask(i % side, i / side).a;
		__instance.Save();
		hmap.Poke();
		return false;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Heightmap), "UpdateTerrainAlpha", typeof(Heightmap))]
	private static bool Alpha(Heightmap hmap, ref bool __result)
	{
		if (!Rules.Paint.Active()) return true;
		int side = hmap.m_width + 1;
		var terrain = HeightmapBuilder.instance.RequestTerrainSync(hmap.transform.position, hmap.m_width,
			hmap.m_scale, hmap.IsDistantLod, WorldGenerator.instance);
		bool changed = false;
		for (int i = 0; i < side * side; ++i)
		{
			var pixel = hmap.GetPaintMask(i % side, i / side);
			float alpha = terrain.m_baseMask[i].a;
			if (pixel.a == alpha) continue;
			pixel.a = alpha;
			hmap.SetPaintMask(i % side, i / side, pixel);
			changed = true;
		}
		if (changed) hmap.GetAndCreateTerrainCompiler().UpdatePaintMask(hmap);
		__result = changed;
		return false;
	}
}
