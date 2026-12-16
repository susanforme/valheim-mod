using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Fireplace), "CheckUnderTerrain")]
internal static class Fireplace_CheckUnderTerrain_Patch
{
	private static bool Prefix(Fireplace __instance)
	{
		Vector3 position = __instance.transform.position;
		VoxelZone zone = VoxelWorld.GetZone(Heightmap.FindHeightmap(position));
		if (zone == null || !zone.IsActive)
		{
			return true;
		}
		if (!Heightmap.GetHeight(position, out var height) || !(height > position.y + __instance.m_checkTerrainOffset))
		{
			return true;
		}
		__instance.m_blocked = false;
		if (__instance.m_disableCoverCheck)
		{
			return false;
		}
		if (zone.SampleSolid(position + Vector3.up * 0.5f) || Physics.Raycast(position + Vector3.up * __instance.m_coverCheckOffset, Vector3.up, out var _, 0.5f, Fireplace.m_solidRayMask) || (__instance.m_smokeSpawner != null && __instance.m_smokeSpawner.IsBlocked()))
		{
			__instance.m_blocked = true;
		}
		return false;
	}
}
