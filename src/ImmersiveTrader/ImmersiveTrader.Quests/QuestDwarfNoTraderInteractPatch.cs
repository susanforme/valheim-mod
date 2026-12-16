using HarmonyLib;

namespace ImmersiveTrader.Quests;

[HarmonyPatch(typeof(Trader), "Interact")]
internal static class QuestDwarfNoTraderInteractPatch
{
	private static bool Prefix(Trader __instance, ref bool __result)
	{
		if (!QuestDwarfNoShop.Is(__instance))
		{
			return true;
		}
		QuestDwarfNoShop.Blocked(__instance, "open its shop");
		__result = false;
		return false;
	}
}
