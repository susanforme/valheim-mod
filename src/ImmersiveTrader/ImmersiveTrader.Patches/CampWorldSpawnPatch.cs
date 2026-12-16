using HarmonyLib;
using ImmersiveTrader.Components;
using UnityEngine;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(SpawnSystem), "IsSpawnPointGood")]
internal static class CampWorldSpawnPatch
{
	private static void Postfix(Vector3 spawnPoint, ref bool __result)
	{
		if (__result && TraderSafeZone.Contains(spawnPoint))
		{
			__result = false;
		}
	}
}
