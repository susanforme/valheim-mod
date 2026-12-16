using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(SE_Stats), "GetTooltipString")]
internal static class PotionTooltipPatch
{
	private static void Postfix(SE_Stats __instance, ref string __result)
	{
		if ((bool)__instance && __result != null && Potions.BaseTime.TryGetValue(__instance.name, out var value) && !Mathf.Approximately(value, __instance.m_ttl))
		{
			string text = "$se_ttl: <color=orange>" + __instance.m_ttl + "</color>";
			if (__result.Contains(text))
			{
				__result = __result.Replace(text, "$se_ttl: <color=yellow><s>" + value + "</s></color> <color=red>" + __instance.m_ttl + "</color>");
			}
		}
	}
}
