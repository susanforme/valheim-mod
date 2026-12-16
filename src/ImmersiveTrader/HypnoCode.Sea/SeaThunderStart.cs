using HarmonyLib;

namespace HypnoCode.Sea;

[HarmonyPatch(typeof(Thunder), "Start")]
internal static class SeaThunderStart
{
	private static void Postfix(Thunder __instance)
	{
		SeaStormLightning.Remember(__instance);
	}
}
