using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Character), "ApplyDamage")]
internal static class QuestRiteNoHarm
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
