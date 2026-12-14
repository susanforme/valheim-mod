using System;
using System.Collections.Generic;
using AllInOne.MultiUser;
using Item = ItemDrop.ItemData;

namespace AllInOne.Storage;

// Index the destination once. Reserve disjoint destinations even for
// withdrawals from different boxes whose replies can arrive in any order.
internal sealed class DropSlots
{
	private readonly Queue<Vector2i> empty = new();
	private readonly Dictionary<UnityEngine.GameObject, List<Item>> partial = new();
	private readonly bool rearrange;
	private bool preferStart;

	internal DropSlots(Inventory target, Vector2i start, bool rearrange, Func<Vector2i, Item, bool> protect = null)
	{
		this.rearrange = rearrange;
		int width = target.GetWidth(), size = width * target.GetHeight();
		var occupied = new Item[size];
		foreach (var item in target.GetAllItems())
			if (ChestOrder.Valid(target, item.m_gridPos)) occupied[item.m_gridPos.y * width + item.m_gridPos.x] = item;
		int offset = start == ChestOrder.Any ? 0 : start.y * width + start.x;
		for (int j = 0; j < size; j++)
		{
			int i = (offset + j) % size;
			var slot = new Vector2i(i % width, i / width);
			var item = occupied[i];
			if (protect != null && protect(slot, item)) continue;
			if (item == null)
			{
				empty.Enqueue(slot);
				if (j == 0 && start != ChestOrder.Any) preferStart = true;
			}
			else if (!rearrange && item.m_dropPrefab && !item.m_equipped && !item.m_shared.m_questItem &&
				item.m_stack < item.m_shared.m_maxStackSize)
			{
				var key = item.m_dropPrefab;
				if (!partial.TryGetValue(key, out var candidates)) partial.Add(key, candidates = new());
				candidates.Add(item);
			}
		}
	}

	internal bool Reserve(Item item, out Vector2i slot, out int amount)
	{
		amount = Math.Min(item.m_stack, item.m_shared.m_maxStackSize);
		slot = ChestOrder.Any;
		if (amount <= 0 || rearrange && amount < item.m_stack) return false;
		if (!preferStart && partial.TryGetValue(item.m_dropPrefab, out var candidates))
		{
			for (int i = 0; i < candidates.Count; i++)
			{
				var other = candidates[i];
				int space = other.m_shared.m_maxStackSize - other.m_stack;
				if (space < amount && empty.Count > 0 || !ChestOrder.Stackable(item, other)) continue;
				slot = other.m_gridPos;
				amount = Math.Min(space, amount);
				candidates.RemoveAt(i);
				return true;
			}
		}
		if (empty.Count == 0) return false;
		preferStart = false;
		slot = empty.Dequeue();
		return true;
	}
}
