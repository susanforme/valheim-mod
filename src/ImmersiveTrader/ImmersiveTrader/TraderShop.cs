using System;
using System.Linq;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

public static class TraderShop
{
	public static TraderOfferDefinition[] GetAvailableOffers(Player player, string traderId)
	{
		return TraderShopRegistry.Offers.Where((TraderOfferDefinition x) => x.TraderId == traderId && EnhancementStock.Allows(x.ItemPrefab) && TraderReputation.GetLevel(player, traderId) >= x.RequiredReputationLevel && ProgressionGate.CanAccessOffer(player, x)).ToArray();
	}

	public static bool TryBuy(Player player, TraderOfferDefinition offer)
	{
		if (!MultiplayerAuthority.CanMutatePersistentState())
		{
			return MultiplayerNetwork.RequestOrdinaryPurchase(player, offer.TraderId, offer.ItemPrefab);
		}
		return TryBuyAuthoritative(player, offer);
	}

	internal static bool TryBuyAuthoritative(Player player, TraderOfferDefinition offer)
	{
		MultiplayerAuthority.RequireServer("ordinary trader purchase");
		if (!EnhancementStock.Allows(offer.ItemPrefab))
		{
			player.Message(MessageHud.MessageType.Center, Tr.T("I don't carry that in these parts."));
			return false;
		}
		if (offer.TraderId == "legendary_mieteg" && !LegendaryMietegSchedule.IsActiveNear(player.transform.position, 25f))
		{
			player.Message(MessageHud.MessageType.Center, Tr.T("???: Not here. Not now."));
			return false;
		}
		bool flag = offer.ItemPrefab.StartsWith("ImmersiveTrader_EnhancementScroll_", StringComparison.Ordinal);
		if (flag && !ItemPurchaseCooldown.CanBuyAuthoritative(player, offer.TraderId, "scroll", offer.ItemPrefab, TraderShopRegistry.ScrollCooldownDays, out var daysRemaining))
		{
			player.Message(MessageHud.MessageType.Center, RefusalReason.ScrollWait(offer.Label, daysRemaining));
			return true;
		}
		if (!ProgressionGate.CanAccessOffer(player, offer) || TraderReputation.GetLevel(player, offer.TraderId) < offer.RequiredReputationLevel)
		{
			player.Message(MessageHud.MessageType.Center, Tr.T("This stock is not available yet."));
			return false;
		}
		Inventory inventory = player.GetInventory();
		if (inventory.CountItems(CoinName()) < offer.Price)
		{
			player.Message(MessageHud.MessageType.Center, RefusalReason.Coins(offer.Price));
			return false;
		}
		GameObject gameObject = ObjectDB.instance?.GetItemPrefab(offer.ItemPrefab);
		if (gameObject == null)
		{
			player.Message(MessageHud.MessageType.Center, Tr.T("I've none of that right now."));
			return false;
		}
		if (!inventory.CanAddItem(gameObject, offer.Stack))
		{
			player.Message(MessageHud.MessageType.Center, "Your pack is full. Make room first.");
			return false;
		}
		inventory.RemoveItem(CoinName(), offer.Price);
		if (!inventory.AddItem(gameObject, offer.Stack))
		{
			GameObject gameObject2 = ObjectDB.instance?.GetItemPrefab("Coins");
			if (gameObject2 != null)
			{
				inventory.AddItem(gameObject2, offer.Price);
			}
			player.Message(MessageHud.MessageType.Center, "Something went wrong. Here - take back what's yours and ask me again.");
			return false;
		}
		if (flag)
		{
			ItemPurchaseCooldown.MarkBought(player, offer.TraderId, "scroll", offer.ItemPrefab);
		}
		player.Message(MessageHud.MessageType.Center, Tr.F("Bought {0}x {1}.", offer.Stack, offer.Label));
		return true;
	}

	private static string CoinName()
	{
		return ObjectDB.instance?.GetItemPrefab("Coins")?.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_name ?? "$item_coins";
	}
}
