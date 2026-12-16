using HarmonyLib;
using ImmersiveTrader.Components;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(TraderNpc), "GetHoverText")]
internal static class ProfessionHintNpc
{
	private static void Postfix(ref string __result)
	{
		ProfessionGate.Hint(ref __result, Tr.T("the trader"));
	}
}
