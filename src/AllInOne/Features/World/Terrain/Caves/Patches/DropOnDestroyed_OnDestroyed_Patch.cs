using System.Collections.Generic;
using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(DropOnDestroyed), "OnDestroyed")]
internal static class DropOnDestroyed_OnDestroyed_Patch
{
	private static bool Prefix(DropOnDestroyed __instance)
	{
		Vector3 position = __instance.transform.position;
		if (!VoxelWorld.SuppressTerrainCheck(position))
		{
			return true;
		}
		ZNetView component = __instance.GetComponent<ZNetView>();
		bool cheated = component != null && component.IsValid() && component.GetZDO().IsCheated() && !PlayerProfile.s_bypassCheatChecks;
		List<GameObject> dropList = __instance.m_dropWhenDestroyed.GetDropList();
		for (int i = 0; i < dropList.Count; i++)
		{
			Vector2 vector = Random.insideUnitCircle * 0.5f;
			Vector3 position2 = position + Vector3.up * __instance.m_spawnYOffset + new Vector3(vector.x, __instance.m_spawnYStep * (float)i, vector.y);
			Quaternion rotation = Quaternion.Euler(0f, Random.Range(0, 360), 0f);
			ItemDrop.OnCreateNew(Object.Instantiate(dropList[i], position2, rotation), cheated);
		}
		return false;
	}
}
