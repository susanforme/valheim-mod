using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(LiquidVolume), "Awake")]
internal static class AliveLiquids
{
	private static void Postfix(LiquidVolume __instance)
	{
		Alive<LiquidVolume>.Add(__instance);
	}
}
