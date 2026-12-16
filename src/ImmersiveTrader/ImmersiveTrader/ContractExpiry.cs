using System;
using System.Globalization;
using System.Linq;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

internal static class ContractExpiry
{
	private const double DaySeconds = 1800.0;

	private static float nextCheck;

	private const string CargoSeenKey = "IT_cargo_seen_at";

	internal static double LifetimeDays => ActivitySettings.HuntingTaskLifetime.Value;

	internal static double LifetimeSeconds => LifetimeDays * 1800.0;

	internal static bool Limited(string traderId)
	{
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == traderId);
		if (traderDefinition != null)
		{
			return !traderDefinition.IsLegendary;
		}
		return false;
	}

	internal static string Format(double seconds)
	{
		if (seconds < 0.0)
		{
			seconds = 0.0;
		}
		double num = seconds / 1800.0;
		int num2 = (int)Math.Floor(num);
		int num3 = (int)Math.Floor((num - (double)num2) * 24.0);
		if (num2 <= 0 && num3 <= 0)
		{
			return Tr.T("less than 1 h");
		}
		string text = ((num2 == 1) ? Tr.T("1 day") : (num2 + " days"));
		if (num2 > 0)
		{
			if (num3 > 0)
			{
				return text + " " + num3 + " h";
			}
			return text;
		}
		return num3 + " h";
	}

	internal static string TooltipLine(ItemDrop.ItemData item, string issuer, bool finished)
	{
		if (!Limited(issuer))
		{
			return Tr.T("\nTime limit: <color=yellow>none</color>");
		}
		if (finished)
		{
			return Tr.T("\nTime left: <color=yellow>finished, hand it in</color>");
		}
		if (ZNet.instance == null)
		{
			return string.Empty;
		}
		double seconds;
		if (OrderBook.TryGet(ContractMetadata.GetAuthorityToken(item), out MultiplayerIssuedLedger.Order order) && order.IssuedAt > 0.0)
		{
			seconds = order.IssuedAt;
		}
		else if (!ContractMetadata.TryGetIssuedAt(item, out seconds) || !ContractMetadata.IssuedInThisWorld(item))
		{
			return string.Empty;
		}
		double num = Math.Min(LifetimeSeconds, LifetimeSeconds - (ZNet.instance.GetTimeSeconds() - seconds));
		return Tr.F("\nTime left: <color={0}>{1}</color>", (num < 3600.0) ? "red" : "yellow", Format(num));
	}

	internal static void Soon()
	{
		nextCheck = 0f;
	}

	private static void RemoveDeadCargo(Player player, double now)
	{
		if (OrderBook.ReceivedAt <= 0.0)
		{
			return;
		}
		ItemDrop.ItemData[] array = player.GetInventory().GetAllItems().ToArray();
		foreach (ItemDrop.ItemData itemData in array)
		{
			if (!ItemOwnership.IsContractOwner(itemData, player) || !InventoryTreasureService.TryGetTreasureId(itemData, out string _))
			{
				continue;
			}
			string authorityToken = TreasureMetadata.GetAuthorityToken(itemData);
			if (!string.IsNullOrEmpty(authorityToken) && !OrderBook.TryGet(authorityToken, out MultiplayerIssuedLedger.Order _) && OrderBook.Fresh && OrderStash.OldRulesApply(itemData))
			{
				if (!itemData.m_customData.TryGetValue("IT_cargo_seen_at", out var value) || !double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
				{
					itemData.m_customData["IT_cargo_seen_at"] = now.ToString("R", CultureInfo.InvariantCulture);
				}
				else if (!(OrderBook.ReceivedAt - 5.0 < result))
				{
					player.GetInventory().RemoveItem(itemData);
					player.Message(MessageHud.MessageType.Center, Tr.T("A shipment the server no longer knows (it ran out, or was cancelled or cleared) was taken back."));
					Plugin.Log.LogInfo("A shipment the server no longer has was removed from the backpack.");
				}
			}
		}
	}

	private static void RemoveExpiredCargo(Player player, double now)
	{
		ItemDrop.ItemData[] array = player.GetInventory().GetAllItems().ToArray();
		foreach (ItemDrop.ItemData item in array)
		{
			if (ItemOwnership.IsContractOwner(item, player) && InventoryTreasureService.TryGetTreasureId(item, out string _))
			{
				string authorityToken = TreasureMetadata.GetAuthorityToken(item);
				if (!string.IsNullOrEmpty(authorityToken) && OrderBook.TryGet(authorityToken, out MultiplayerIssuedLedger.Order order) && !(order.IssuedAt <= 0.0) && CargoExpiry.Limited(order.Trader) && !(now - order.IssuedAt < CargoExpiry.LifetimeSeconds))
				{
					player.GetInventory().RemoveItem(item);
					player.Message(MessageHud.MessageType.Center, Tr.T("A shipment has run out of time and was taken back."));
					Plugin.Log.LogInfo($"A shipment of {order.Trader} ran out after {ActivitySettings.CargoLifetime.Value} Valheim days and was removed from the backpack.");
				}
			}
		}
	}

	internal static void Check(Player player)
	{
		if (ZNet.instance == null || Time.unscaledTime < nextCheck)
		{
			return;
		}
		nextCheck = Time.unscaledTime + 3f;
		double timeSeconds = ZNet.instance.GetTimeSeconds();
		OrderBook.Tick(player);
		OrderStash.Tick(player);
		RemoveExpiredCargo(player, timeSeconds);
		RemoveDeadCargo(player, timeSeconds);
		ItemDrop.ItemData[] array = player.GetInventory().GetAllItems().ToArray();
		foreach (ItemDrop.ItemData item in array)
		{
			if (!ItemOwnership.IsContractOwner(item, player) || !ContractMetadata.TryRead(item, out string contractId, out string issuer, out int progress))
			{
				continue;
			}
			TraderActivityDefinition traderActivityDefinition = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == contractId && x.TraderId == issuer);
			string text = traderActivityDefinition?.Title ?? contractId;
			string authorityToken = ContractMetadata.GetAuthorityToken(item);
			bool flag = OrderBook.TryGet(authorityToken, out MultiplayerIssuedLedger.Order order);
			if (!string.IsNullOrEmpty(authorityToken) && !flag && OrderBook.Fresh && OrderStash.OldRulesApply(item) && OrderBook.ReceivedAt > 0.0 && ContractMetadata.TryGetIssuedAt(item, out var seconds) && ContractMetadata.IssuedInThisWorld(item) && OrderBook.ReceivedAt - 5.0 >= seconds)
			{
				player.GetInventory().RemoveItem(item);
				player.Message(MessageHud.MessageType.Center, Tr.F("The contract \"{0}\" is no longer valid (it ran out or was cancelled) and was taken back.", text));
				Plugin.Log.LogInfo("Contract " + contractId + " (" + issuer + "): the server no longer has it, removed from the backpack.");
			}
			else
			{
				if (!Limited(issuer) || progress >= ContractMetadata.GetRequiredAmount(item, traderActivityDefinition?.RequiredAmount ?? int.MaxValue))
				{
					continue;
				}
				double seconds2;
				if (flag && order.IssuedAt > 0.0)
				{
					seconds2 = order.IssuedAt;
				}
				else
				{
					if (!ContractMetadata.TryGetIssuedAt(item, out seconds2))
					{
						ContractMetadata.SetIssuedAt(item, timeSeconds);
						continue;
					}
					if (!ContractMetadata.IssuedInThisWorld(item) || !OrderStash.OldRulesApply(item))
					{
						continue;
					}
				}
				if (!(timeSeconds - seconds2 < LifetimeSeconds))
				{
					player.GetInventory().RemoveItem(item);
					player.Message(MessageHud.MessageType.Center, Tr.F("The contract \"{0}\" has run out of time and was taken back.", text));
					Plugin.Log.LogInfo($"Contract {contractId} ({issuer}) ran out after {LifetimeDays:0} Valheim days and was removed from the backpack.");
				}
			}
		}
	}
}
