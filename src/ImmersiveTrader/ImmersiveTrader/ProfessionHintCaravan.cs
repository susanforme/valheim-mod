using HarmonyLib;
using ImmersiveTrader.Components;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(TraderCaravan), "GetHoverText")]
internal static class ProfessionHintCaravan
{
	private static void Postfix(ref string __result)
	{
		ProfessionGate.Hint(ref __result, Tr.T("the caravan"));
	}
}
