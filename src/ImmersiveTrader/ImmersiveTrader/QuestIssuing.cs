using System;
using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Components;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

public static class QuestIssuing
{
	public static bool TryBuyTreasure(Player player, TraderDefinition source, Vector3 sourcePosition, string treasureId, int price)
	{
		if (!MultiplayerAuthority.CanMutatePersistentState())
		{
			TreasureDefinition treasureDefinition = TreasureRegistry.Treasures.FirstOrDefault((TreasureDefinition x) => x.Id == treasureId);
			if (treasureDefinition == null || TreasureRegistry.GetOwnerTraderId(treasureId) != source.Id)
			{
				return false;
			}
			string name = "ImmersiveTrader_" + treasureDefinition.Id;
			GameObject gameObject = ObjectDB.instance?.GetItemPrefab(name);
			GameObject gameObject2 = ObjectDB.instance?.GetItemPrefab("Coins");
			if (gameObject == null || gameObject2 == null)
			{
				return false;
			}
			string name2 = gameObject2.GetComponent<ItemDrop>().m_itemData.m_shared.m_name;
			if (player.GetInventory().CountItems(name2) < price || !player.GetInventory().CanAddItem(gameObject, 1))
			{
				player.Message(MessageHud.MessageType.Center, source.Name + ": " + RefusalReason.CoinsAndSlot(price));
				return true;
			}
			return MultiplayerNetwork.RequestCargoPurchase(player, source.Id, treasureId, price);
		}
		return TryBuyTreasureAuthoritative(player, source, sourcePosition, treasureId, price);
	}

	internal static bool TryBuyTreasureAuthoritative(Player player, TraderDefinition source, Vector3 sourcePosition, string treasureId, int price)
	{
		MultiplayerAuthority.RequireServer("cargo purchase");
		if (source.IsLegendary)
		{
			return false;
		}
		TreasureDefinition treasureDefinition = TreasureRegistry.Treasures.FirstOrDefault((TreasureDefinition x) => x.Id == treasureId);
		if (treasureDefinition == null)
		{
			return false;
		}
		if (TreasureRegistry.GetOwnerTraderId(treasureId) != source.Id)
		{
			Plugin.Log.LogWarning("Rejected cargo sale with mismatched owner: " + treasureId + " from " + source.Id);
			player.Message(MessageHud.MessageType.Center, source.Name + ": That's not mine to sell.");
			return true;
		}
		try
		{
			if (!ItemPurchaseCooldown.CanBuy(player, source.Id, "cargo", treasureId, out var daysRemaining))
			{
				player.Message(MessageHud.MessageType.Center, source.Name + ": " + RefusalReason.ShipmentWait(daysRemaining));
				return true;
			}
		}
		catch (Exception arg)
		{
			Plugin.Log.LogError($"Cargo cooldown check failed: {arg}");
			player.Message(MessageHud.MessageType.Center, Tr.T("Purchase unavailable: cooldown data could not be read."));
			return true;
		}
		int num = Enumerable.Count(InventoryTreasureService.GetCarried(player), (InventoryTreasureService.CarriedTreasure x) => x.SourceTraderId == source.Id && ItemOwnership.IsContractOwner(x.Item, player) && string.IsNullOrEmpty(TreasureMetadata.GetAuthorityToken(x.Item))) + MultiplayerIssuedLedger.CountActive(player, "cargo", source.Id);
		if (num >= ActivitySettings.CargoMaxCarried.Value)
		{
			player.Message(MessageHud.MessageType.Center, source.Name + ": " + RefusalReason.ShipmentLimit(num));
			return true;
		}
		string prefabName = "ImmersiveTrader_" + treasureDefinition.Id;
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(prefabName);
		GameObject itemPrefab2 = ObjectDB.instance.GetItemPrefab("Coins");
		if (itemPrefab == null || itemPrefab2 == null)
		{
			return false;
		}
		Inventory inventory = player.GetInventory();
		if (inventory.CountItems(itemPrefab2.GetComponent<ItemDrop>().m_itemData.m_shared.m_name) < price)
		{
			player.Message(MessageHud.MessageType.Center, source.Name + ": " + RefusalReason.Coins(price));
			return true;
		}
		if (!inventory.CanAddItem(itemPrefab, 1))
		{
			player.Message(MessageHud.MessageType.Center, source.Name + ": Your pack is full. Make room first.");
			return true;
		}
		string name = itemPrefab2.GetComponent<ItemDrop>().m_itemData.m_shared.m_name;
		List<ItemDrop.ItemData> before = inventory.GetAllItems().ToList();
		if (!inventory.AddItem(itemPrefab, 1))
		{
			return true;
		}
		ItemDrop.ItemData itemData = inventory.GetAllItems().LastOrDefault((ItemDrop.ItemData x) => x.m_dropPrefab != null && x.m_dropPrefab.name.StartsWith(prefabName) && !before.Contains(x));
		if (itemData == null)
		{
			ItemDrop.ItemData itemData2 = inventory.GetAllItems().LastOrDefault((ItemDrop.ItemData x) => x.m_dropPrefab != null && x.m_dropPrefab.name.StartsWith(prefabName) && !TreasureMetadata.TryRead(x, out string _, out int _));
			if (itemData2 != null)
			{
				inventory.RemoveItem(itemData2);
			}
			player.Message(MessageHud.MessageType.Center, source.Name + ": Something went wrong. Here - take back what's yours and ask me again.");
			return true;
		}
		TreasureMetadata.Stamp(itemData, source.Id, source.BiomeTier, sourcePosition.x, sourcePosition.z);
		string token = MultiplayerIssuedLedger.Issue(player, "cargo", source.Id, treasureId, FormattableString.Invariant($"{sourcePosition.x:R},{sourcePosition.z:R}"));
		TreasureMetadata.SetAuthorityToken(itemData, token);
		ItemOwnership.Stamp(itemData, player);
		if (inventory.CountItems(name) < price)
		{
			inventory.RemoveItem(itemData);
			MultiplayerIssuedLedger.Consume(player, token, "cargo", source.Id, treasureId);
			player.Message(MessageHud.MessageType.Center, source.Name + ": Things changed while we talked. Ask me again.");
			return true;
		}
		inventory.RemoveItem(name, price);
		try
		{
			ItemPurchaseCooldown.MarkBought(player, source.Id, "cargo", treasureId);
		}
		catch (Exception arg2)
		{
			Plugin.Log.LogError($"Cargo cooldown save failed: {arg2}");
			inventory.RemoveItem(itemData);
			inventory.AddItem(itemPrefab2, price);
			MultiplayerIssuedLedger.Consume(player, token, "cargo", source.Id, treasureId);
			player.Message(MessageHud.MessageType.Center, Tr.T("Purchase cancelled: cooldown data could not be saved. Coins returned."));
			return true;
		}
		MultiplayerIssuedLedger.Confirm(player, token, "cargo", source.Id, treasureId);
		player.Message(MessageHud.MessageType.Center, Tr.F("{0}: Deliver {1} to the other trader.", source.Name, treasureDefinition.DisplayName));
		TraderBanter.PurchaseAtShop();
		return true;
	}
}
