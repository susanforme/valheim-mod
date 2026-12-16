using HarmonyLib;

namespace ImmersiveTrader.Components;

[HarmonyPatch(typeof(Heightmap), "ApplyModifiers")]
internal static class EncekGroundHeights
{
	private static void Postfix(Heightmap __instance)
	{
		EncekGround.Apply(__instance);
	}
}
