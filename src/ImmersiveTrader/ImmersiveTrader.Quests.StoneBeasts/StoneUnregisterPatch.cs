using HarmonyLib;

namespace ImmersiveTrader.Quests.StoneBeasts;

[HarmonyPatch(typeof(ZNetScene), "OnDestroy")]
internal static class StoneUnregisterPatch
{
	private static void Prefix()
	{
		StoneKit.Unregister();
	}
}
