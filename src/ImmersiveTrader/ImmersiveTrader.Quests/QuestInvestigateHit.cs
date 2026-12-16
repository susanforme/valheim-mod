using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Player), "OnDamaged")]
internal static class QuestInvestigateHit
{
	private static void Postfix(Player __instance)
	{
		if (__instance == Player.m_localPlayer)
		{
			QuestInvestigate.Struck();
		}
	}
}
