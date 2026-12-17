using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Character), "UpdateLava")]
internal static class Character_UpdateLava_Patch
{
	[HarmonyPrefix]
	private static bool AllInOne_CheckTerrain(Character __instance, float dt)
	{
		if (VoxelWorld.Zones.Count == 0) return true;
		Vector3 position = __instance.transform.position;
		if (!WorldGenerator.IsDeepnorth(position.x, position.z) && !WorldGenerator.IsAshlands(position.x, position.z))
		{
			return true;
		}
		if (!VoxelWorld.IsUndergroundAt(position))
		{
			return true;
		}
		__instance.m_lavaTimer += dt;
		__instance.m_aboveOrInLavaTimer += dt;
		__instance.m_lastGroundHeight = position;
		__instance.m_lastBiome = Heightmap.Biome.None;
		__instance.m_lastHeightmap = null;
		if (!WorldGenerator.IsAshlands(position.x, position.z))
		{
			return false;
		}
		__instance.m_lavaProximity = 0f;
		__instance.m_lavaHeightFactor = 0f;
		Heightmap heightmap = Heightmap.FindHeightmap(position);
		if (heightmap != null)
		{
			__instance.m_lavaProximity = Mathf.Min(1f, Utils.SmoothStep(0.1f, 1f, heightmap.GetLava(position)));
		}
		bool flag = __instance.m_lavaProximity > __instance.m_minLavaMaskThreshold;
		if (flag && Physics.Raycast(position + Vector3.up, Vector3.down, out var hitInfo, __instance.m_lavaAirDamageHeight + 1f, Character.s_blockedRayMask) && hitInfo.collider.GetComponent<Heightmap>() != null)
		{
			__instance.m_lavaHeightFactor = Mathf.Max(0f, (__instance.m_lavaAirDamageHeight - (position.y - hitInfo.point.y)) / __instance.m_lavaAirDamageHeight);
		}
		if (__instance.m_tolerateFire)
		{
			__instance.m_lavaHeatLevel = 0f;
		}
		else if (flag && __instance.m_lavaHeightFactor > 0f && !__instance.IsRiding())
		{
			__instance.m_aboveOrInLavaTimer = 0f;
			__instance.m_lavaTimer = 0f;
			float num = 1f - __instance.GetEquipmentHeatResistanceModifier();
			__instance.m_lavaHeatLevel = Mathf.Clamp01(__instance.m_lavaHeatLevel + __instance.m_lavaProximity * dt * __instance.m_heatBuildupBase * __instance.m_lavaHeightFactor * num);
		}
		else if (!__instance.InWater())
		{
			__instance.m_lavaHeatLevel = Mathf.Clamp01(__instance.m_lavaHeatLevel - dt * __instance.m_heatCooldownBase);
		}
		return false;
	}
}
