using System;
using System.Collections.Generic;
using AllInOne.MultiUser;
using Item = ItemDrop.ItemData;

namespace AllInOne.Storage;

internal static class WarehouseDeposit
{
	// Keep spare gear even when it is unequipped and in an ordinary bag cell.
	// A deliberate drag or selection is still allowed to store it.
	internal static bool CanBulkStore(Item item) => item?.m_shared != null && !item.m_equipped &&
		!item.m_shared.m_questItem && !item.IsEquipable();

	// Reserve matching space across all boxes before assigning overflow to a free cell.
	internal static List<(Container Box, int Amount)> Plan(IEnumerable<Container> boxes, Item item, int amount)
	{
		return Plan(boxes, item, amount, static box => box.GetInventory());
	}

	internal static List<(T Box, int Amount)> Plan<T>(IEnumerable<T> boxes, Item item, int amount, Func<T, Inventory> read) where T : class
	{
		var result = new List<(T Box, int Amount)>();
		if (item == null || amount <= 0 || amount > item.m_stack) return result;
		int remaining = Math.Min(amount, item.m_shared.m_maxStackSize);
		T free = null;
		int freeIndex = -1;
		foreach (var box in boxes)
		{
			var inventory = read(box);
			if (!FoodBarrelRules.Allows(box is Container live ? live.m_name : inventory.GetName(), item)) continue;
			int before = remaining;
			foreach (var other in inventory.GetAllItems())
			{
				int space = other.m_shared.m_maxStackSize - other.m_stack;
				if (space <= 0 || !ChestOrder.Stackable(other, item)) continue;
				remaining -= Math.Min(space, remaining);
				if (remaining == 0) break;
			}
			if (before != remaining) result.Add((box, before - remaining));
			if (remaining == 0) return result;
			if (free == null && inventory.m_inventory.Count < inventory.GetWidth() * inventory.GetHeight() &&
				inventory.FindEmptySlot(inventory.TopFirst(item)).x >= 0)
			{
				free = box;
				if (before != remaining) freeIndex = result.Count - 1;
			}
			if (free != null && item.m_shared.m_maxStackSize == 1) break;
		}
		// One checked Any-slot order per physical box. The owner rechecks
		// capacity and inserts into compatible stacks before using an empty cell.
		if (freeIndex >= 0) result[freeIndex] = (free, result[freeIndex].Amount + remaining);
		else if (free != null) result.Add((free, remaining));
		return result;
	}
}
