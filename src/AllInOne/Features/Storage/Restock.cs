// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using AllInOne;

namespace QuickStackStore;

internal struct RestockData(ItemDrop.ItemData itemData, int potentialCurrentStackSize, int maximumWantedStackSize)
{
	internal ItemDrop.ItemData itemData = itemData;

	internal int potentialCurrentStackSize = potentialCurrentStackSize;

	internal int maximumWantedStackSize = maximumWantedStackSize;
}

internal class RestockModule
{
	private static bool ShouldRestockItem(ItemDrop.ItemData item, UserConfig playerConfig, int inventoryHeight, int inventoryWidth, bool includeHotbar)
	{
		int configBasedMaxStackSize = GetConfigBasedMaxStackSize(item.m_shared);
		ItemDrop.ItemData.ItemType itemType = item.m_shared.m_itemType;
		return configBasedMaxStackSize > 1 && configBasedMaxStackSize > item.m_stack && (item.m_customData == null || item.m_customData.Count == 0) && (item.m_gridPos.y > 0 || includeHotbar) && (!QSSConfig.RestockConfig.RestockOnlyAmmoAndConsumables.Value || itemType == ItemDrop.ItemData.ItemType.Ammo || itemType == ItemDrop.ItemData.ItemType.Consumable) && (!QSSConfig.RestockConfig.RestockOnlyFavoritedItems.Value || playerConfig.IsItemNameOrSlotFavorited(item)) && !CompatibilitySupport.IsEquipSlot(inventoryHeight, inventoryWidth, item.m_gridPos);
	}

	private static int GetConfigBasedMaxStackSize(ItemDrop.ItemData.SharedData shared)
	{
		int num = shared.m_maxStackSize;
		int num2 = 0;
		if (shared.m_itemType == ItemDrop.ItemData.ItemType.Ammo)
		{
			num2 = QSSConfig.RestockConfig.RestockStackSizeLimitAmmo.Value;
		}
		else if (shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable)
		{
			num2 = QSSConfig.RestockConfig.RestockStackSizeLimitConsumables.Value;
		}
		if (num2 <= 0)
		{
			num2 = QSSConfig.RestockConfig.RestockStackSizeLimitGeneral.Value;
		}
		if (num2 > 0)
		{
			num = Math.Min(num, num2);
		}
		return num;
	}

	private static bool ShouldAreaRestock(Container currentContainer)
	{
		return QSSConfig.RestockConfig.RestockFromNearbyRange.Value > 0f && (currentContainer == null || QSSConfig.RestockConfig.RestockHotkeyBehaviorWhenContainerOpen.Value != QSSConfig.RestockBehavior.RestockOnlyFromCurrentContainer) && CompatibilitySupport.AllowAreaStackingRestocking();
	}

	internal static void DoRestock(Player player, bool RestockOnlyFromCurrentContainerOverride = false, bool resumed = false)
	{
		if (!AllInOne.Settings.Ready || !player || player.IsTeleporting() || !InventoryGui.instance || !InventoryGui.instance.m_container)
		{
			return;
		}
		if (!resumed && !RestockOnlyFromCurrentContainerOverride && ShouldAreaRestock(InventoryGui.instance.m_currentContainer) &&
			AreaStackRestockHelper.WaitForOwner(player, QSSConfig.RestockConfig.RestockFromNearbyRange.Value,
				() => DoRestock(player, resumed: true))) return;
		InventoryGui.instance.SetupDragItem((ItemDrop.ItemData)null, (Inventory)null, 0);
		UserConfig playerConfig = UserConfig.GetPlayerConfig(player.GetPlayerID());
		bool includeHotbar = QSSConfig.GeneralConfig.OverrideHotkeyBarBehavior.Value != QSSConfig.OverrideHotkeyBarBehavior.NeverAffectHotkeyBar && QSSConfig.RestockConfig.RestockIncludesHotkeyBar.Value;
		List<RestockData> list = (from itemData in player.GetInventory().m_inventory
			where ShouldRestockItem(itemData, playerConfig, player.GetInventory().GetHeight(), player.GetInventory().GetWidth(), includeHotbar)
			select new RestockData(itemData, itemData.m_stack, GetConfigBasedMaxStackSize(itemData.m_shared))).ToList();
		int count = list.Count;
		if (count == 0 && QSSConfig.RestockConfig.ShowRestockResultMessage.Value)
		{
			player.Message(MessageHud.MessageType.Center, LocalizationConfig.GetRelevantTranslation(LocalizationConfig.RestockResultMessageNothing, "RestockResultMessageNothing"), 0, (Sprite)null, false);
			return;
		}
		list.Sort((RestockData a, RestockData b) => -1 * Helper.CompareSlotOrder(a.itemData.m_gridPos, b.itemData.m_gridPos));
		int num = 0;
		HashSet<Vector2i> hashSet = new HashSet<Vector2i>();
		Container currentContainer = InventoryGui.instance.m_currentContainer;
		if (AreaStackRestockHelper.CanAccess(currentContainer, player) && !AllInOne.Logistics.StoragePreferences.IsSkipped(currentContainer))
		{
			num = RestockFromThisContainer(list, player.GetInventory(), currentContainer, hashSet);
		}
		if (RestockOnlyFromCurrentContainerOverride || !ShouldAreaRestock(currentContainer))
		{
			ReportRestockResult(player, num, hashSet.Count, count);
			return;
		}
		List<Container> list2 = ContainerFinder.FindContainersInRange(player.transform.position, QSSConfig.RestockConfig.RestockFromNearbyRange.Value);
		var stopwatch = Helper.Logging(QSSConfig.DebugSeverity.AlsoSpeedTests) ? Stopwatch.StartNew() : null;
		if (list2.Count > 0)
		{
			num += RestockFromMultipleContainers(list, player, list2, hashSet);
		}
		if (stopwatch != null) Helper.Log($"Restocking time: {stopwatch.Elapsed}", QSSConfig.DebugSeverity.AlsoSpeedTests);
		ReportRestockResult(player, num, hashSet.Count, count);
	}

	private static int RestockFromThisContainer(List<RestockData> itemsToRestock, Inventory playerInventory, Container box, HashSet<Vector2i> partiallyFilledStacks, bool callPlayerInvChanged = true)
	{
		if (itemsToRestock != null && itemsToRestock.Count <= 0)
		{
			return 0;
		}
		var container = box.m_inventory;
		int num = 0;
		for (int num2 = itemsToRestock.Count - 1; num2 >= 0; num2--)
		{
			RestockData restockData = itemsToRestock[num2];
			for (int num3 = container.m_inventory.Count - 1; num3 >= 0; num3--)
			{
				ItemDrop.ItemData itemData = container.m_inventory[num3];
				if ((itemData.m_customData == null || itemData.m_customData.Count <= 0) && !(itemData.m_shared.m_name != restockData.itemData.m_shared.m_name) && itemData.m_quality == restockData.itemData.m_quality)
				{
					int num4 = Math.Min(restockData.maximumWantedStackSize - restockData.potentialCurrentStackSize, itemData.m_stack);
					if (num4 > 0 && playerInventory.MoveItemToThis(container, itemData, num4,
						restockData.itemData.m_gridPos.x, restockData.itemData.m_gridPos.y))
					{
						ResourceTurn.Manual(box);
						restockData.potentialCurrentStackSize += num4;
						itemsToRestock[num2] = restockData;
						partiallyFilledStacks.Add(restockData.itemData.m_gridPos);
					}
					if (restockData.potentialCurrentStackSize == restockData.maximumWantedStackSize)
					{
						itemsToRestock.RemoveAt(num2);
						num++;
						break;
					}
				}
			}
		}
		if (callPlayerInvChanged)
		{
			playerInventory.Changed(false, false);
		}
		return num;
	}

	private static int RestockFromMultipleContainers(List<RestockData> itemsToRestock, Player player, List<Container> containers, HashSet<Vector2i> partialRestockCounter)
	{
		return AreaStackRestockHelper.Visit(player, containers, box =>
			RestockFromThisContainer(itemsToRestock, player.GetInventory(), box, partialRestockCounter, callPlayerInvChanged: false));
	}

	public static void ReportRestockResult(Player player, int movedCount, int partiallyFilledCount, int totalCount)
	{
		if (QSSConfig.RestockConfig.ShowRestockResultMessage.Value)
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
