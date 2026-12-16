using HarmonyLib;
using AllInOne.Terrain.Caves.Util;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(StaticPhysics), "PushUp")]
internal static class StaticPhysics_PushUp_Patch
{
	private static bool Prefix(StaticPhysics __instance)
	{
		Transform transform = __instance.transform;
		Vector3 position = transform.position;
		if (!VoxelWorld.TrySurfaceHeight(position, out var height) || position.y >= height - 0.35f)
		{
			return true;
		}
		if (VoxelWorld.IsGroundPendingAt(position))
		{
			return false;
		}
		if (!VoxelWorld.TrySampleSolid(position + Vector3.up * 0.3f, out var solid))
		{
			return true;
		}
		if (!solid)
		{
			return false;
		}
		if (!VoxelWorld.TryRelocateOutOfSolid(position, 0.3f, 0.5f, out var target) || target.y >= height - 1f)
		{
			return true;
		}
		if (Physics.Raycast(target + Vector3.up * 0.5f, Vector3.down, out var hitInfo, 2f, Layers.Terrain))
		{
			target.y = hitInfo.point.y;
		}
		transform.position = target;
		ZNetView nview = __instance.m_nview;
		if ((bool)nview && nview.IsValid() && nview.IsOwner())
		{
			nview.GetZDO().SetPosition(target);
		}
		return false;
	}
}
