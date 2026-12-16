using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Player), "StartEmote")]
internal static class QuestRiteNoOther
{
	private static bool Prefix(Player __instance, ref bool __result)
	{
		if (!QuestRite.Held(__instance) || QuestRite.OwnCall)
		{
			return true;
		}
		__result = false;
		return false;
	}
}
