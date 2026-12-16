using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(ResourceRoot), "Awake")]
internal static class AliveRoots
{
	private static void Postfix(ResourceRoot __instance)
	{
		Alive<ResourceRoot>.Add(__instance);
	}
}
