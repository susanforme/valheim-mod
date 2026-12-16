using System;
using AllInOne.Terrain.Caves.Voxels;
using AllInOne.Terrain.Water;
using HarmonyLib;

namespace AllInOne;

// Keep terrain lifetime hooks separate from client command registration.
[HarmonyPatch]
internal static class TerrainLifecycle
{
	[HarmonyPostfix, HarmonyPatch(typeof(ZNetScene), "Awake")]
	private static void Start(ZNetScene __instance) => TerrainDomain.StartWorld(__instance);

	[HarmonyPrefix, HarmonyPatch(typeof(ZNetScene), "OnDestroy")]
	private static void End(ZNetScene __instance) => TerrainDomain.EndWorld(__instance);

	[HarmonyPrefix, HarmonyPatch(typeof(Heightmap), "OnDestroy")]
	private static void BeforeUnload(Heightmap __instance)
	{
		if (__instance.IsDistantLod) return;
		// Water still needs the height samples and the voxel field.
		try
		{
			TerrainDomain.FlushSurface(__instance);
			WaterSystem.HeightmapDestroyed(__instance);
		}
		catch (Exception e) { WaterPatches.Report(nameof(BeforeUnload), e); }
		finally { TerrainDomain.ForgetSurface(__instance); }
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Heightmap), "OnDestroy")]
	private static void AfterUnload(Heightmap __instance)
	{
		// Vanilla has removed this tile from the heightmap lookup by now.
		if (__instance.IsDistantLod) DistantLod.Unregister(__instance);
		else VoxelWorld.OnHeightmapDestroyed(__instance);
	}

	// Game.Shutdown resets scene views before ZNet.Shutdown saves the world.
	// Materialize pending records while those views are still valid. Never
	// instantiate records from inside ZNetScene's instance enumeration.
	[HarmonyPrefix, HarmonyPatch(typeof(Game), "Shutdown")]
	private static void BeforeShutdown(bool saveWorld)
	{
		if (saveWorld) TerrainDomain.Save();
	}

	[HarmonyPrefix, HarmonyPatch(typeof(ZNet), "SaveWorld")]
	private static void BeforeSave(ZNet __instance)
	{
		if (ReferenceEquals(__instance, ZNet.instance)) TerrainDomain.Save();
	}
}
