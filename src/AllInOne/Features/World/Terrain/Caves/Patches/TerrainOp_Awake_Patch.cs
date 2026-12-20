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

	[HarmonyPrefix]
	private static void AllInOne_ApplyTerrainHit(TerrainOp __instance)
	{
		if (TerrainOp.m_forceDisableTerrainOps)
		{
			return;
		}
		Vector3 position = __instance.transform.position;
		if (Attack_SpawnOnHitTerrain_Patch.Current is { } hit)
		{
			// A creature or combat effect must never borrow the local player's
			// connection for a cave edit. Leave the original hit to the game.
			if (hit.Weapon == null) return;
			var profile = ToolLimits.Swing(hit.Weapon);
			bool carved = VoxelWorld.CarveAt(position, profile, hit.Direction, toolDepthCap: ToolLimits.Depth(hit.Weapon));
			if (carved)
			{
				Attack_SpawnOnHitTerrain_Patch.ChargeExtraDurability(hit.Weapon, profile);
				__instance.m_spawnAtMaxLevelDepth = true;
				ScaleYield(__instance, profile, VoxelWorld.LastSwingPrunedVolume);
			}
			else __instance.m_spawnOnPlaced = null;
			var settings = __instance.m_settings;
			settings.m_level = settings.m_raise = settings.m_smooth = false;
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
