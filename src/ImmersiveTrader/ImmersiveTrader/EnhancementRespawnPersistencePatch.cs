using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(Player), "OnSpawned")]
internal static class EnhancementRespawnPersistencePatch
{
	[HarmonyPostfix]
	private static void Postfix(Player __instance)
	{
		if ((object)__instance == Player.m_localPlayer)
		{
			EnhancementStatusSession.Restore(__instance);
		}
	}
}
