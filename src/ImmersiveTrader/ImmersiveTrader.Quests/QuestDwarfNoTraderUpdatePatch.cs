using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Trader), "Update")]
internal static class QuestDwarfNoTraderUpdatePatch
{
	private static bool Prefix(Trader __instance)
	{
		if (!QuestDwarfNoShop.Is(__instance))
		{
			return true;
		}
		QuestDwarfNoShop.Blocked(__instance, "greet the player");
		return false;
	}
}
