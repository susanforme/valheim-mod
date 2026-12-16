using HarmonyLib;
using ImmersiveTrader.Components;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(TraderNpc), "Interact")]
internal static class ProfessionGateNpc
{
	private static bool Prefix(TraderNpc __instance, Humanoid user, ref bool __result)
	{
		if (__instance.InTalkRange(user))
		{
			return ProfessionGate.Refuse(user, ref __result);
		}
		return true;
	}
}
