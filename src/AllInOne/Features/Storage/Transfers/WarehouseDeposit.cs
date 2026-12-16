using System;
using System.Collections.Generic;
using AllInOne.MultiUser;
using Item = ItemDrop.ItemData;

namespace AllInOne.Storage;

// A unified grid cell is a projection, not a swap destination. Reserve the
// matching space across all boxes before assigning overflow to one free cell.
internal static class WarehouseDeposit
{
	internal static List<(Container Box, int Amount)> Plan(IEnumerable<Container> boxes, Item item, int amount)
	{
		var result = new List<(Container Box, int Amount)>();
		if (item == null || amount <= 0 || amount > item.m_stack) return result;
		int remaining = Math.Min(amount, item.m_shared.m_maxStackSize);
		Container free = null;
		int freeIndex = -1;
		foreach (var box in boxes)
		{
			if (!FoodBarrelRules.Allows(box.m_name, item)) continue;
			var inventory = box.GetInventory();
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
			if (!free && inventory.m_inventory.Count < inventory.GetWidth() * inventory.GetHeight() &&
				inventory.FindEmptySlot(inventory.TopFirst(item)).x >= 0)
			{
				free = box;
				if (before != remaining) freeIndex = result.Count - 1;
			}
			if (free && item.m_shared.m_maxStackSize == 1) break;
		}
		// One checked Any-slot order per physical box. The owner rechecks
		// capacity and inserts into compatible stacks before using an empty cell.
		if (freeIndex >= 0) result[freeIndex] = (free, result[freeIndex].Amount + remaining);
		else if (free) result.Add((free, remaining));
		return result;
	}
}
