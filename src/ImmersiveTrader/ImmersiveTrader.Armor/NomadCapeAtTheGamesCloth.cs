using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Armor;

[HarmonyPatch(typeof(VisEquipment), "SetupCloth")]
internal static class NomadCapeAtTheGamesCloth
{
	private static void Prefix(VisEquipment __instance, GameObject item)
	{
		NomadCapeCollisionProfile.PuttingOn(__instance, item);
	}
}
