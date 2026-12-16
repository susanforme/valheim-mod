using HarmonyLib;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(SEMan), "ModifyMaxCarryWeight")]
internal static class EnhancementCarryPatch
{
	private static void Postfix(SEMan __instance, float baseLimit, ref float limit)
	{
		if (Player.m_localPlayer != null && Player.m_localPlayer.GetSEMan() == __instance && EnhancementStatusRegistry.Has(Player.m_localPlayer, "burden"))
		{
			limit += baseLimit * 0.1f;
		}
	}
}
