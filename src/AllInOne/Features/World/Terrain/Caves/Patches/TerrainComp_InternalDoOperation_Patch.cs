using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(TerrainComp), "InternalDoOperation")]
internal static class TerrainComp_InternalDoOperation_Patch
{
	[HarmonyPrefix]
	private static void AllInOne_ApplyCaveTerrain(Vector3 pos, ref TerrainOp.Settings modifier)
	{
		bool flag = VoxelWorld.IsCarvedGroundAt(pos);
		if (!flag && !VoxelWorld.IsCarvedZoneAt(pos) && !VoxelWorld.HasSavedOpsAt(pos))
		{
			return;
		}
		modifier = TerrainSettingsWire.Copy(modifier);
		modifier.m_paintHeightCheck = false;
		if (flag)
		{
			// The tile owner may be a bystander. Replaying the prefab must
			// never create another edit under that player's identity.
			if (!TerrainTools.TerrainOperationRpc.Sender.HasValue) ApplyAsVoxelOps(pos, modifier);
			modifier.m_level = false;
			modifier.m_raise = false;
			modifier.m_smooth = false;
			if (!CaveSettings.UndergroundPainting.IsOn())
			{
				modifier.m_paintCleared = false;
			}
		}
	}

	internal static void ApplyAsVoxelOps(Vector3 pos, TerrainOp.Settings modifier)
	{
		if (modifier.m_level)
		{
			VoxelWorld.FlattenAt(pos + Vector3.up * modifier.m_levelOffset, modifier.m_levelRadius, modifier.m_square);
		}
		if (modifier.m_raise)
		{
			VoxelWorld.RaiseAt(pos, modifier.m_raiseRadius, modifier.m_raiseDelta, modifier.m_raisePower, modifier.m_square);
		}
		if (modifier.m_smooth)
		{
			VoxelWorld.SmoothAt(pos + Vector3.up * modifier.m_levelOffset, modifier.m_smoothRadius, modifier.m_smoothPower);
		}
	}
}
