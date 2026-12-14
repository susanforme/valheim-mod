// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using System;
using System.Collections.Generic;
using AllInOne.Logistics;
using AllInOne.MultiUser;
using System.Linq;
using UnityEngine;
using AllInOne;

namespace AllInOne.Storage;

internal struct RestockData(ItemDrop.ItemData itemData, int potentialCurrentStackSize, int maximumWantedStackSize)
{
	internal ItemDrop.ItemData itemData = itemData;

	internal int potentialCurrentStackSize = potentialCurrentStackSize;

	internal int maximumWantedStackSize = maximumWantedStackSize;
}

internal static partial class StorageTransfers
{
	private static bool ShouldRestockItem(ItemDrop.ItemData item, UserConfig playerConfig, int inventoryHeight, int inventoryWidth, bool includeHotbar)
	{
		int configBasedMaxStackSize = GetConfigBasedMaxStackSize(item.m_shared);
		ItemDrop.ItemData.ItemType itemType = item.m_shared.m_itemType;
		return configBasedMaxStackSize > 1 && configBasedMaxStackSize > item.m_stack && (item.m_customData == null || item.m_customData.Count == 0) && (item.m_gridPos.y > 0 || includeHotbar) && (!StorageSettings.RestockConfig.RestockOnlyAmmoAndConsumables.Value || itemType == ItemDrop.ItemData.ItemType.Ammo || itemType == ItemDrop.ItemData.ItemType.Consumable) && (!StorageSettings.RestockConfig.RestockOnlyFavoritedItems.Value || playerConfig.IsItemNameOrSlotFavorited(item)) && !CompatibilitySupport.IsEquipSlot(inventoryHeight, inventoryWidth, item.m_gridPos);
	}

	private static int GetConfigBasedMaxStackSize(ItemDrop.ItemData.SharedData shared)
	{
		int num = shared.m_maxStackSize;
		int num2 = 0;
		if (shared.m_itemType == ItemDrop.ItemData.ItemType.Ammo)
		{
			num2 = StorageSettings.RestockConfig.RestockStackSizeLimitAmmo.Value;
		}
		else if (shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable)
		{
			num2 = StorageSettings.RestockConfig.RestockStackSizeLimitConsumables.Value;
		}
		if (num2 <= 0)
		{
			num2 = StorageSettings.RestockConfig.RestockStackSizeLimitGeneral.Value;
		}
		if (num2 > 0)
		{
			num = Math.Min(num, num2);
		}
		return num;
	}

	internal static void DoRestock(Player player, bool RestockOnlyFromCurrentContainerOverride = false) =>
		Run(player, HandoffUse.Restock, RestockOnlyFromCurrentContainerOverride);

	private static void Restock(Player player, Container opened, List<Container> boxes)
	{
		UserConfig playerConfig = UserConfig.GetPlayerConfig(player.GetPlayerID());
		bool includeHotbar = StorageSettings.GeneralConfig.OverrideHotkeyBarBehavior.Value != StorageSettings.OverrideHotkeyBarBehavior.NeverAffectHotkeyBar && StorageSettings.RestockConfig.RestockIncludesHotkeyBar.Value;
		List<RestockData> list = (from itemData in player.GetInventory().m_inventory
			where ShouldRestockItem(itemData, playerConfig, player.GetInventory().GetHeight(), player.GetInventory().GetWidth(), includeHotbar)
			select new RestockData(itemData, itemData.m_stack, GetConfigBasedMaxStackSize(itemData.m_shared))).ToList();
		int count = list.Count;
		if (count == 0)
		{
			if (StorageSettings.RestockConfig.ShowRestockResultMessage.Value)
				player.Message(MessageHud.MessageType.Center, LocalizationConfig.GetRelevantTranslation(LocalizationConfig.RestockResultMessageNothing, "RestockResultMessageNothing"), 0, (Sprite)null, false);
			return;
		}
		list.Sort((RestockData a, RestockData b) => -1 * Helper.CompareSlotOrder(a.itemData.m_gridPos, b.itemData.m_gridPos));
		var partial = new HashSet<Vector2i>();
		int moved = Visit(player, opened, boxes, HandoffUse.Restock, box =>
			RestockFromThisContainer(list, player.GetInventory(), box, partial), () => list.Count == 0);
		ReportRestockResult(player, moved, partial.Count, count);
	}

	private static int RestockFromThisContainer(List<RestockData> targets, Inventory bag, Container box, HashSet<Vector2i> filled)
	{
		var inventory = box.m_inventory;
		int completed = 0;
		for (int index = targets.Count - 1; index >= 0; index--)
		{
			var target = targets[index];
			for (int slot = inventory.m_inventory.Count - 1; slot >= 0; slot--)
			{
				var source = inventory.m_inventory[slot];
				if (source.m_customData?.Count > 0 || !ChestOrder.Stackable(source, target.itemData)) continue;
				if (!bag.ContainsItem(target.itemData)) break;
				var plan = TransferScope.Refill(target.maximumWantedStackSize, target.potentialCurrentStackSize,
					target.itemData.m_stack, source.m_stack);
				if (plan.Amount > 0)
				{
					var position = target.itemData.m_gridPos;
					if (!bag.MoveItemToThis(inventory, source, plan.Amount, position.x, position.y)) continue;
					ResourceTurn.Manual(box);
					target.potentialCurrentStackSize = plan.Projected;
					targets[index] = target;
					filled.Add(position);
				}
				if (plan.Projected < target.maximumWantedStackSize) continue;
				targets.RemoveAt(index);
				if (filled.Contains(target.itemData.m_gridPos)) completed++;
				break;
			}
		}
		return completed;
	}

	public static void ReportRestockResult(Player player, int movedCount, int partiallyFilledCount, int totalCount)
	{
		if (StorageSettings.RestockConfig.ShowRestockResultMessage.Value)
		{
			string text;
			if (movedCount == 0 && partiallyFilledCount == 0)
			{
				text = string.Format(LocalizationConfig.GetRelevantTranslation(LocalizationConfig.RestockResultMessageNone, "RestockResultMessageNone"), totalCount);
			}
			else if (movedCount < totalCount)
			{
				text = string.Format(LocalizationConfig.GetRelevantTranslation(LocalizationConfig.RestockResultMessagePartial, "RestockResultMessagePartial"), partiallyFilledCount, totalCount);
			}
			else if (movedCount == totalCount)
			{
				text = string.Format(LocalizationConfig.GetRelevantTranslation(LocalizationConfig.RestockResultMessageFull, "RestockResultMessageFull"), totalCount);
			}
			else
			{
				text = $"Invalid restock: Restocked more items than we originally had ({movedCount}/{totalCount})";
				Helper.LogO(text);
			}
			player.Message(MessageHud.MessageType.Center, text, 0, (Sprite)null, false);
		}
	}
}
