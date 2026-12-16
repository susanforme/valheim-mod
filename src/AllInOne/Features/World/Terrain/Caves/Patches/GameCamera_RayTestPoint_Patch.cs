using System;
using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(GameCamera), "RayTestPoint", new Type[]
{
	typeof(Vector3),
	typeof(Vector3),
	typeof(Vector3),
	typeof(float),
	typeof(float)
}, new ArgumentType[]
{
	ArgumentType.Normal,
	ArgumentType.Normal,
	ArgumentType.Normal,
	ArgumentType.Normal,
	ArgumentType.Out
})]
internal static class GameCamera_RayTestPoint_Patch
{
	private static void Postfix(GameCamera __instance, Vector3 point, ref float distance)
	{
		if (__instance.m_snowDistTarget != 0f && VoxelWorld.IsUndergroundAt(point))
		{
			__instance.m_snowDistTarget = 0f;
			__instance.m_snowDist = distance;
		}
	}
}
