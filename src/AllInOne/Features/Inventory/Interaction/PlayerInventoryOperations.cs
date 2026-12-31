using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

internal static class PlayerInventoryOperations
{
	internal enum PlacementIssue
	{
		None,
		MissingInventory,
		MissingItem,
		InventoryGeometryMismatch,
		InvalidStack,
		DuplicateItemReference,
		OutOfBounds,
		Overlap,
		OrphanedSlotCell,
		InactiveSlot,
		InvalidForSlot
	}

	internal sealed class ItemReferenceComparer : IEqualityComparer<ItemDrop.ItemData>
	{
		internal static readonly ItemReferenceComparer Instance = new ItemReferenceComparer();

		public bool Equals(ItemDrop.ItemData x, ItemDrop.ItemData y)
		{
			return x == y;
		}

		public int GetHashCode(ItemDrop.ItemData obj)
		{
			return (obj != null) ? RuntimeHelpers.GetHashCode(obj) : 0;
		}
	}

	private sealed class ChangeBatch : IDisposable
	{
		private readonly Inventory inventory;

		private bool disposed;

		internal ChangeBatch(Inventory inventory)
		{
			this.inventory = ((inventory != null && !inventory.m_temoraryInventory) ? inventory : null);
			if (this.inventory != null)
			{
				batchDepth.TryGetValue(inventory, out var value);
				if (value == 0)
				{
					pendingChanged[inventory] = new PendingChange
					{
						HadCheatedItemAtStart = (IsLocalPlayerInventory(inventory) && HasCheatedResident(inventory))
					};
				}
				batchDepth[inventory] = value + 1;
			}
		}

		public void Dispose()
		{
			if (disposed)
			{
				return;
			}
			disposed = true;
			if (inventory == null || !batchDepth.TryGetValue(inventory, out var value))
			{
				return;
			}
			if (value > 1)
			{
				batchDepth[inventory] = value - 1;
				return;
			}
			batchDepth.Remove(inventory);
			if (pendingChanged.TryGetValue(inventory, out var value2))
			{
				pendingChanged.Remove(inventory);
				if (value2.HasChanges)
				{
					inventory.Changed(value2.Success, value2.SuccessfulCheatChange);
				}
			}
		}
	}

	private struct PendingChange
	{
		internal bool HasChanges;

		internal bool HadCheatedItemAtStart;

		internal bool Success;

		internal bool SuccessfulCheatChange;
	}

	private sealed class NoopChangeBatch : IDisposable
	{
		internal static readonly NoopChangeBatch Instance = new NoopChangeBatch();

		public void Dispose()
		{
		}
	}

	internal readonly struct SimulatedEquipmentPlacement
	{
		internal readonly ItemDrop.ItemData Item;

		internal readonly Slots.Slot Slot;

		internal SimulatedEquipmentPlacement(ItemDrop.ItemData item, Slots.Slot slot)
		{
			Item = item;
			Slot = slot;
		}
	}

	private sealed class VirtualSnapshotItem
	{
		internal ItemDrop.ItemData Template;

		internal int Stack;

		internal Vector2i Position;
	}

	private sealed class VirtualMoveAllState
	{
		private sealed class VirtualStack
		{
			internal ItemDrop.ItemData Template;

			internal int Stack;
		}

		private readonly Dictionary<Vector2i, VirtualStack> occupied = new Dictionary<Vector2i, VirtualStack>();

		private readonly int width;

		private readonly int height;

		internal bool IsValid { get; }

		internal VirtualMoveAllState(Inventory inventory)
		{
			width = inventory.m_width;
			height = inventory.m_height;
			bool flag = true;
			foreach (ItemDrop.ItemData item in inventory.m_inventory)
			{
				if (item == null || item.m_stack < 1 || !IsInsidePhysicalInventory(item.m_gridPos) || occupied.ContainsKey(item.m_gridPos))
				{
					flag = false;
					continue;
				}
				occupied[item.m_gridPos] = new VirtualStack
				{
					Template = item,
					Stack = item.m_stack
				};
			}
			IsValid = flag;
		}

		internal bool CanTransfer(IReadOnlyList<ItemDrop.ItemData> incoming)
		{
			List<(ItemDrop.ItemData, int)> list = new List<(ItemDrop.ItemData, int)>();
			foreach (ItemDrop.ItemData item2 in incoming)
			{
				if (item2 == null || item2.m_stack < 1)
				{
					return false;
				}
				Vector2i position = ResolveFirstPassTarget(item2, item2.m_gridPos);
				int num = TryAddAtPosition(item2, item2.m_stack, position);
				if (num > 0)
				{
					list.Add((item2, num));
				}
			}
			foreach (var item3 in list)
			{
				ItemDrop.ItemData item = item3.Item1;
				int num2 = ConsumeStackCapacity(item, item3.Item2);
				if (num2 > 0)
				{
					Vector2i key = FindEmptyRegularPositionVirtual(item);
					if (key.x < 0)
					{
						key = FindEmptyQuickPositionVirtual();
					}
					if (key.x < 0)
					{
						key = FindEmptyValidSlotPositionVirtual(item);
					}
					if (key.x < 0)
					{
						return false;
					}
					occupied[key] = new VirtualStack
					{
						Template = item,
						Stack = num2
					};
				}
			}
			return true;
		}

		internal IEnumerable<VirtualSnapshotItem> Snapshot()
		{
			foreach (KeyValuePair<Vector2i, VirtualStack> entry in occupied)
			{
				yield return new VirtualSnapshotItem
				{
					Template = entry.Value.Template,
					Stack = entry.Value.Stack,
					Position = entry.Key
				};
			}
		}

		private Vector2i ResolveFirstPassTarget(ItemDrop.ItemData item, Vector2i requested)
		{
			if (!IsInsidePhysicalInventory(requested) || requested.y < Slots.InventoryHeightPlayer)
			{
				return requested;
			}
			if (occupied.ContainsKey(requested))
			{
				return requested;
			}
			Slots.Slot slotInGrid = Slots.GetSlotInGrid(requested);
			if (slotInGrid == null || slotInGrid.ItemFits(item))
			{
				return requested;
			}
			Vector2i result = FindEmptyValidSlotPositionVirtual(item);
			if (result.x >= 0)
			{
				return result;
			}
			if (TryMakeFreeRegularPositionVirtual(out var freedPosition))
			{
				return freedPosition;
			}
			return requested;
		}

		private bool TryMakeFreeRegularPositionVirtual(out Vector2i freedPosition)
		{
			freedPosition = FindFirstEmptyRegularPositionVirtual();
			if (freedPosition.x >= 0)
			{
				return true;
			}
			List<KeyValuePair<Vector2i, VirtualStack>> list = (from entry in occupied
				where entry.Key.y >= 0 && entry.Key.y < Slots.InventoryHeightPlayer
				orderby entry.Key.y descending, entry.Key.x descending
				select entry).ToList();
			foreach (KeyValuePair<Vector2i, VirtualStack> item in list)
			{
				Slots.Slot slot = FindEmptyEquipmentSlotVirtual(item.Value.Template) ?? FindEmptyValidSlotVirtual(item.Value.Template);
				if (slot == null)
				{
					continue;
				}
				occupied.Remove(item.Key);
				occupied[slot.GridPosition] = item.Value;
				freedPosition = item.Key;
				return true;
			}
			return false;
		}

		private Vector2i FindFirstEmptyRegularPositionVirtual()
		{
			int num = Math.Min(Slots.InventoryHeightPlayer, height);
			for (int num2 = num - 1; num2 >= 0; num2--)
			{
				for (int num3 = width - 1; num3 >= 0; num3--)
				{
					Vector2i vector2i = new Vector2i(num3, num2);
					if (!occupied.ContainsKey(vector2i))
					{
						return vector2i;
					}
				}
			}
			return Slots.emptyPosition;
		}

		private Slots.Slot FindEmptyEquipmentSlotVirtual(ItemDrop.ItemData item)
		{
			if (Slots.TryGetSavedPlayerSlot(item, out var slot) && slot.IsEquipmentSlot && IsUsableAndFree(slot, item))
			{
				return slot;
			}
			Slots.Slot slot2 = Slots.GetEquipmentSlots().FirstOrDefault((Slots.Slot slot3) => slot3.IsCustomSlot && IsUsableAndFree(slot3, item));
			if (slot2 != null)
			{
				return slot2;
			}
			if (Slots.IsCustomSlotItem(item) && !SlotSettings.customSlotItemsCanUseRegularEquipmentSlots.Value)
			{
				return null;
			}
			return Slots.GetEquipmentSlots().FirstOrDefault((Slots.Slot slot3) => !slot3.IsCustomSlot && IsUsableAndFree(slot3, item));
		}

		private Slots.Slot FindEmptyValidSlotVirtual(ItemDrop.ItemData item)
		{
			if (Slots.TryGetSavedPlayerSlot(item, out var slot) && IsUsableAndFree(slot, item))
			{
				return slot;
			}
			Slots.Slot slot2 = Slots.slots.FirstOrDefault((Slots.Slot slot3) => slot3 != null && slot3.IsCustomSlot && IsUsableAndFree(slot3, item));
			return slot2 ?? Slots.slots.FirstOrDefault((Slots.Slot slot3) => slot3 != null && IsUsableAndFree(slot3, item));
		}

		private int TryAddAtPosition(ItemDrop.ItemData item, int amount, Vector2i position)
		{
			if (!IsInsidePhysicalInventory(position))
			{
				return amount;
			}
			if (!occupied.TryGetValue(position, out var value))
			{
				occupied[position] = new VirtualStack
				{
					Template = item,
					Stack = amount
				};
				return 0;
			}
			if (!CanStackAtPosition(value.Template, item))
			{
				return amount;
			}
			int val = Math.Max(0, value.Template.m_shared.m_maxStackSize - value.Stack);
			int num = Math.Min(amount, val);
			value.Stack += num;
			return amount - num;
		}

		private int ConsumeStackCapacity(ItemDrop.ItemData item, int amount)
		{
			int num = amount;
			foreach (VirtualStack value in occupied.Values)
			{
				if (!CanStackGlobally(value.Template, item))
				{
					continue;
				}
				int num2 = Math.Max(0, value.Template.m_shared.m_maxStackSize - value.Stack);
				if (num2 > 0)
				{
					int num3 = Math.Min(num, num2);
					value.Stack += num3;
					num -= num3;
					if (num <= 0)
					{
						break;
					}
				}
			}
			return num;
		}

		private Vector2i FindEmptyRegularPositionVirtual(ItemDrop.ItemData item)
		{
			bool flag = Slots.PlayerInventory == null || Slots.PlayerInventory.TopFirst(item);
			int num = Math.Min(Slots.InventoryHeightPlayer, height);
			if (flag)
			{
				for (int i = 0; i < num; i++)
				{
					for (int j = 0; j < width; j++)
					{
						Vector2i vector2i = new Vector2i(j, i);
						if (!occupied.ContainsKey(vector2i))
						{
							return vector2i;
						}
					}
				}
			}
			else
			{
				for (int num2 = num - 1; num2 >= 0; num2--)
				{
					for (int k = 0; k < width; k++)
					{
						Vector2i vector2i2 = new Vector2i(k, num2);
						if (!occupied.ContainsKey(vector2i2))
						{
							return vector2i2;
						}
					}
				}
			}
			return Slots.emptyPosition;
		}

		private Vector2i FindEmptyQuickPositionVirtual()
		{
			Slots.Slot[] quickSlots = Slots.GetQuickSlots();
			foreach (Slots.Slot slot in quickSlots)
			{
				if (slot != null && slot.IsActive && IsInsidePhysicalInventory(slot.GridPosition) && !occupied.ContainsKey(slot.GridPosition))
				{
					return slot.GridPosition;
				}
			}
			return Slots.emptyPosition;
		}

		private Vector2i FindEmptyValidSlotPositionVirtual(ItemDrop.ItemData item)
		{
			return FindEmptyValidSlotVirtual(item)?.GridPosition ?? Slots.emptyPosition;
		}

		private bool IsUsableAndFree(Slots.Slot slot, ItemDrop.ItemData item)
		{
			return slot != null && !slot.IsEmptySlot && slot.IsActive && slot.ItemFits(item) && IsInsidePhysicalInventory(slot.GridPosition) && !occupied.ContainsKey(slot.GridPosition);
		}

		private bool IsInsidePhysicalInventory(Vector2i pos)
		{
			return pos.x >= 0 && pos.x < width && pos.y >= 0 && pos.y < height;
		}

		private static bool CanStackAtPosition(ItemDrop.ItemData target, ItemDrop.ItemData incoming)
		{
			return target != null && incoming != null && target.m_shared.m_name == incoming.m_shared.m_name && target.m_worldLevel == incoming.m_worldLevel && (target.m_shared.m_maxQuality <= 1 || target.m_quality == incoming.m_quality);
		}

		private static bool CanStackGlobally(ItemDrop.ItemData target, ItemDrop.ItemData incoming)
		{
			return target != null && incoming != null && target.m_shared.m_name == incoming.m_shared.m_name && target.m_quality == incoming.m_quality && target.m_worldLevel == incoming.m_worldLevel;
		}
	}

	private sealed class VirtualInventoryState
	{
		private sealed class VirtualItem
		{
			internal ItemDrop.ItemData Template;

			internal int Stack;

			internal Vector2i Position;
		}

		private readonly Dictionary<Vector2i, VirtualItem> occupied = new Dictionary<Vector2i, VirtualItem>();

		private readonly List<VirtualItem> items = new List<VirtualItem>();

		internal bool IsValid { get; }

		internal VirtualInventoryState(IEnumerable<VirtualSnapshotItem> snapshot)
		{
			bool flag = snapshot != null;
			if (snapshot != null)
			{
				foreach (VirtualSnapshotItem item in snapshot)
				{
					if (item?.Template == null || item.Stack < 1 || !IsInsideFullInventory(item.Position) || occupied.ContainsKey(item.Position))
					{
						flag = false;
						continue;
					}
					VirtualItem virtualItem = new VirtualItem
					{
						Template = item.Template,
						Stack = item.Stack,
						Position = item.Position
					};
					occupied[virtualItem.Position] = virtualItem;
					items.Add(virtualItem);
				}
			}
			IsValid = flag;
		}

		internal bool CanSettle()
		{
			if (!IsValid)
			{
				return false;
			}
			foreach (VirtualItem item in items.ToList())
			{
				if (IsSemanticallyValid(item) || TryRelocate(item))
				{
					continue;
				}
				return false;
			}
			return items.All(IsSemanticallyValid);
		}

		internal float AddedCoinWeight(Inventory inventory)
		{
			var slot = Slots.CoinSlot;
			var pos = slot.GridPosition;
			if (!occupied.TryGetValue(pos, out var after) || !slot.ItemFits(after.Template)) return 0f;
			var before = inventory.GetItemAt(pos.x, pos.y);
			int added = after.Stack - (before?.m_stack ?? 0);
			return added > 0 ? after.Template.GetWeight(added) : 0f;
		}

		internal List<SimulatedEquipmentPlacement> GetEquipmentPlacements(HashSet<ItemDrop.ItemData> incoming)
		{
			List<SimulatedEquipmentPlacement> list = new List<SimulatedEquipmentPlacement>();
			if (incoming == null || incoming.Count == 0)
			{
				return list;
			}
			foreach (VirtualItem item in items)
			{
				if (item?.Template != null && incoming.Contains(item.Template))
				{
					Slots.Slot slotInGrid = Slots.GetSlotInGrid(item.Position);
					if (slotInGrid != null && slotInGrid.IsEquipmentSlot && IsUsableSlot(slotInGrid, item.Template))
					{
						list.Add(new SimulatedEquipmentPlacement(item.Template, slotInGrid));
					}
				}
			}
			return list;
		}

		private bool TryRelocate(VirtualItem item)
		{
			if (Slots.TryGetSavedPlayerSlot(item.Template, out var slot) && IsUsableSlot(slot, item.Template) && IsFree(slot.GridPosition))
			{
				MoveVirtual(item, slot.GridPosition);
				return true;
			}
			if (TryFindEmptyRegular(item.Template, out var destination))
			{
				MoveVirtual(item, destination);
				return true;
			}
			if (TryFindFreeQuickSlot(out var result))
			{
				MoveVirtual(item, result.GridPosition);
				return true;
			}
			if (TryFindFreeSlot(item.Template, out var result2))
			{
				MoveVirtual(item, result2.GridPosition);
				return true;
			}
			if (TryMoveRegularOccupantIntoSlot(out var freedPosition))
			{
				MoveVirtual(item, freedPosition);
				return true;
			}
			return false;
		}

		private void MoveVirtual(VirtualItem item, Vector2i target)
		{
			occupied.Remove(item.Position);
			item.Position = target;
			occupied[target] = item;
		}

		private bool IsSemanticallyValid(VirtualItem item)
		{
			if (item == null || item.Template == null || item.Stack < 1 || !IsInsideFullInventory(item.Position))
			{
				return false;
			}
			if (item.Position.y < Slots.InventoryHeightPlayer)
			{
				return true;
			}
			Slots.Slot slotInGrid = Slots.GetSlotInGrid(item.Position);
			return IsUsableSlot(slotInGrid, item.Template);
		}

		private bool TryMoveRegularOccupantIntoSlot(out Vector2i freedPosition)
		{
			freedPosition = Slots.emptyPosition;
			List<VirtualItem> list = (from item in items
				where item.Position.y >= 0 && item.Position.y < Slots.InventoryHeightPlayer
				orderby item.Position.y descending, item.Position.x descending
				select item).ToList();
			foreach (VirtualItem item in list)
			{
				if (!TryFindFreeEquipmentSlot(item.Template, out var result) && !TryFindFreeSlot(item.Template, out result))
				{
					continue;
				}
				Vector2i position = item.Position;
				MoveVirtual(item, result.GridPosition);
				freedPosition = position;
				return true;
			}
			return false;
		}

		private bool TryFindEmptyRegular(ItemDrop.ItemData item, out Vector2i destination)
		{
			if (Slots.PlayerInventory == null || Slots.PlayerInventory.TopFirst(item))
			{
				for (int i = 0; i < Slots.InventoryHeightPlayer; i++)
				{
					for (int j = 0; j < Slots.InventoryWidth; j++)
					{
						if (IsFree(new Vector2i(j, i)))
						{
							destination = new Vector2i(j, i);
							return true;
						}
					}
				}
			}
			else
			{
				for (int num = Slots.InventoryHeightPlayer - 1; num >= 0; num--)
				{
					for (int k = 0; k < Slots.InventoryWidth; k++)
					{
						if (IsFree(new Vector2i(k, num)))
						{
							destination = new Vector2i(k, num);
							return true;
						}
					}
				}
			}
			destination = Slots.emptyPosition;
			return false;
		}

		private bool TryFindFreeEquipmentSlot(ItemDrop.ItemData item, out Slots.Slot result)
		{
			result = null;
			if (Slots.TryGetSavedPlayerSlot(item, out var slot) && slot.IsEquipmentSlot && IsUsableSlot(slot, item) && IsFree(slot.GridPosition))
			{
				result = slot;
				return true;
			}
			result = Slots.GetEquipmentSlots().FirstOrDefault((Slots.Slot slot2) => slot2.IsCustomSlot && IsUsableSlot(slot2, item) && IsFree(slot2.GridPosition));
			if (result != null)
			{
				return true;
			}
			if (Slots.IsCustomSlotItem(item) && !SlotSettings.customSlotItemsCanUseRegularEquipmentSlots.Value)
			{
				return false;
			}
			result = Slots.GetEquipmentSlots().FirstOrDefault((Slots.Slot slot2) => !slot2.IsCustomSlot && IsUsableSlot(slot2, item) && IsFree(slot2.GridPosition));
			return result != null;
		}

		private bool TryFindFreeQuickSlot(out Slots.Slot result)
		{
			result = Slots.GetQuickSlots().FirstOrDefault((Slots.Slot slot) => slot != null && slot.IsActive && !slot.IsEmptySlot && IsFree(slot.GridPosition));
			return result != null;
		}

		private bool TryFindFreeSlot(ItemDrop.ItemData item, out Slots.Slot result)
		{
			result = null;
			if (Slots.TryGetSavedPlayerSlot(item, out var slot) && IsUsableSlot(slot, item) && IsFree(slot.GridPosition))
			{
				result = slot;
				return true;
			}
			result = Slots.slots.FirstOrDefault((Slots.Slot slot2) => slot2.IsCustomSlot && IsUsableSlot(slot2, item) && IsFree(slot2.GridPosition));
			if (result != null)
			{
				return true;
			}
			result = Slots.slots.FirstOrDefault((Slots.Slot slot2) => IsUsableSlot(slot2, item) && IsFree(slot2.GridPosition));
			return result != null;
		}

		private bool IsFree(Vector2i position)
		{
			return !occupied.ContainsKey(position);
		}

		private static bool IsUsableSlot(Slots.Slot slot, ItemDrop.ItemData item)
		{
			return slot != null && !slot.IsEmptySlot && slot.IsActive && slot.ItemFits(item);
		}
	}

	[HarmonyPatch]
	private static class Inventory_AddItem_BatchPlayerChanges
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			return from method in AccessTools.GetDeclaredMethods(typeof(Inventory))
				where method.Name == "AddItem"
				select method;
		}

		[HarmonyPriority(800)]
		private static void Prefix(Inventory __instance, out IDisposable __state)
		{
			__state = ((__instance == Slots.PlayerInventory) ? AutomaticBatch(__instance) : null);
		}

		[HarmonyFinalizer]
		[HarmonyPriority(0)]
		private static void Finalizer(IDisposable __state)
		{
			__state?.Dispose();
		}
	}

	[HarmonyPatch(typeof(Inventory), "MoveAll")]
	private static class Inventory_MoveAll_BatchPlayerChanges
	{
		[HarmonyPriority(800)]
		private static void Prefix(Inventory __instance, Inventory fromInventory, out IDisposable __state)
		{
			Inventory playerInventory = Slots.PlayerInventory;
			__state = ((playerInventory != null && (__instance == playerInventory || fromInventory == playerInventory)) ? AutomaticBatch(playerInventory) : null);
		}

		[HarmonyFinalizer]
		[HarmonyPriority(0)]
		private static void Finalizer(IDisposable __state)
		{
			__state?.Dispose();
		}
	}

	[HarmonyPatch]
	private static class Inventory_RemoveItem_BatchPlayerChanges
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			return from method in AccessTools.GetDeclaredMethods(typeof(Inventory))
				where method.Name == "RemoveItem"
				select method;
		}

		[HarmonyPriority(800)]
		private static void Prefix(Inventory __instance, out IDisposable __state)
		{
			__state = ((__instance == Slots.PlayerInventory) ? AutomaticBatch(__instance) : null);
		}

		[HarmonyFinalizer]
		[HarmonyPriority(0)]
		private static void Finalizer(IDisposable __state)
		{
			__state?.Dispose();
		}
	}

	[HarmonyPatch(typeof(Inventory), "Changed")]
	private static class Inventory_Changed_DebounceMutationBatch
	{
		[HarmonyPriority(800)]
		private static bool Prefix(Inventory __instance, bool success, bool cheatedStateChanged)
		{
			if (__instance == null || __instance.m_temoraryInventory || !batchDepth.ContainsKey(__instance))
			{
				return true;
			}
			__instance.UpdateTotalWeight();
			QueueChanged(__instance, success, cheatedStateChanged);
			return false;
		}
	}

	private static readonly Dictionary<Inventory, int> batchDepth = new Dictionary<Inventory, int>();

	private static readonly Dictionary<Inventory, PendingChange> pendingChanged = new Dictionary<Inventory, PendingChange>();

	private static void QueueChanged(Inventory inventory, bool success, bool cheatedStateChanged)
	{
		pendingChanged.TryGetValue(inventory, out var value);
		bool flag = !success && cheatedStateChanged && !value.HadCheatedItemAtStart && IsLocalPlayerInventory(inventory) && HasCheatedResident(inventory);
		value.HasChanges = true;
		value.Success |= success || flag;
		value.SuccessfulCheatChange |= (success && cheatedStateChanged) || flag;
		pendingChanged[inventory] = value;
	}

	internal static IDisposable Batch(Inventory inventory = null)
	{
		return new ChangeBatch(inventory ?? Slots.PlayerInventory);
	}

	private static IDisposable AutomaticBatch(Inventory inventory)
	{
		ConfigEntry<bool> inventoryChangedBatching = CompatibilityHelper.InventoryChangedBatching;
		IDisposable result;
		if (inventoryChangedBatching == null || inventoryChangedBatching.Value)
		{
			IDisposable disposable = new ChangeBatch(inventory);
			result = disposable;
		}
		else
		{
			IDisposable disposable = NoopChangeBatch.Instance;
			result = disposable;
		}
		return result;
	}

	internal static bool IsPlacementValid(ItemDrop.ItemData item)
	{
		PlacementIssue issue;
		Slots.Slot slot;
		return IsPlacementValid(item, out issue, out slot);
	}

	internal static bool IsPlacementValid(ItemDrop.ItemData item, out PlacementIssue issue, out Slots.Slot slot)
	{
		issue = PlacementIssue.None;
		slot = null;
		Inventory playerInventory = Slots.PlayerInventory;
		if (playerInventory == null)
		{
			issue = PlacementIssue.MissingInventory;
			return false;
		}
		if (playerInventory.m_height != Slots.InventoryHeightFull)
		{
			issue = PlacementIssue.InventoryGeometryMismatch;
			return false;
		}
		if (item == null || !playerInventory.ContainsItem(item))
		{
			issue = PlacementIssue.MissingItem;
			return false;
		}
		int num = 0;
		for (int i = 0; i < playerInventory.m_inventory.Count; i++)
		{
			if (num >= 2)
			{
				break;
			}
			if (playerInventory.m_inventory[i] == item)
			{
				num++;
			}
		}
		if (num != 1)
		{
			issue = PlacementIssue.DuplicateItemReference;
			return false;
		}
		if (item.m_stack < 1)
		{
			issue = PlacementIssue.InvalidStack;
			return false;
		}
		Vector2i gridPos = item.m_gridPos;
		if (!IsInsideFullInventory(gridPos))
		{
			issue = PlacementIssue.OutOfBounds;
			return false;
		}
		if (playerInventory.GetOtherItemAt(gridPos.x, gridPos.y, item) != null)
		{
			issue = PlacementIssue.Overlap;
			return false;
		}
		if (gridPos.y < Slots.InventoryHeightPlayer)
		{
			return true;
		}
		slot = Slots.GetSlotInGrid(gridPos);
		if (slot == null || slot.IsEmptySlot)
		{
			issue = PlacementIssue.OrphanedSlotCell;
			return false;
		}
		if (!slot.IsActive)
		{
			issue = PlacementIssue.InactiveSlot;
			return false;
		}
		if (!slot.ItemFits(item))
		{
			issue = PlacementIssue.InvalidForSlot;
			return false;
		}
		return true;
	}

	internal static bool IsInventoryPlacementValid(out ItemDrop.ItemData invalidItem, out PlacementIssue issue)
	{
		invalidItem = null;
		issue = PlacementIssue.None;
		Inventory playerInventory = Slots.PlayerInventory;
		if (playerInventory == null)
		{
			issue = PlacementIssue.MissingInventory;
			return false;
		}
		if (playerInventory.m_height != Slots.InventoryHeightFull)
		{
			issue = PlacementIssue.InventoryGeometryMismatch;
			return false;
		}
		HashSet<ItemDrop.ItemData> hashSet = new HashSet<ItemDrop.ItemData>(ItemReferenceComparer.Instance);
		HashSet<Vector2i> hashSet2 = new HashSet<Vector2i>();
		foreach (ItemDrop.ItemData item in playerInventory.m_inventory)
		{
			if (item == null)
			{
				issue = PlacementIssue.MissingItem;
				return false;
			}
			invalidItem = item;
			if (!hashSet.Add(item))
			{
				issue = PlacementIssue.DuplicateItemReference;
				return false;
			}
			if (item.m_stack < 1)
			{
				issue = PlacementIssue.InvalidStack;
				return false;
			}
			Vector2i gridPos = item.m_gridPos;
			if (!IsInsideFullInventory(gridPos))
			{
				issue = PlacementIssue.OutOfBounds;
				return false;
			}
			if (!hashSet2.Add(gridPos))
			{
				issue = PlacementIssue.Overlap;
				return false;
			}
			if (gridPos.y >= Slots.InventoryHeightPlayer)
			{
				Slots.Slot slotInGrid = Slots.GetSlotInGrid(gridPos);
				if (slotInGrid == null || slotInGrid.IsEmptySlot)
				{
					issue = PlacementIssue.OrphanedSlotCell;
					return false;
				}
				if (!slotInGrid.IsActive)
				{
					issue = PlacementIssue.InactiveSlot;
					return false;
				}
				if (!slotInGrid.ItemFits(item))
				{
					issue = PlacementIssue.InvalidForSlot;
					return false;
				}
			}
		}
		invalidItem = null;
		issue = PlacementIssue.None;
		return true;
	}

	internal static string DescribePlacementIssue(PlacementIssue issue)
	{
		string result = issue switch
		{
			PlacementIssue.MissingInventory => "player inventory is unavailable",
			PlacementIssue.MissingItem => "item is not in player inventory",
			PlacementIssue.InventoryGeometryMismatch => "player inventory height does not match the current ExtraSlots topology",
			PlacementIssue.InvalidStack => "item has an invalid stack size",
			PlacementIssue.DuplicateItemReference => "the same item instance occurs more than once in player inventory",
			PlacementIssue.OutOfBounds => "item is outside the current inventory geometry",
			PlacementIssue.Overlap => "item overlaps another item",
			PlacementIssue.OrphanedSlotCell => "item is in an orphaned or hidden slot cell",
			PlacementIssue.InactiveSlot => "item is in an inactive slot",
			PlacementIssue.InvalidForSlot => "item does not fit its current slot",
			_ => "placement is valid",
		};
		return result;
	}

	internal static bool RepairStructuralIntegrity()
	{
		Inventory playerInventory = Slots.PlayerInventory;
		if (playerInventory?.m_inventory == null)
		{
			return false;
		}
		bool flag = false;
		HashSet<ItemDrop.ItemData> hashSet = new HashSet<ItemDrop.ItemData>(ItemReferenceComparer.Instance);
		int num = 0;
		while (num < playerInventory.m_inventory.Count)
		{
			ItemDrop.ItemData itemData = playerInventory.m_inventory[num];
			if (itemData == null || !hashSet.Add(itemData))
			{
				if (itemData == null)
				{
					SlotSettings.LogWarning("Player inventory contained a null item entry. Redundant entry was removed.");
				}
				else
				{
					SlotSettings.LogWarning("Player inventory contained duplicate reference to " + (itemData.m_shared?.m_name ?? "<unknown>") + ". Redundant entry was removed without deleting the item.");
				}
				playerInventory.m_inventory.RemoveAt(num);
				flag = true;
			}
			else
			{
				num++;
			}
		}
		if (flag)
		{
			Slots.ClearCachedItems();
			MarkChanged(playerInventory);
		}
		return flag;
	}

	internal static bool EnsureCurrentGeometry()
	{
		Inventory playerInventory = Slots.PlayerInventory;
		if (playerInventory == null)
		{
			return false;
		}
		if (playerInventory.m_height == Slots.InventoryHeightFull)
		{
			return true;
		}
		SlotSettings.LogInfo($"Player inventory height reconciled {playerInventory.m_height} -> {Slots.InventoryHeightFull}");
		playerInventory.m_height = Slots.InventoryHeightFull;
		Slots.ClearCachedItems();
		MarkChanged(playerInventory);
		return true;
	}

	internal static bool InsertExisting(ItemDrop.ItemData item, Vector2i target)
	{
		Inventory playerInventory = Slots.PlayerInventory;
		if (playerInventory == null || playerInventory.m_temoraryInventory || item?.m_shared == null || playerInventory.ContainsItem(item) || !CanOccupySemantically(item, target) || playerInventory.GetItemAt(target.x, target.y) != null)
		{
			return false;
		}
		bool cheatedStateChanged = WouldChangeCheatedState(playerInventory, item);
		item.m_gridPos = target;
		playerInventory.m_inventory.Add(item);
		Slots.ClearCachedItems();
		MarkChanged(playerInventory, success: true, cheatedStateChanged);
		return true;
	}

	internal static bool InsertForReconciliation(ItemDrop.ItemData item, Vector2i temporaryPosition)
	{
		Inventory playerInventory = Slots.PlayerInventory;
		if (playerInventory == null || playerInventory.m_temoraryInventory || item?.m_shared == null || playerInventory.ContainsItem(item))
		{
			return false;
		}
		bool cheatedStateChanged = WouldChangeCheatedState(playerInventory, item);
		item.m_gridPos = temporaryPosition;
		playerInventory.m_inventory.Add(item);
		Slots.ClearCachedItems();
		MarkChanged(playerInventory, success: true, cheatedStateChanged);
		ItemsSlotsValidation.ValidateItems();
		ItemsSlotsValidation.ValidateSlots();
		return true;
	}

	internal static bool Remove(ItemDrop.ItemData item)
	{
		Inventory playerInventory = Slots.PlayerInventory;
		if (playerInventory == null || item == null || !playerInventory.m_inventory.Remove(item))
		{
			return false;
		}
		Slots.ClearCachedItems();
		MarkChanged(playerInventory);
		return true;
	}

	internal static bool Move(ItemDrop.ItemData item, Vector2i target)
	{
		Inventory playerInventory = Slots.PlayerInventory;
		if (playerInventory == null || item == null || !playerInventory.ContainsItem(item))
		{
			return false;
		}
		if (item.m_gridPos == target)
		{
			return CanOccupy(item, target);
		}
		if (!CanOccupy(item, target))
		{
			return false;
		}
		item.m_gridPos = target;
		Slots.ClearCachedItems();
		MarkChanged(playerInventory);
		return true;
	}

	internal static bool MoveForTopology(ItemDrop.ItemData item, Vector2i target)
	{
		Inventory playerInventory = Slots.PlayerInventory;
		if (playerInventory == null || item == null || !playerInventory.ContainsItem(item) || item.m_gridPos == target)
		{
			return false;
		}
		item.m_gridPos = target;
		MarkChanged(playerInventory);
		return true;
	}

	internal static bool MoveToSlot(ItemDrop.ItemData item, Slots.Slot slot)
	{
		return slot != null && Move(item, slot.GridPosition);
	}

	internal static bool Swap(ItemDrop.ItemData first, ItemDrop.ItemData second)
	{
		Inventory playerInventory = Slots.PlayerInventory;
		if (playerInventory == null || first == null || second == null || first == second || !playerInventory.ContainsItem(first) || !playerInventory.ContainsItem(second))
		{
			return false;
		}
		Vector2i gridPos = first.m_gridPos;
		Vector2i gridPos2 = second.m_gridPos;
		if (!CanOccupySemantically(first, gridPos2) || !CanOccupySemantically(second, gridPos))
		{
			return false;
		}
		first.m_gridPos = gridPos2;
		second.m_gridPos = gridPos;
		Slots.ClearCachedItems();
		MarkChanged(playerInventory);
		return true;
	}

	internal static bool RelocateToBestAvailable(ItemDrop.ItemData item, bool deferIfNoSpace = false)
	{
		if (item == null || Slots.PlayerInventory == null || !Slots.PlayerInventory.ContainsItem(item))
		{
			return false;
		}
		Slots.ClearCachedItems();
		if (Slots.TryGetSavedPlayerSlot(item, out var slot) && slot.IsActive && slot.ItemFits(item) && (slot.IsFree || slot.Item == item) && MoveToSlot(item, slot))
		{
			SlotSettings.LogDebug($"Item {item.m_shared.m_name} was relocated to previous slot {slot} {slot.GridPosition}");
			return true;
		}
		Vector2i vector2i = FindEmptyRegularPosition(item);
		if (vector2i.x >= 0 && Move(item, vector2i))
		{
			SlotSettings.LogDebug($"Item {item.m_shared.m_name} was relocated to regular inventory {vector2i}");
			return true;
		}
		if (Slots.TryFindEmptyQuickSlot(out var slot2) && MoveToSlot(item, slot2))
		{
			SlotSettings.LogDebug($"Item {item.m_shared.m_name} was relocated to quick slot {slot2} {slot2.GridPosition}");
			return true;
		}
		if (Slots.TryFindFreeSlotForItem(item, out var slot3) && MoveToSlot(item, slot3))
		{
			SlotSettings.LogDebug($"Item {item.m_shared.m_name} was relocated to slot {slot3} {slot3.GridPosition}");
			return true;
		}
		if (TryMakeFreeSpaceInPlayerInventory(tryFindRegularInventorySlot: false, out var gridPos) && Move(item, gridPos))
		{
			SlotSettings.LogDebug($"Item {item.m_shared.m_name} was relocated to freed regular inventory position {gridPos}");
			return true;
		}
		if (!deferIfNoSpace)
		{
			return false;
		}
		return DeferredInventory.DeferExisting(item, "no valid inventory position remained");
	}

	internal static bool TryInsertDetachedToBestAvailable(ItemDrop.ItemData item, string preferredSlotId, bool preferEquipmentSlot, out ItemDrop.ItemData placedItem, out bool fullyInserted, out bool madeProgress)
	{
		placedItem = null;
		fullyInserted = false;
		madeProgress = false;
		Inventory playerInventory = Slots.PlayerInventory;
		if (playerInventory == null || playerInventory.m_temoraryInventory || item?.m_shared == null || playerInventory.ContainsItem(item) || item.m_stack < 1)
		{
			return false;
		}
		Slots.ClearCachedItems();
		if (!string.IsNullOrEmpty(preferredSlotId))
		{
			Slots.Slot slot = API.FindSlot(preferredSlotId);
			if (slot != null && slot.IsActive && slot.ItemFits(item) && slot.IsFree && InsertExisting(item, slot.GridPosition))
			{
				placedItem = item;
				fullyInserted = true;
				madeProgress = true;
				return true;
			}
		}
		if (preferEquipmentSlot && Slots.TryFindFreeEquipmentSlotForItem(item, out var slot2) && slot2.IsFree && InsertExisting(item, slot2.GridPosition))
		{
			placedItem = item;
			fullyInserted = true;
			madeProgress = true;
			return true;
		}
		int num = 0;
		if (item.m_shared.m_maxStackSize > 1)
		{
			foreach (ItemDrop.ItemData item5 in playerInventory.m_inventory)
			{
				if (item5?.m_shared != null && !(item5.m_shared.m_name != item.m_shared.m_name) && item5.m_quality == item.m_quality && item5.m_worldLevel == item.m_worldLevel)
				{
					num += Math.Max(0, item5.m_shared.m_maxStackSize - item5.m_stack);
					if (num >= item.m_stack)
					{
						break;
					}
				}
			}
		}
		Vector2i target = Slots.emptyPosition;
		if (num < item.m_stack)
		{
			target = FindDirectEmptyDestination(item);
			if (target.x < 0)
			{
				return false;
			}
		}
		if (item.m_shared.m_maxStackSize > 1 && num >= item.m_stack)
		{
			bool cheatedStateChanged = !PlayerProfile.s_bypassCheatChecks && WouldChangeCheatedState(playerInventory, item);
			int stack = item.m_stack;
			ItemDrop.ItemData itemData = null;
			List<(ItemDrop.ItemData, int, bool)> list = new List<(ItemDrop.ItemData, int, bool)>();
			bool flag = false;
			try
			{
				while (item.m_stack > 0)
				{
					ItemDrop.ItemData itemData2 = playerInventory.FindFreeStackItem(item.m_shared.m_name, item.m_quality, (float)item.m_worldLevel);
					if (itemData2?.m_shared == null || itemData2 == item || !playerInventory.ContainsItem(itemData2) || itemData2.m_shared.m_name != item.m_shared.m_name || itemData2.m_quality != item.m_quality || itemData2.m_worldLevel != item.m_worldLevel)
					{
						break;
					}
					int num2 = itemData2.m_shared.m_maxStackSize - itemData2.m_stack;
					if (num2 <= 0)
					{
						break;
					}
					list.Add((itemData2, itemData2.m_stack, itemData2.m_cheated));
					if (item.m_cheated && !PlayerProfile.s_bypassCheatChecks)
					{
						itemData2.m_cheated = true;
					}
					int num3 = Math.Min(num2, item.m_stack);
					itemData2.m_stack += num3;
					item.m_stack -= num3;
					if (itemData != null)
					{
						Player currentPlayer = Slots.CurrentPlayer;
						if ((object)currentPlayer == null || !currentPlayer.IsItemEquiped(itemData2))
						{
							continue;
						}
					}
					itemData = itemData2;
				}
				flag = item.m_stack <= 0;
			}
			finally
			{
				if (!flag)
				{
					foreach (var item6 in list)
					{
						ItemDrop.ItemData item2 = item6.Item1;
						int item3 = item6.Item2;
						bool item4 = item6.Item3;
						item2.m_stack = item3;
						item2.m_cheated = item4;
					}
					item.m_stack = stack;
				}
			}
			if (flag)
			{
				placedItem = itemData;
				MarkChanged(playerInventory, success: true, cheatedStateChanged);
				fullyInserted = true;
				madeProgress = true;
				return true;
			}
			target = FindDirectEmptyDestination(item);
			if (target.x < 0)
			{
				return false;
			}
		}
		if (target.x >= 0 && InsertExisting(item, target))
		{
			placedItem = item;
			fullyInserted = true;
			madeProgress = true;
			return true;
		}
		return false;
	}

	internal static bool TryMakeFreeSpaceInPlayerInventory(bool tryFindRegularInventorySlot, out Vector2i gridPos)
	{
		gridPos = Slots.emptyPosition;
		Inventory playerInventory = Slots.PlayerInventory;
		if (playerInventory == null)
		{
			return false;
		}
		if (tryFindRegularInventorySlot)
		{
			for (int num = 0; num < Slots.InventoryHeightPlayer; num++)
			{
				for (int num2 = 0; num2 < Slots.InventoryWidth; num2++)
				{
					if (playerInventory.GetItemAt(num2, num) == null)
					{
						gridPos = new Vector2i(num2, num);
						return true;
					}
				}
			}
		}
		List<ItemDrop.ItemData> list = (from item in playerInventory.GetAllItemsInGridOrder()
			where item != null && item.m_gridPos.y >= 0 && item.m_gridPos.y < Slots.InventoryHeightPlayer
			orderby item.m_gridPos.y descending, item.m_gridPos.x descending
			select item).ToList();
		Slots.ClearCachedItems();
		foreach (ItemDrop.ItemData item in list)
		{
			Vector2i gridPos2 = item.m_gridPos;
			if (Slots.TryFindFreeEquipmentSlotForItem(item, out var slot) && MoveToSlot(item, slot))
			{
				SlotSettings.LogDebug(string.Format("To create free space {0} was moved from {1} to equipment slot {2} {3}", new object[4]
				{
					item.m_shared.m_name,
					gridPos2,
					slot,
					slot.GridPosition
				}));
				gridPos = gridPos2;
				return true;
			}
			if (Slots.TryFindFreeSlotForItem(item, out var slot2) && MoveToSlot(item, slot2))
			{
				SlotSettings.LogDebug(string.Format("To create free space {0} was moved from {1} to slot {2} {3}", new object[4]
				{
					item.m_shared.m_name,
					gridPos2,
					slot2,
					slot2.GridPosition
				}));
				gridPos = gridPos2;
				return true;
			}
		}
		return false;
	}

	internal static void ReconcileLoadedTopology()
	{
		Inventory playerInventory = Slots.PlayerInventory;
		if (playerInventory?.m_inventory == null)
		{
			return;
		}
		using (Batch(playerInventory))
		{
			EnsureCurrentGeometry();
			RepairStructuralIntegrity();
			Slots.ClearCachedItems();
			List<ItemDrop.ItemData> list = playerInventory.m_inventory.Where((ItemDrop.ItemData item) => item != null).ToList();
			foreach (ItemDrop.ItemData item in list)
			{
				if (!Slots.TryGetSavedPlayerSlot(item, out var slot))
				{
					continue;
				}
				if (slot == null || !slot.IsActive || !slot.ItemFits(item))
				{
					RelocateToBestAvailable(item);
					continue;
				}
				ItemDrop.ItemData itemAt = playerInventory.GetItemAt(slot.GridPosition.x, slot.GridPosition.y);
				if (itemAt != null && itemAt != item && (!Slots.TryGetSavedPlayerSlot(itemAt, out var slot2) || slot2 != slot))
				{
					RelocateToBestAvailable(itemAt);
				}
				if (!MoveToSlot(item, slot))
				{
					RelocateToBestAvailable(item);
				}
			}
			Slots.ClearCachedItems();
			foreach (ItemDrop.ItemData item2 in list)
			{
				if (item2 != null && playerInventory.ContainsItem(item2) && item2.m_gridPos.y >= Slots.InventoryHeightPlayer && !Slots.TryGetSavedPlayerSlot(item2, out var _))
				{
					RelocateToBestAvailable(item2);
				}
			}
			Slots.ClearCachedItems();
			ItemsSlotsValidation.ValidateItems();
			ItemsSlotsValidation.ValidateSlots();
		}
	}

	internal static bool CanFitItems(IEnumerable<ItemDrop.ItemData> incomingItems)
	{
		return CanFitItems(incomingItems, out _, out _);
	}

	internal static bool CanFitItems(IEnumerable<ItemDrop.ItemData> incomingItems,
		out List<SimulatedEquipmentPlacement> equipmentPlacements, out float coinDiscount)
	{
		coinDiscount = 0f;
		equipmentPlacements = new List<SimulatedEquipmentPlacement>();
		Inventory playerInventory = Slots.PlayerInventory;
		if (playerInventory == null || playerInventory.m_temoraryInventory || incomingItems == null || playerInventory.m_inventory.Any((ItemDrop.ItemData item) => item?.m_shared == null))
		{
			return false;
		}
		if (!IsInventoryPlacementValid(out var _, out var _))
		{
			return false;
		}
		List<ItemDrop.ItemData> list = incomingItems.ToList();
		if (list.Any((ItemDrop.ItemData item) => item?.m_shared == null || item.m_stack < 1))
		{
			return false;
		}
		if (list.Count == 0)
		{
			return true;
		}
		VirtualMoveAllState virtualMoveAllState = new VirtualMoveAllState(playerInventory);
		if (!virtualMoveAllState.IsValid || !virtualMoveAllState.CanTransfer(list))
		{
			return false;
		}
		VirtualInventoryState virtualInventoryState = new VirtualInventoryState(virtualMoveAllState.Snapshot());
		if (!virtualInventoryState.IsValid || !virtualInventoryState.CanSettle())
		{
			return false;
		}
		HashSet<ItemDrop.ItemData> incoming = new HashSet<ItemDrop.ItemData>(list, ItemReferenceComparer.Instance);
		equipmentPlacements = virtualInventoryState.GetEquipmentPlacements(incoming);
		coinDiscount = virtualInventoryState.AddedCoinWeight(playerInventory);
		return true;
	}

	private static bool IsLocalPlayerInventory(Inventory inventory)
	{
		return Player.m_localPlayerExists && Player.m_localPlayer != null && inventory == Player.m_localPlayer.GetInventory();
	}

	private static bool HasCheatedResident(Inventory inventory)
	{
		foreach (ItemDrop.ItemData item in inventory.m_inventory)
		{
			if (item != null && item.m_cheated)
			{
				return true;
			}
		}
		return false;
	}

	private static bool WouldChangeCheatedState(Inventory inventory, ItemDrop.ItemData item)
	{
		return IsLocalPlayerInventory(inventory) && item.m_cheated && !Achievements.IsCheatedAtAll();
	}

	internal static void MarkChanged(Inventory inventory, bool success = false, bool cheatedStateChanged = false)
	{
		if (inventory != null)
		{
			if (batchDepth.ContainsKey(inventory))
			{
				QueueChanged(inventory, success, cheatedStateChanged);
			}
			else
			{
				inventory.Changed(success, cheatedStateChanged);
			}
		}
	}

	private static Vector2i FindDirectEmptyDestination(ItemDrop.ItemData item)
	{
		Vector2i result = FindEmptyRegularPosition(item);
		if (result.x < 0 && Slots.TryFindEmptyQuickSlot(out var slot) && slot.ItemFits(item))
		{
			result = slot.GridPosition;
		}
		if (result.x < 0 && Slots.TryFindFreeSlotForItem(item, out var slot2))
		{
			result = slot2.GridPosition;
		}
		return result;
	}

	private static Vector2i FindEmptyRegularPosition(ItemDrop.ItemData item)
	{
		Inventory playerInventory = Slots.PlayerInventory;
		if (playerInventory == null)
		{
			return Slots.emptyPosition;
		}
		if (item == null || playerInventory.TopFirst(item))
		{
			for (int i = 0; i < Slots.InventoryHeightPlayer; i++)
			{
				for (int j = 0; j < Slots.InventoryWidth; j++)
				{
					if (playerInventory.GetItemAt(j, i) == null)
					{
						return new Vector2i(j, i);
					}
				}
			}
		}
		else
		{
			for (int num = Slots.InventoryHeightPlayer - 1; num >= 0; num--)
			{
				for (int k = 0; k < Slots.InventoryWidth; k++)
				{
					if (playerInventory.GetItemAt(k, num) == null)
					{
						return new Vector2i(k, num);
					}
				}
			}
		}
		return Slots.emptyPosition;
	}

	private static bool CanOccupy(ItemDrop.ItemData item, Vector2i target)
	{
		Inventory playerInventory = Slots.PlayerInventory;
		return playerInventory != null && CanOccupySemantically(item, target) && playerInventory.GetOtherItemAt(target.x, target.y, item) == null;
	}

	private static bool CanOccupySemantically(ItemDrop.ItemData item, Vector2i target)
	{
		if (item?.m_shared == null || !IsInsideFullInventory(target))
		{
			return false;
		}
		if (target.y < Slots.InventoryHeightPlayer)
		{
			return true;
		}
		Slots.Slot slotInGrid = Slots.GetSlotInGrid(target);
		return slotInGrid != null && !slotInGrid.IsEmptySlot && slotInGrid.IsActive && slotInGrid.ItemFits(item);
	}

	private static bool IsInsideFullInventory(Vector2i pos)
	{
		return pos.x >= 0 && pos.x < Slots.InventoryWidth && pos.y >= 0 && pos.y < Slots.InventoryHeightFull;
	}
}
