using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(ZoneSystem), "SpawnZone")]
internal static class ExistingWorldCampSpawnPatch
{
	private static void Postfix(ZoneSystem __instance, Vector2s zoneID, GameObject root, bool __result)
	{
		if (__result && root != null)
		{
			ExistingWorldCampGeneration.Materialize(__instance, zoneID, root);
		}
	}
}
