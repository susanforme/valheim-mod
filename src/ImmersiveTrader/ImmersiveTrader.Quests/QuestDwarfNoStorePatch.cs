using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(StoreGui), "Show")]
internal static class QuestDwarfNoStorePatch
{
	private static bool Prefix(Trader trader)
	{
		if (trader == null || !QuestDwarfNoShop.Is(trader))
		{
			return true;
		}
		QuestDwarfNoShop.Blocked(trader, "show the store window");
		return false;
	}
}
