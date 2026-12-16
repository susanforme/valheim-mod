using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Player), "StopEmote")]
internal static class QuestRiteStays
{
	private static bool Prefix(Player __instance)
	{
		if (QuestRite.Held(__instance))
		{
			return QuestRite.OwnCall;
		}
		return true;
	}
}
