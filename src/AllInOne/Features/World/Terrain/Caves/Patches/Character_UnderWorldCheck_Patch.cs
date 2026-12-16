using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Character), "UnderWorldCheck")]
internal static class Character_UnderWorldCheck_Patch
{
	private static bool Prefix(Character __instance)
	{
		if (Rescue.IsNoClipping(__instance))
		{
			__instance.m_underWorldCheckTimer = 0f;
			return false;
		}
		Vector3 position = __instance.transform.position;
		if (VoxelWorld.IsGroundPendingAt(position))
		{
			__instance.m_underWorldCheckTimer = 0f;
			return false;
		}
		if (!VoxelWorld.TrySampleSolid(position + Vector3.up, out var solid))
		{
			return true;
		}
		if (!solid)
		{
			__instance.m_underWorldCheckTimer = 0f;
			return false;
		}
		if (!VoxelWorld.TryRelocateOutOfSolid(position, 1f, 1.5f, out var target) && !VoxelWorld.TryRelocateOutOfSolid(position, 1f, 1.5f, out target, anyHeight: true))
		{
			return true;
		}
		Rescue.PlaceAt(__instance, target);
		__instance.m_underWorldCheckTimer = 0f;
		return false;
	}
}
