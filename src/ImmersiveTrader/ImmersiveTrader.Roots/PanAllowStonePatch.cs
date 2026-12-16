using System;
using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Smelter), "IsItemAllowed", new Type[] { typeof(string) })]
internal static class PanAllowStonePatch
{
	private static void Postfix(Smelter __instance, string __0, ref bool __result)
	{
		if (__0 == "Stone" && PanMachine.Is(__instance))
		{
			__result = true;
		}
	}
}
