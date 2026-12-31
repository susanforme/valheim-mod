using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System;
using System.Collections.Generic;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

internal static class InventoryPreventStackAll
{
	private sealed class StackAllState : IDisposable
	{
		private readonly Inventory inventory;

		private readonly IDisposable batch;

		private readonly List<(int Index, ItemDrop.ItemData Item)> removedItems = new List<(int, ItemDrop.ItemData)>();

		private bool restored;

		private bool disposed;

		internal StackAllState(Inventory inventory)
		{
			this.inventory = inventory;
			batch = PlayerInventoryOperations.Batch(inventory);
		}

		internal void RemoveProtectedItems()
		{
			Player localPlayer = Player.m_localPlayer;
			var hotbar = SlotSettings.hotbarPreventStackAll.Value ? inventory.GetHotbar() : null;
			for (int num = inventory.m_inventory.Count - 1; num >= 0; num--)
			{
				ItemDrop.ItemData itemData = inventory.m_inventory[num];
				if (itemData != null && (AllInOne.Storage.KeptItems.Protects(inventory, itemData) || AllInOne.SlotLock.IsLocked(inventory, itemData) || !AllowStackAll(itemData, hotbar)) && ((object)localPlayer == null || !localPlayer.IsItemEquiped(itemData)))
				{
					removedItems.Add((num, itemData));
					inventory.m_inventory.RemoveAt(num);
				}
			}
			SlotSettings.LogDebug($"Removed {removedItems.Count} unequipped protected items from player inventory before StackAll");
		}

		internal void Restore()
		{
			if (restored)
			{
				return;
			}
			for (int num = removedItems.Count - 1; num >= 0; num--)
			{
				var (val, item) = removedItems[num];
				if (!inventory.m_inventory.Contains(item))
				{
					inventory.m_inventory.Insert(Math.Min(val, inventory.m_inventory.Count), item);
				}
			}
			restored = true;
			Slots.ClearCachedItems();
			SlotSettings.LogDebug($"Returned {removedItems.Count} unequipped protected items to player inventory after StackAll");
			removedItems.Clear();
		}

		public void Dispose()
		{
			if (disposed)
			{
				return;
			}
			try
			{
				Restore();
			}
			finally
			{
				disposed = true;
				batch.Dispose();
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "StackAll")]
	private static class Inventory_StackAll_PreventStackingItemsFromSlots
	{
		[HarmonyPriority(800)]
		private static void Prefix(Inventory fromInventory, bool __runOriginal, out StackAllState __state)
		{
			__state = null;
			if (__runOriginal && fromInventory != null && fromInventory == Slots.PlayerInventory)
			{
				__state = new StackAllState(fromInventory);
				__state.RemoveProtectedItems();
			}
		}

		[HarmonyPriority(800)]
		private static void Postfix(StackAllState __state)
		{
			__state?.Restore();
		}

		[HarmonyPriority(0)]
		private static void Finalizer(StackAllState __state)
		{
			__state?.Dispose();
		}
	}

	private static bool AllowStackAll(ItemDrop.ItemData item, List<ItemDrop.ItemData> hotbar)
	{
		Slots.Slot itemSlot = Slots.GetItemSlot(item);
		if (itemSlot == null)
		{
			return hotbar == null || !hotbar.Contains(item);
		}
		if (itemSlot.IsQuickSlot)
		{
			return !SlotSettings.quickSlotsPreventStackAll.Value;
		}
		if (itemSlot.IsEquipmentSlot)
		{
			return !SlotSettings.equipmentSlotsPreventStackAll.Value;
		}
		if (itemSlot.IsMiscSlot || itemSlot.IsCoinSlot)
		{
			return !SlotSettings.miscSlotsPreventStackAll.Value;
		}
		if (itemSlot.IsAmmoSlot)
		{
			return !SlotSettings.ammoSlotsPreventStackAll.Value;
		}
		if (itemSlot.IsFoodSlot)
		{
			return !SlotSettings.foodSlotsPreventStackAll.Value;
		}
		return true;
	}
}
