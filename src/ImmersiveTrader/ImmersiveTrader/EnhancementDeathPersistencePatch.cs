using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(Character), "OnDeath")]
internal static class EnhancementDeathPersistencePatch
{
	[HarmonyPrefix]
	private static void Prefix(Character __instance)
	{
		if (__instance is Player player && (object)player == Player.m_localPlayer)
		{
			EnhancementStatusSession.Snapshot(player);
		}
	}
}
