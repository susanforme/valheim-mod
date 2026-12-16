using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Player), "InGhostMode")]
internal static class QuestRiteUnseen
{
	private static void Postfix(Player __instance, ref bool __result)
	{
		if (!__result && QuestRite.Unseen(__instance))
		{
			__result = true;
		}
	}
}
