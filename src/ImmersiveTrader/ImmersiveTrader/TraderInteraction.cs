using System;
using ImmersiveTrader.Models;
using ImmersiveTrader.Quests;
using UnityEngine;

namespace ImmersiveTrader;

public static class TraderInteraction
{
	public static void Handle(Player player, TraderDefinition trader, Vector3 traderPosition)
	{
		try
		{
			QuestProgress.PayOwed(trader.Id);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Owed quest rewards: " + ex.Message);
		}
		if (!QuestDelivery.TryDeliverAny(player, trader, traderPosition) && !TraderActivityService.TryTurnInPhysical(player, trader.Id))
		{
			ShowStock(player, trader);
		}
	}

	private static void ShowStock(Player player, TraderDefinition trader)
	{
		TraderOfferDefinition[] availableOffers = TraderShop.GetAvailableOffers(player, trader.Id);
		if (availableOffers.Length != 0)
		{
			TraderOfferDefinition traderOfferDefinition = availableOffers[0];
			player.Message(MessageHud.MessageType.Center, Tr.F("{0}: {1} - {2} coins.", trader.Name, traderOfferDefinition.Label, traderOfferDefinition.Price));
		}
		else
		{
			player.Message(MessageHud.MessageType.Center, Tr.F("{0}: I've nothing for you today.", trader.Name));
		}
	}
}
