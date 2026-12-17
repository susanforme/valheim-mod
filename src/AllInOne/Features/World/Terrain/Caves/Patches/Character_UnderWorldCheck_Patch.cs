using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Character), "UnderWorldCheck")]
internal static class Character_UnderWorldCheck_Patch
{
	[HarmonyPrefix, HarmonyAfter("server_devcommands")]
	private static bool AllInOne_CheckTerrain(Character __instance, bool __runOriginal)
	{
		if (!__runOriginal) return false;
		if (Rescue.IsNoClipping(__instance))
		{
			__instance.m_underWorldCheckTimer = 0f;
			return false;
		}
		var probe = new VoxelWorld.GroundProbe(__instance.transform.position);
		if (probe.Pending)
		{
			__instance.m_underWorldCheckTimer = 0f;
			return false;
		}
		if (!probe.Solid(1f, out var solid))
		{
			return true;
		}
		if (!solid)
		{
			__instance.m_underWorldCheckTimer = 0f;
			return false;
		}
		if (!probe.Lift(1f, 1.5f, out var target) && !probe.Lift(1f, 1.5f, out target, anyHeight: true))
		{
			return true;
		}
		Rescue.PlaceAt(__instance, target);
		__instance.m_underWorldCheckTimer = 0f;
		return false;
	}
}
