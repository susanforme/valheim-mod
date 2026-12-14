// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using AllInOne;

namespace QuickStackStore;

[HarmonyPatch(typeof(InventoryGui))]
internal class TakeAllPatch
{
	[HarmonyPatch("OnTakeAll")]
	[HarmonyPrefix]
	internal static bool ContextSensitiveTakeAll(InventoryGui __instance)
	{
		if (!AllInOne.Settings.Ready || !QSSConfig.StoreTakeAllConfig.ChestsUseImprovedTakeAllLogic.Value)
		{
			return true;
		}
		if (!__instance.m_currentContainer || (bool)__instance.m_currentContainer.GetComponent<TombStone>())
		{
			return true;
		}
		StoreTakeAllModule.TakeAllItemsInOrder(Player.m_localPlayer);
		return false;
	}
}

internal class StoreTakeAllModule
{
	internal static void DoTakeAllWithKeybind(Player player)
	{
		if ((bool)InventoryGui.instance && InventoryGui.IsVisible() && !(player != Player.m_localPlayer))
		{
			InventoryGui.instance.OnTakeAll();
		}
	}

	internal static void DoStoreAllWithKeybind(Player player)
	{
		if ((bool)InventoryGui.instance && InventoryGui.IsVisible() && !(player != Player.m_localPlayer))
		{
			StoreAllItemsInOrder(player);
		}
	}

	private static bool ShouldStoreItem(ItemDrop.ItemData item, UserConfig playerConfig, int inventoryHeight, int inventoryWidth, bool includeHotbar)
	{
		return (item.m_gridPos.y > 0 || includeHotbar) && (QSSConfig.StoreTakeAllConfig.StoreAllIncludesEquippedItems.Value || !item.m_equipped) && !playerConfig.IsItemNameOrSlotFavorited(item) && !CompatibilitySupport.IsEquipOrQuickSlot(inventoryHeight, inventoryWidth, item.m_gridPos);
	}

	internal static List<ItemDrop.ItemData> OrderedItems(Player player, Inventory fromInventory, bool takeAllOverride)
	{
		List<ItemDrop.ItemData> list;
		if (takeAllOverride)
		{
			list = new List<ItemDrop.ItemData>(fromInventory.m_inventory);
		}
		else
		{
			UserConfig playerConfig = UserConfig.GetPlayerConfig(player.GetPlayerID());
			bool includeHotbar = QSSConfig.GeneralConfig.OverrideHotkeyBarBehavior.Value != QSSConfig.OverrideHotkeyBarBehavior.NeverAffectHotkeyBar && QSSConfig.StoreTakeAllConfig.StoreAllIncludesHotkeyBar.Value;
			list = fromInventory.m_inventory.Where((ItemDrop.ItemData item) => ShouldStoreItem(item, playerConfig, fromInventory.GetHeight(), fromInventory.GetWidth(), includeHotbar)).ToList();
		}
		list.Sort((ItemDrop.ItemData a, ItemDrop.ItemData b) => Helper.CompareSlotOrder(a.m_gridPos, b.m_gridPos));
		return list;
	}

	internal static void TakeAllItemsInOrder(Player player)
	{
		if (AreaStackRestockHelper.CanAccess(InventoryGui.instance.m_currentContainer, player))
		{
			Inventory inventory = InventoryGui.instance.m_currentContainer.m_inventory;
			Inventory inventory2 = player.GetInventory();
			MoveAllItemsInOrder(player, inventory, inventory2, takeAllOverride: true);
		}
	}

	internal static void StoreAllItemsInOrder(Player player)
	{
		if (AreaStackRestockHelper.CanAccess(InventoryGui.instance.m_currentContainer, player))
		{
			Inventory inventory = player.GetInventory();
			Inventory inventory2 = InventoryGui.instance.m_currentContainer.m_inventory;
			MoveAllItemsInOrder(player, inventory, inventory2);
		}
	}

	internal static void MoveAllItemsInOrder(Player player, Inventory fromInventory, Inventory toInventory, bool takeAllOverride = false)
	{
		if (!AllInOne.Settings.Ready || !player || player.IsTeleporting())
		{
			return;
		}
		InventoryGui.instance.SetupDragItem((ItemDrop.ItemData)null, (Inventory)null, 0);
		var list = OrderedItems(player, fromInventory, takeAllOverride);
		int num = 0;
		foreach (ItemDrop.ItemData item in list)
		{
			if (toInventory.AddItem(item))
			{
				fromInventory.RemoveItem(item);
				num++;
				if (item.m_equipped)
				{
					Player.m_localPlayer.RemoveEquipAction(item);
					Player.m_localPlayer.UnequipItem(item, triggerEquipEffects: false);
				}
			}
		}
		if (takeAllOverride)
		{
			Helper.Log($"Moved {num} item/s from container to player inventory");
		}
		else
		{
			Helper.Log($"Moved {num} item/s from player inventory to container");
		}
		toInventory.Changed(false, false);
		fromInventory.Changed(false, false);
	}
}
