using System;
using System.Linq;
using HarmonyLib;
using ImmersiveTrader.Models;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(StoreGui), "BuySelectedItem")]
internal static class ScrollPurchaseCooldownPatch
{
	private static bool Prefix(StoreGui __instance, out int __state)
	{
		__state = -1;
		Player localPlayer = Player.m_localPlayer;
		Trader.TradeItem tradeItem = AccessTools.Field(typeof(StoreGui), "m_selectedItem")?.GetValue(__instance) as Trader.TradeItem;
		if (localPlayer == null || tradeItem == null || !NativeTraderWindow.TryGetOrdinarySale(tradeItem, out TraderOfferDefinition offer))
		{
			return true;
		}
		if (!MultiplayerAuthority.CanMutatePersistentState())
		{
			MultiplayerNetwork.RequestOrdinaryPurchase(localPlayer, offer.TraderId, offer.ItemPrefab);
			return false;
		}
		if (!offer.ItemPrefab.StartsWith("ImmersiveTrader_EnhancementScroll_", StringComparison.Ordinal))
		{
			return true;
		}
		try
		{
			if (!ItemPurchaseCooldown.CanBuy(localPlayer, offer.TraderId, "scroll", offer.ItemPrefab, TraderShopRegistry.ScrollCooldownDays, out var daysRemaining))
			{
				localPlayer.Message(MessageHud.MessageType.Center, RefusalReason.Speaker(offer.TraderId) + ": " + RefusalReason.ScrollWait(offer.Label, daysRemaining));
				return false;
			}
		}
		catch (Exception arg)
		{
			Plugin.Log.LogError($"Scroll cooldown check failed: {arg}");
			localPlayer.Message(MessageHud.MessageType.Center, Tr.T("Scroll unavailable: cooldown data could not be read."));
			return false;
		}
		__state = Count(localPlayer, offer.ItemPrefab);
		return true;
	}

	private static void Postfix(StoreGui __instance, int __state)
	{
		if (__state < 0)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		Trader.TradeItem tradeItem = AccessTools.Field(typeof(StoreGui), "m_selectedItem")?.GetValue(__instance) as Trader.TradeItem;
		if (localPlayer == null || tradeItem == null || !NativeTraderWindow.TryGetOrdinarySale(tradeItem, out TraderOfferDefinition offer) || Count(localPlayer, offer.ItemPrefab) <= __state)
		{
			return;
		}
		try
		{
			ItemPurchaseCooldown.MarkBought(localPlayer, offer.TraderId, "scroll", offer.ItemPrefab);
		}
		catch (Exception arg)
		{
			Plugin.Log.LogError($"Scroll cooldown save failed: {arg}");
		}
	}

	private static int Count(Player player, string prefab)
	{
		return (from i in player.GetInventory().GetAllItems()
			where i.m_dropPrefab != null && i.m_dropPrefab.name.StartsWith(prefab, StringComparison.Ordinal)
			select i).Sum((ItemDrop.ItemData i) => i.m_stack);
	}
}
