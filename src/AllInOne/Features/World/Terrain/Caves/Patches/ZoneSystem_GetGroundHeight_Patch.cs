using System;
using HarmonyLib;
using AllInOne.Terrain.Caves.Util;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(ZoneSystem), "GetGroundHeight", new Type[] { typeof(Vector3) })]
internal static class ZoneSystem_GetGroundHeight_Patch
{
	private const float LocalCastStartOffset = 3f;

	private const float LocalCastDistance = 50f;

	private static bool Prefix(Vector3 p, ref float __result)
	{
		Vector3 vector = p;
		if (!VoxelWorld.IsCarvedZoneAt(vector))
		{
			return true;
		}
		Vector3 origin = vector;
		origin.y = vector.y + 3f;
		if (!Physics.Raycast(origin, Vector3.down, out var hitInfo, 50f, Layers.Terrain))
		{
			return true;
		}
		__result = hitInfo.point.y;
		return false;
	}
}
