using HarmonyLib;

namespace ImmersiveTrader.Components;

[HarmonyPatch(typeof(Heightmap), "ApplyModifiers")]
internal static class CampSlopesHeights
{
	private static void Postfix(Heightmap __instance)
	{
		CampSlopes.Apply(__instance);
	}
}
