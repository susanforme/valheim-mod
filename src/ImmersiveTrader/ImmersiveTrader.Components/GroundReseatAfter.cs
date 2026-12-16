using HarmonyLib;

namespace ImmersiveTrader.Components;

[HarmonyPatch(typeof(Heightmap), "ApplyModifiers")]
internal static class GroundReseatAfter
{
	[HarmonyPriority(0)]
	private static void Postfix(Heightmap __instance)
	{
		GroundReseat.After(__instance);
	}
}
