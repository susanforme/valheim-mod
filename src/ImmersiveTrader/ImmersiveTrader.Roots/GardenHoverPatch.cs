using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Beehive), "GetHoverText")]
internal static class GardenHoverPatch
{
	private static bool Prefix(Beehive __instance, ref string __result)
	{
		if (!__instance.GetComponent<RnrInsectProducer>())
		{
			return true;
		}
		if (!PrivateArea.CheckAccess(__instance.transform.position, 0f, flash: false))
		{
			__result = __instance.m_name;
			return false;
		}
		ZNetView component = __instance.GetComponent<ZNetView>();
		int num = (((bool)component && component.IsValid()) ? component.GetZDO().GetInt(ZDOVars.s_level) : 0);
		__result = Localization.instance.Localize(__instance.m_name + ((num > 0) ? ("\n[<color=yellow><b>$KEY_Use</b></color>] " + Tr.T("Collect")) : ""));
		return false;
	}
}
