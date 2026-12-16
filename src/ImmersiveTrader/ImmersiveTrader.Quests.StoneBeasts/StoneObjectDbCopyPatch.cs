using HarmonyLib;

namespace ImmersiveTrader.Quests.StoneBeasts;

[HarmonyPatch(typeof(ObjectDB), "CopyOtherDB")]
internal static class StoneObjectDbCopyPatch
{
	private static void Postfix(ObjectDB __instance)
	{
		StoneKit.RegisterItems(__instance);
	}
}
