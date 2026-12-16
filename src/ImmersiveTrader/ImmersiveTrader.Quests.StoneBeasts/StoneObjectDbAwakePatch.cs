using HarmonyLib;

namespace ImmersiveTrader.Quests.StoneBeasts;

[HarmonyPatch(typeof(ObjectDB), "Awake")]
internal static class StoneObjectDbAwakePatch
{
	private static void Postfix(ObjectDB __instance)
	{
		StoneKit.RegisterItems(__instance);
	}
}
