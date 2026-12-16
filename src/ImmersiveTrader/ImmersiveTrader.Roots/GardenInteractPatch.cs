using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Beehive), "Interact")]
internal static class GardenInteractPatch
{
	private static bool Prefix(Beehive __instance, Humanoid character, bool repeat, ref bool __result)
	{
		if (!__instance.GetComponent<RnrInsectProducer>() | repeat)
		{
			return true;
		}
		ZNetView component = __instance.GetComponent<ZNetView>();
		if (!component || !component.IsValid() || component.GetZDO().GetInt(ZDOVars.s_level) > 0)
		{
			return true;
		}
		__result = true;
		return false;
	}
}
