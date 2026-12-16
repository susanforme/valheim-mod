using HarmonyLib;

namespace ImmersiveTrader.Components;

[HarmonyPatch(typeof(Heightmap), "ApplyModifiers")]
internal static class GroundReseatBefore
{
	[HarmonyPriority(800)]
	private static void Postfix(Heightmap __instance)
	{
		GroundReseat.Before(__instance);
	}
}
