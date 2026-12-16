using HarmonyLib;

namespace ImmersiveTrader.Components;

[HarmonyPatch(typeof(Heightmap), "ApplyModifiers")]
internal static class MokraGroundHeights
{
	private static void Postfix(Heightmap __instance)
	{
		MokraGround.Apply(__instance);
	}
}
