using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImmersiveTrader.Components;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

public static class NativeContractBridge
{
	private sealed record ContractSale(TraderDefinition Source, TraderActivityDefinition Contract);

	private static readonly Dictionary<Trader.TradeItem, ContractSale> Sales = new Dictionary<Trader.TradeItem, ContractSale>();

	public static void Clear()
	{
		Sales.Clear();
	}

	public static bool IsContract(Trader.TradeItem item)
	{
		return Sales.ContainsKey(item);
	}

	public static void Register(Trader.TradeItem item, TraderDefinition source, TraderActivityDefinition contract)
	{
		Sales[item] = new ContractSale(source, contract);
	}

	public static bool TryHandle(Player player, Trader.TradeItem item)
	{
		if (Sales.TryGetValue(item, out ContractSale value))
		{
			return TryIssue(player, value.Source, value.Contract);
		}
		return false;
	}

	public static bool TryIssue(Player player, TraderDefinition source, TraderActivityDefinition contract)
	{
		ContractSale contractSale = new ContractSale(source, contract);
		if (!MultiplayerAuthority.CanMutatePersistentState())
		{
			GameObject gameObject = ObjectDB.instance?.GetItemPrefab(ContractRegistry.GetPrefabName(contractSale.Contract.Id));
			if (gameObject == null || !player.GetInventory().CanAddItem(gameObject, 1))
			{
				player.Message(MessageHud.MessageType.Center, contractSale.Source.Name + ": Your pack is full. Make room first.");
				return true;
			}
			return MultiplayerNetwork.RequestContractIssue(player, contractSale.Source.Id, contractSale.Contract.Id);
		}
		return TryIssueAuthoritative(player, contractSale.Source.Id, contractSale.Contract.Id);
	}

	internal static bool TryIssueAuthoritative(Player player, string sourceTraderId, string contractId)
	{
		MultiplayerAuthority.RequireServer("contract issuance");
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == sourceTraderId);
		TraderActivityDefinition traderActivityDefinition = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == contractId && x.TraderId == sourceTraderId);
		if (traderDefinition == null || traderActivityDefinition == null)
		{
			return false;
		}
		ContractSale sale = new ContractSale(traderDefinition, traderActivityDefinition);
		if (sale.Contract.TraderId != sale.Source.Id)
		{
			Plugin.Log.LogWarning("Rejected contract sale with mismatched issuer: " + sale.Contract.Id + ", contract=" + sale.Contract.TraderId + ", shop=" + sale.Source.Id);
			player.Message(MessageHud.MessageType.Center, sale.Source.Name + ": That's not a job I hand out.");
			return true;
		}
		if (!HildirBossLedger.Available(sale.Contract.TargetPrefab))
		{
			player.Message(MessageHud.MessageType.Center, sale.Source.Name + ": That one's already dead - every last one in these lands. No bounty left to pay.");
			return true;
		}
		try
		{
			if (!ItemPurchaseCooldown.CanBuy(player, sale.Source.Id, "contract", sale.Contract.Id, out var daysRemaining))
			{
				player.Message(MessageHud.MessageType.Center, sale.Source.Name + ": " + RefusalReason.ContractWait(daysRemaining));
				return true;
			}
		}
		catch (Exception arg)
		{
			Plugin.Log.LogError($"Contract cooldown check failed: {arg}");
			player.Message(MessageHud.MessageType.Center, Tr.T("Contract unavailable: cooldown data could not be read."));
			return true;
		}
		if (TraderActivityService.CountPhysicalContracts(player, sale.Source.Id) + MultiplayerIssuedLedger.CountActive(player, "contract", sale.Source.Id) >= ActivitySettings.HuntingTaskMaxCarried.Value)
		{
			player.Message(MessageHud.MessageType.Center, sale.Source.Name + ": " + RefusalReason.ContractLimit(ActivitySettings.HuntingTaskMaxCarried.Value));
			return true;
		}
		if (MultiplayerIssuedLedger.HasActive(player, "contract", sale.Source.Id, sale.Contract.Id))
		{
			player.Message(MessageHud.MessageType.Center, sale.Source.Name + ": You're already on that job. Finish it first.");
			return true;
		}
		if (player.GetInventory().GetAllItems().Any((ItemDrop.ItemData x) => ItemOwnership.IsContractOwner(x, player) && string.IsNullOrEmpty(ContractMetadata.GetAuthorityToken(x)) && ContractMetadata.TryRead(x, out string contractId2, out string _, out int _) && contractId2 == sale.Contract.Id))
		{
			player.Message(MessageHud.MessageType.Center, sale.Source.Name + ": You're already on that job. Finish it first.");
			return true;
		}
		GameObject prefab = ObjectDB.instance?.GetItemPrefab(ContractRegistry.GetPrefabName(sale.Contract.Id));
		if (prefab == null || !player.GetInventory().CanAddItem(prefab, 1))
		{
			player.Message(MessageHud.MessageType.Center, sale.Source.Name + ": Your pack is full. Make room first.");
			return true;
		}
		ItemDrop.ItemData[] before = player.GetInventory().GetAllItems().ToArray();
		if (!player.GetInventory().AddItem(prefab, 1))
		{
			player.Message(MessageHud.MessageType.Center, sale.Source.Name + ": Something went wrong. Here - take back what's yours and ask me again.");
			return true;
		}
		ItemDrop.ItemData itemData = player.GetInventory().GetAllItems().FirstOrDefault((ItemDrop.ItemData x) => x.m_dropPrefab != null && x.m_dropPrefab.name.StartsWith(prefab.name) && !Enumerable.Contains(before, x));
		if (itemData == null)
		{
			ItemDrop.ItemData itemData2 = player.GetInventory().GetAllItems().FirstOrDefault((ItemDrop.ItemData x) => x.m_dropPrefab != null && x.m_dropPrefab.name.StartsWith(prefab.name) && !ContractMetadata.TryRead(x, out string _, out string _, out int _));
			if (itemData2 != null)
			{
				player.GetInventory().RemoveItem(itemData2);
			}
			player.Message(MessageHud.MessageType.Center, sale.Source.Name + ": Something went wrong. Here - take back what's yours and ask me again.");
			return true;
		}
		if (TraderActivityService.CountPhysicalContracts(player, sale.Source.Id) >= ActivitySettings.HuntingTaskMaxCarried.Value)
		{
			player.GetInventory().RemoveItem(itemData);
			player.Message(MessageHud.MessageType.Center, sale.Source.Name + ": Things changed while we talked. Ask me again.");
			return true;
		}
		bool rare = false;
		int level = TraderReputation.GetLevel(player, sale.Source.Id);
		int num = ContractTargets.Required(sale.Contract, level);
		ContractMetadata.Stamp(itemData, sale.Contract.Id, sale.Source.Id, TraderActivityService.GetWorldDayPublic(), num, rare, sale.Contract.RewardSkill);
		string token = MultiplayerIssuedLedger.Issue(player, "contract", sale.Source.Id, sale.Contract.Id, num.ToString(CultureInfo.InvariantCulture) + "|" + sale.Contract.RewardSkill);
		ContractMetadata.SetAuthorityToken(itemData, token);
		ItemOwnership.Stamp(itemData, player);
		try
		{
			ItemPurchaseCooldown.MarkBought(player, sale.Source.Id, "contract", sale.Contract.Id);
		}
		catch (Exception arg2)
		{
			Plugin.Log.LogError($"Contract cooldown save failed: {arg2}");
			player.GetInventory().RemoveItem(itemData);
			MultiplayerIssuedLedger.Consume(player, token, "contract", sale.Source.Id, sale.Contract.Id);
			player.Message(MessageHud.MessageType.Center, Tr.T("Contract issuance cancelled: cooldown data could not be saved."));
			return true;
		}
		MultiplayerIssuedLedger.Confirm(player, token, "contract", sale.Source.Id, sale.Contract.Id);
		itemData.m_crafterName = sale.Contract.Title;
		Plugin.Log.LogInfo("Contract scroll issued: " + sale.Contract.Id + ", issuer=" + sale.Source.Id + ", " + $"inventoryItems={player.GetInventory().GetAllItems().Count}, " + string.Format("activeOrders={0}", MultiplayerIssuedLedger.CountActive(player, "contract", sale.Source.Id)));
		player.Message(MessageHud.MessageType.Center, PovXp.Active ? Tr.F("Contract added to your inventory: {0}. Target: {1} x {2}. Reward: {3}.", sale.Contract.Title, num, sale.Contract.TargetPrefab, PovXp.RewardText(sale.Source.Id)) : Tr.F("Contract added to your inventory: {0}. Target: {1} x {2}. Reward: +{3:0} levels ({4}).", sale.Contract.Title, num, sale.Contract.TargetPrefab, sale.Contract.RewardSkillLevels, sale.Contract.RewardSkill));
		TraderBanter.PurchaseAtShop();
		return true;
	}
}
