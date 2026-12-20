// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using AllInOne.Logistics;
using AllInOne.MultiUser;
using AllInOne.MultiUser.Client;

namespace AllInOne.Storage;

[HarmonyPatch(typeof(InventoryGui))]
internal class TakeAllPatch
{
	[HarmonyPatch("OnTakeAll")]
	[HarmonyPrefix]
	internal static bool ContextSensitiveTakeAll(InventoryGui __instance)
	{
		if (!AllInOne.Settings.Ready || !StorageSettings.StoreTakeAllConfig.ChestsUseImprovedTakeAllLogic.Value)
		{
			return true;
		}
		if (!__instance.m_currentContainer || (bool)__instance.m_currentContainer.GetComponent<TombStone>())
		{
			return true;
		}
		StorageTransfers.TakeAllItemsInOrder(Player.m_localPlayer);
		return false;
	}
}

internal static partial class StorageTransfers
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
		return !item.m_shared.m_questItem && !KeptItems.Contains(item.m_shared.m_name) && (item.m_gridPos.y > 0 || includeHotbar) && (StorageSettings.StoreTakeAllConfig.StoreAllIncludesEquippedItems.Value || !item.m_equipped) && !playerConfig.IsItemNameOrSlotFavorited(item) && !CompatibilitySupport.IsEquipOrQuickSlot(inventoryHeight, inventoryWidth, item.m_gridPos);
	}

	private static List<ItemDrop.ItemData> OrderedItems(Player player, Inventory fromInventory, bool takeAllOverride, bool warehouse)
	{
		List<ItemDrop.ItemData> list;
		if (takeAllOverride)
		{
			list = new List<ItemDrop.ItemData>(fromInventory.m_inventory);
		}
		else
		{
			UserConfig playerConfig = UserConfig.GetPlayerConfig(player.GetPlayerID());
			bool includeHotbar = !warehouse && StorageSettings.GeneralConfig.OverrideHotkeyBarBehavior.Value != StorageSettings.OverrideHotkeyBarBehavior.NeverAffectHotkeyBar && StorageSettings.StoreTakeAllConfig.StoreAllIncludesHotkeyBar.Value;
			list = fromInventory.m_inventory.Where(item => (!warehouse || WarehouseDeposit.CanBulkStore(item)) &&
				ShouldStoreItem(item, playerConfig, fromInventory.GetHeight(), fromInventory.GetWidth(), includeHotbar)).ToList();
		}
		list.Sort((ItemDrop.ItemData a, ItemDrop.ItemData b) => Helper.CompareSlotOrder(a.m_gridPos, b.m_gridPos));
		return list;
	}

	internal static void TakeAllItemsInOrder(Player player) =>
		TransferAll(player, StockBox.Open(InventoryGui.instance.m_currentContainer), take: true);

	internal static void StoreAllItemsInOrder(Player player) =>
		TransferAll(player, StockBox.Open(InventoryGui.instance.m_currentContainer), take: false);

	internal static bool TransferAll(Player player, StockBox box, bool take, bool warehouse = false)
	{
		if (Session.Busy || ChestTransfers.Busy || !CanAccess(box, player) ||
			warehouse && !LogisticsModule.Access(box, player)) return false;
		if (!warehouse) InventoryGui.instance.SetupDragItem((ItemDrop.ItemData)null, (Inventory)null, 0);
		var from = take ? box.GetInventory() : player.GetInventory();
		bool moved = false;
		int token = Session.Begin();
		try
		{
			foreach (var expected in OrderedItems(player, from, take, warehouse))
			{
				// Owner commits may replace the live inventory during this loop.
				var item = ChestOrder.At(from, expected.m_gridPos);
				if (!ChestOrder.Equal(item, expected) || warehouse && !take &&
					LogisticsModule.ProtectedSlot(player, from, item.m_gridPos, item)) continue;
				moved |= TransferStack(player, box, item, take, warehouse);
			}
			return moved;
		}
		finally
		{
			Session.End(token);
			if (warehouse && moved && !ChestTransfers.Busy && InventoryGui.instance) InventoryGui.instance.UpdateCraftingPanel();
		}
	}

	// Open chest, area stack and warehouse actions use one debit path. Remote
	// and warehouse operations already escrow the outgoing stack in Start.
	private static bool TransferStack(Player player, Container box, ItemDrop.ItemData item, bool take) =>
		TransferStack(player, StockBox.Open(box), item, take, false);

	private static bool TransferStack(Player player, StockBox box, ItemDrop.ItemData item, bool take, bool warehouse)
	{
		if (item?.m_shared == null || item.m_shared.m_questItem || item.m_stack <= 0 || !CanAccess(box, player) ||
			!take && !DrawerRules.Accepts(box.Live, item)) return false;
		var bag = player.GetInventory();
		var source = take ? box.GetInventory() : bag;
		var target = take ? bag : box.GetInventory();
		if (!source.ContainsItem(item) || !take && KeptItems.Protects(bag, item) || warehouse && !LogisticsModule.Access(box, player)) return false;
		if (warehouse || !box.Live.IsOwner())
			return ChestTransfers.Start(box, bag, take ? ActionKind.Take : ActionKind.Put, item, item.m_stack,
				ChestOrder.Any, warehouse: warehouse);
		ResourceTurn.Manual(box.Live);
		int previous = item.m_stack;
		if (!target.AddItem(item))
		{
			// Vanilla may have filled part of an existing stack.
			if (item.m_stack >= previous) return false;
			source.Changed(false, false);
			return true;
		}
		source.RemoveItem(item);
		if (!take && item.m_equipped)
		{
			player.RemoveEquipAction(item);
			player.UnequipItem(item, triggerEquipEffects: false);
		}
		return true;
	}
}
