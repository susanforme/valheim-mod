using System.Collections.Generic;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(Trader), "GetAvailableItems")]
public static class Trader_GetAvailableItems_NormalizeStock
{
	[HarmonyPostfix]
	public static void Postfix(Trader __instance, List<Trader.TradeItem> __result)
	{
		if (__result == null)
		{
			return;
		}
		for (int i = 0; i < __result.Count; i++)
		{
			Trader.TradeItem tradeItem = __result[i];
			if (tradeItem != null && (tradeItem.m_tooltip == null || tradeItem.m_name == null || tradeItem.m_buyPlayerEffects == null))
			{
				string text = ((tradeItem.m_prefab != null) ? tradeItem.m_prefab.name : (tradeItem.m_name ?? "(unnamed)"));
				EpicLoot.LogWarningForce("[Trader] '" + ((__instance != null) ? __instance.m_name : "?") + "' is stocking '" + text + "' with null fields (m_tooltip/m_name/m_buyPlayerEffects). Whichever mod added it built the TradeItem in code without the values Unity's serializer would have given it, which crashes vanilla StoreGui.FillList. Filling them in so the store still opens.");
				tradeItem.m_tooltip = tradeItem.m_tooltip ?? "";
				tradeItem.m_name = tradeItem.m_name ?? "";
				tradeItem.m_buyPlayerEffects = tradeItem.m_buyPlayerEffects ?? new EffectList();
			}
		}
	}
}
