using HarmonyLib;
using ImmersiveTrader.Components;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(TraderCaravan), "Interact")]
internal static class ProfessionGateCaravan
{
	private static bool Prefix(Humanoid user, ref bool __result)
	{
		return ProfessionGate.Refuse(user, ref __result);
	}
}
