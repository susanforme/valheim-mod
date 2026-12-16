using HarmonyLib;

namespace ImmersiveTrader.Roots;

[HarmonyPatch(typeof(Smelter), "RemoveOneOre")]
internal static class OvenHeadPatch
{
	private static void Postfix(Smelter __instance)
	{
		if ((bool)OvenMachine.Of(__instance))
		{
			ZNetView component = __instance.GetComponent<ZNetView>();
			if ((bool)component && component.IsValid() && component.IsOwner())
			{
				component.GetZDO().Set("rnr_head", (component.GetZDO().GetInt("rnr_head") + 1) % 12);
			}
		}
	}
}
