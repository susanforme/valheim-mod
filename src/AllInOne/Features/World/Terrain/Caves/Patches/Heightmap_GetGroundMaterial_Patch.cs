using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Heightmap), "GetGroundMaterial")]
internal static class Heightmap_GetGroundMaterial_Patch
{
	private static void Postfix(Vector3 point, ref FootStep.GroundMaterial __result)
	{
		FootStep.GroundMaterial groundMaterial = __result;
		bool flag = ((groundMaterial == FootStep.GroundMaterial.Snow || groundMaterial == FootStep.GroundMaterial.SnowDeep || groundMaterial == FootStep.GroundMaterial.SnowVeryDeep) ? true : false);
		if (flag && VoxelWorld.IsUndergroundAt(point))
		{
			__result = FootStep.GroundMaterial.GenericGround;
		}
	}
}
