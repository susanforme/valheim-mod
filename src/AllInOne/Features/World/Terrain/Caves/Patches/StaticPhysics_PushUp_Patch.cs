using HarmonyLib;
using AllInOne.Terrain.Caves.Util;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(StaticPhysics), "PushUp")]
internal static class StaticPhysics_PushUp_Patch
{
	[HarmonyPrefix]
	private static bool AllInOne_CheckTerrain(StaticPhysics __instance)
	{
		Transform transform = __instance.transform;
		Vector3 position = transform.position;
		var probe = new VoxelWorld.GroundProbe(position);
		if (!probe.Surface(out var height) || position.y >= height - 0.35f)
		{
			return true;
		}
		if (probe.Pending)
		{
			return false;
		}
		if (!probe.Solid(0.3f, out var solid))
		{
			return true;
		}
		if (!solid)
		{
			return false;
		}
		if (!probe.Lift(0.3f, 0.5f, out var target) || target.y >= height - 1f)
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
