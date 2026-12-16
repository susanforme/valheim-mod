using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(Player), "Awake")]
internal static class ItAintFunnyLaughPatch
{
	private static void Postfix(Player __instance)
	{
		if (!MultiplayerNetwork.IsDedicatedServer && __instance.GetComponent<ItAintFunnyAudio>() == null)
		{
			__instance.gameObject.AddComponent<ItAintFunnyAudio>();
		}
	}
}
