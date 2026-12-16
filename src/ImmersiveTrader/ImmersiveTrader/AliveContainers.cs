using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(Container), "Awake")]
internal static class AliveContainers
{
	private static void Postfix(Container __instance)
	{
		Alive<Container>.Add(__instance);
	}
}
