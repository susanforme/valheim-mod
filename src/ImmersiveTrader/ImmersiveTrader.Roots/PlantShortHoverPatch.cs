using System;
using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Pickable), "GetHoverText")]
internal static class PlantShortHoverPatch
{
	private static void Postfix(Pickable __instance, ref string __result)
	{
		try
		{
			string overrideName = __instance.m_overrideName;
			string text = PlantShortNames.Of(overrideName);
			if (text != null && !string.IsNullOrEmpty(__result) && __result.StartsWith(overrideName, StringComparison.Ordinal))
			{
				__result = text + __result.Substring(overrideName.Length);
			}
		}
		catch (Exception)
		{
		}
	}
}
