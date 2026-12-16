using HarmonyLib;
using ImmersiveTrader.Components;
using UnityEngine;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(Player), "GetComfortLevel")]
internal static class TraderComfortPatch
{
	private static void Postfix(Player __instance, ref int __result)
	{
		if ((object)__instance == Player.m_localPlayer && __instance.InShelter())
		{
			int num = TraderLocationAnchor.IndoorComfortAt(__instance.transform.position);
			if (num > 0)
			{
				__result = Mathf.Max(__result, num);
			}
		}
	}
}
