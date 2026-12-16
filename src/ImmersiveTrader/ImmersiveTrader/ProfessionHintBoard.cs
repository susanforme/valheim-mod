using HarmonyLib;
using ImmersiveTrader.Components;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(TraderNoticeBoard), "GetHoverText")]
internal static class ProfessionHintBoard
{
	private static void Postfix(ref string __result)
	{
		ProfessionGate.Hint(ref __result, Tr.T("the board"));
	}
}
