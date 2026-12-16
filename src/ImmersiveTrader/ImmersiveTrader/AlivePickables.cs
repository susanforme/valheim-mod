using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(Pickable), "Awake")]
internal static class AlivePickables
{
	private static void Postfix(Pickable __instance)
	{
		Alive<Pickable>.Add(__instance);
	}
}
