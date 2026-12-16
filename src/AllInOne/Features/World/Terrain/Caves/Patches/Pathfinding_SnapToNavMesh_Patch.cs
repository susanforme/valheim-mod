using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;
using UnityEngine.AI;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Pathfinding), "SnapToNavMesh")]
internal static class Pathfinding_SnapToNavMesh_Patch
{
	private static readonly float[] ExtendedRanges = new float[4] { 1.5f, 3f, 6f, 12f };

	private static readonly float[] Ranges = new float[1] { 1f };

	private static bool Prefix(ref Vector3 point, bool extendedSearchArea, Pathfinding.AgentSettings settings, ref bool __result)
	{
		if (!VoxelWorld.IsUndergroundAt(point))
		{
			return true;
		}
		if (settings.m_canSwim)
		{
			point.y = Mathf.Max(30f - settings.m_swimDepth, point.y);
		}
		NavMeshQueryFilter filter = new NavMeshQueryFilter
		{
			agentTypeID = settings.m_build.agentTypeID,
			areaMask = settings.m_areaMask
		};
		float[] array = (extendedSearchArea ? ExtendedRanges : Ranges);
		foreach (float maxDistance in array)
		{
			if (NavMesh.SamplePosition(point, out var hit, maxDistance, filter))
			{
				point = hit.position;
				__result = true;
				return false;
			}
		}
		__result = false;
		return false;
	}
}
