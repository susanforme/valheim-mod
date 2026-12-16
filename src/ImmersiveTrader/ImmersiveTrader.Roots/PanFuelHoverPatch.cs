using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Smelter), "OnHoverAddFuel")]
internal static class PanFuelHoverPatch
{
	private static bool Prefix(Smelter __instance, ref string __result)
	{
		if (!PanMachine.Is(__instance))
		{
			return true;
		}
		ZNetView component = __instance.GetComponent<ZNetView>();
		float f = (((bool)component && component.IsValid()) ? component.GetZDO().GetFloat(ZDOVars.s_fuel) : 0f);
		__result = Localization.instance.Localize(RootsNames.Translate(__instance.m_name) + " ($item_wood " + Mathf.Ceil(f) + "/" + __instance.m_maxFuel + ")\n[<color=yellow><b>$KEY_Use</b></color>] $piece_smelter_add $item_wood");
		return false;
	}
}
