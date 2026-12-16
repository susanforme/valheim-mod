using System.Collections.Generic;
using HarmonyLib;
using AllInOne.Terrain.Caves.Digging;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(TerrainOp), "Awake")]
internal static class TerrainOp_Awake_Patch
{
	private static readonly Dictionary<GameObject, int> StackCaps = new();

	private static void ScaleYield(TerrainOp op, DigProfile profile, float prunedVolume)
	{
		if (op.m_spawnOnPlaced == null)
		{
			return;
		}
		float num = DigSettings.YieldMultiplier(profile, prunedVolume);
		if (!Mathf.Approximately(num, 1f))
		{
			int num2 = Mathf.Max(1, op.m_maxSpawned);
			float num3 = op.m_chanceToSpawn * num;
			if (num3 <= 1f)
			{
				op.m_chanceToSpawn = num3;
				op.m_maxSpawned = num2;
			}
			else
			{
				op.m_chanceToSpawn = 1f;
				op.m_maxSpawned = Mathf.Clamp(Mathf.RoundToInt(num3 * (float)(1 + num2) - 1f), 1, MaxStack(op.m_spawnOnPlaced));
			}
		}
	}

	private static int MaxStack(GameObject prefab)
	{
		if (StackCaps.TryGetValue(prefab, out var value))
		{
			return value;
		}
		ItemDrop component = prefab.GetComponent<ItemDrop>();
		value = ((component?.m_itemData?.m_shared == null) ? 1 : Mathf.Max(1, component.m_itemData.m_shared.m_maxStackSize));
		StackCaps[prefab] = value;
		return value;
	}

	private static void Prefix(TerrainOp __instance)
	{
		if (TerrainOp.m_forceDisableTerrainOps)
		{
			return;
		}
		Vector3 position = __instance.transform.position;
		if (Attack_SpawnOnHitTerrain_Patch.InTerrainAttack)
		{
			if (CaveSettings.DiggingEnabled)
			{
				DigProfile profile = ToolLimits.Clamp(Attack_SpawnOnHitTerrain_Patch.LocalPlayerSwing ? DigSettings.Current : DigProfile.FromConfig, Attack_SpawnOnHitTerrain_Patch.ToolRadiusCap);
				bool flag = VoxelWorld.CarveAt(position, profile, Attack_SpawnOnHitTerrain_Patch.DigDirection, !Attack_SpawnOnHitTerrain_Patch.LocalPlayerSwing, Attack_SpawnOnHitTerrain_Patch.ToolDepthCap);
				if (flag)
				{
					Attack_SpawnOnHitTerrain_Patch.ChargeExtraDurability(profile);
					__instance.m_spawnAtMaxLevelDepth = true;
					ScaleYield(__instance, profile, VoxelWorld.LastSwingPrunedVolume);
				}
				TerrainOp.Settings settings = __instance.m_settings;
				settings.m_level = false;
				settings.m_raise = false;
				settings.m_smooth = false;
				if (!flag)
				{
					__instance.m_spawnOnPlaced = null;
				}
			}
		}
		else
		{
			TerrainOp.Settings settings2 = __instance.m_settings;
			if (SearicaRemoveCompat.IsRemoveRequest(settings2))
			{
				SearicaRemoveCompat.RestoreSpot(position);
			}
			else if (VoxelWorld.IsCarvedGroundAt(position))
			{
				TerrainComp_InternalDoOperation_Patch.ApplyAsVoxelOps(position, settings2);
				settings2.m_level = false;
				settings2.m_raise = false;
				settings2.m_smooth = false;
			}
		}
	}

	internal static void Reset() => StackCaps.Clear();
}
