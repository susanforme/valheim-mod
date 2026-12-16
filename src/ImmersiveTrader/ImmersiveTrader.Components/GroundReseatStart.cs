using HarmonyLib;

namespace ImmersiveTrader.Components;

[HarmonyPatch(typeof(ZNetScene), "Awake")]
internal static class GroundReseatStart
{
	private static void Postfix(ZNetScene __instance)
	{
		GroundReseat.NewWorld();
		__instance.gameObject.AddComponent<GroundReseat>();
	}
}
