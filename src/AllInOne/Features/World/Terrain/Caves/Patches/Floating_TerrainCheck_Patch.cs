using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Floating), "TerrainCheck")]
internal static class Floating_TerrainCheck_Patch
{
	private static bool Prefix(Floating __instance)
	{
		if (!__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner())
		{
			return true;
		}
		Vector3 position = __instance.transform.position;
		if (!VoxelWorld.TrySurfaceHeight(position, out var height) || position.y - height >= -1f)
		{
			return true;
		}
		return !Rescue.HandleTerrainCheck(__instance.transform, __instance.m_body, 0.3f, 0.5f);
	}
}
