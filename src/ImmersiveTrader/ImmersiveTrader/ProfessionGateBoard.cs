using HarmonyLib;
using ImmersiveTrader.Components;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(TraderNoticeBoard), "Interact")]
internal static class ProfessionGateBoard
{
	private static bool Prefix(Humanoid user, ref bool __result)
	{
		return ProfessionGate.Refuse(user, ref __result);
	}
}
