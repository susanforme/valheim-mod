using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Character), "RPC_Damage")]
internal static class QuestRiteNoHit
{
	private static bool Prefix(Character __instance)
	{
		if (__instance is Player player)
		{
			return !QuestRite.Unseen(player);
		}
		return true;
	}
}
