using HarmonyLib;
using HypnoCode.Sea;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(WreckBob), "Start")]
internal static class AliveWrecks
{
	private static void Postfix(WreckBob __instance)
	{
		Alive<WreckBob>.Add(__instance);
	}
}
