using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

public static class SimpleSort
{
	private sealed class SortState : IDisposable
	{
		private readonly Inventory inventory;

		private readonly IDisposable batch;

		private readonly List<ItemDrop.ItemData> itemsToKeep = new List<ItemDrop.ItemData>();

		private bool restored;

		private bool disposed;

		internal SortState(Inventory inventory)
		{
			this.inventory = inventory;
			batch = PlayerInventoryOperations.Batch(inventory);
		}

		internal void KeepSlotItems()
		{
			Slots.Slot[] slots = Slots.slots;
			foreach (Slots.Slot slot in slots)
			{
				ItemDrop.ItemData item = slot.Item;
				if (item != null && inventory.ContainsItem(item))
				{
					itemsToKeep.Add(item);
					inventory.m_inventory.Remove(item);
					SlotSettings.LogDebug($"SimpleSort.SortByType.Prefix: Sorting prevented for item {item.m_shared.m_name} from slot {slot}.");
				}
			}
		}

		internal void Restore()
		{
			if (restored)
			{
				return;
			}
			foreach (ItemDrop.ItemData item in itemsToKeep)
			{
				if (!inventory.ContainsItem(item))
				{
					inventory.m_inventory.Add(item);
				}
			}
			restored = true;
			Slots.ClearCachedItems();
			SlotSettings.LogDebug($"SimpleSort.SortByType: {itemsToKeep.Count} item(s) returned to player inventory after sorting.");
			itemsToKeep.Clear();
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

	[HarmonyPatch]
	public static class SimpleSort_InternalIsEquipOrQuickSlot_IgnoreExtraSlots
	{
		public static MethodBase target;

		public static bool Prepare(MethodBase original)
		{
			if (!Chainloader.PluginInfos.TryGetValue("aedenthorn.SimpleSort", out var value))
			{
				return false;
			}
			if ((object)target == null)
			{
				target = AccessTools.Method(Assembly.GetAssembly(value.Instance.GetType()).GetType("SimpleSort.BepInExPlugin"), "SortByType");
			}
			if (target == null)
			{
				return false;
			}
			if (original == null)
			{
				SlotSettings.LogInfo("SimpleSort.BepInExPlugin:SortByType method is patched to ignore items in extra slots");
			}
			return true;
		}

		public static MethodBase TargetMethod()
		{
			return target;
		}

		[HarmonyPriority(800)]
		private static void Prefix(Inventory inventory, out SortState __state)
		{
			__state = null;
			if (inventory != null && inventory == Slots.PlayerInventory)
			{
				__state = new SortState(inventory);
				__state.KeepSlotItems();
			}
		}

		[HarmonyPriority(800)]
		private static void Postfix(SortState __state)
		{
			__state?.Restore();
		}

		[HarmonyPriority(0)]
		private static void Finalizer(SortState __state)
		{
			__state?.Dispose();
		}
	}

	public const string GUID = "aedenthorn.SimpleSort";
}
