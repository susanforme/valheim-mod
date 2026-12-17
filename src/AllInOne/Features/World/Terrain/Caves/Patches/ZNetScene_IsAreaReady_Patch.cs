using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(ZNetScene), "IsAreaReady")]
internal static class ZNetScene_IsAreaReady_Patch
{
	private const float MaxHoldSeconds = 30f;

	private static Vector3 _held;

	private static float _heldSince = -1f;

	private static bool _warned;

	private static void Postfix(Vector3 point, ref bool __result)
	{
		if (!__result || !VoxelWorld.IsGroundPendingAt(point))
		{
			_heldSince = -1f;
			_warned = false;
			return;
		}
		VoxelWorld.RushAll();
		if (_heldSince < 0f || Utils.DistanceXZ(point, _held) > 1f)
		{
			_held = point;
			_heldSince = Time.time;
			_warned = false;
		}
		else if (Time.time - _heldSince > 30f)
		{
			if (!_warned)
			{
				_warned = true;
				AllInOnePlugin.Log.LogWarning(string.Format("Voxel ground at {0} never finished meshing; letting vanilla place the player on the surface", point));
			}
			return;
		}
		__result = false;
	}

	internal static void Reset()
	{
		_heldSince = -1f; _warned = false;
	}
}
