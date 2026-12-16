using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Pathfinding), "IsUnderTerrain")]
internal static class Pathfinding_IsUnderTerrain_Patch
{
	private static bool Prefix(Vector3 p, ref bool __result)
	{
		VoxelZone activeZoneAt = VoxelWorld.GetActiveZoneAt(p);
		if (activeZoneAt == null)
		{
			return true;
		}
		__result = activeZoneAt.SampleSolid(p + Vector3.up);
		return false;
	}
}
