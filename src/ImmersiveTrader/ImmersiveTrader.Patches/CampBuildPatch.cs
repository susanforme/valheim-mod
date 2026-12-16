using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(Location), "IsInsideNoBuildLocation")]
internal static class CampBuildPatch
{
	private static void Postfix(Vector3 point, ref bool __result)
	{
		if (__result && (CampBuilding.Allowed || CampEditor.CanEditAt(point) || CampBuilding.OnlyFarCamps(point)) && !CampBuilding.OtherNoBuildZone(point))
		{
			__result = false;
		}
	}
}
