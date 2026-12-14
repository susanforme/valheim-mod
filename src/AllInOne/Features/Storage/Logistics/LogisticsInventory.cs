using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using AllInOne.MultiUser;
using Item = ItemDrop.ItemData;

namespace AllInOne.Logistics;

internal static class LogisticsInventory
{
	private sealed class Update
	{
		internal LogisticsWorld.Box Box;
		internal Inventory Copy;
		internal Vector2i Capacity;
		internal byte[] Packed;
	}

	internal static int Commit(LogisticsAuthority.Operation operation, LogisticsWorld.Box source, ZDO drop,
		IEnumerable<LogisticsWorld.Box> boxes, Vector2i slot, Item expected, int amount,
		Vector2i? destination = null, Item other = null)
	{
		var targets = boxes.Select(Project).ToArray();
		if (targets.Any(target => target == null)) return -1;
		Update origin = source == null ? null : operation == LogisticsAuthority.Operation.Gather
			? targets.FirstOrDefault(target => target.Box.Record == source.Record) : Project(source);
		if (drop == null && origin == null &&
			operation is not (LogisticsAuthority.Operation.SortAll or LogisticsAuthority.Operation.Tidy)) return -1;
		var changed = new HashSet<Update>();
		int moved;
		Item ground = null;
		switch (operation)
		{
			case LogisticsAuthority.Operation.Move:
				var item = ChestOrder.At(origin.Copy, slot);
				if (targets.Length != 1 || origin.Box.Record == targets[0].Box.Record ||
					!ChestOrder.Equal(item, expected) || item == null || item.m_shared.m_questItem ||
					item.m_equipped || amount <= 0 || amount > item.m_stack) return -1;
				if (destination is Vector2i to)
					moved = Drop(origin, item, amount, targets[0], to, other, changed);
				else
				{
					moved = Transfer(item, amount, targets[0], changed);
					if (moved > 0) Decrease(origin.Copy, item, moved, changed, origin);
				}
				break;
			case LogisticsAuthority.Operation.Unload:
				moved = Unload(origin, targets, changed);
				break;
			case LogisticsAuthority.Operation.Gather:
				var selected = ChestOrder.At(origin.Copy, slot);
				if (selected == null || !ChestOrder.Equal(selected, expected) || selected.m_shared.m_questItem ||
					selected.m_equipped || !Inside(slot, origin.Capacity)) return -1;
				moved = Consolidate(targets, changed, selected.m_dropPrefab);
				break;
			case LogisticsAuthority.Operation.Sort:
				moved = Sort(origin);
				if (moved > 0) changed.Add(origin);
				break;
			case LogisticsAuthority.Operation.Tidy:
			case LogisticsAuthority.Operation.SortAll:
				moved = 0;
				foreach (var target in targets)
				{
					int count = Sort(target);
					if (count < 0) return -1;
					if (count > 0) changed.Add(target);
					moved += count;
				}
				if (operation == LogisticsAuthority.Operation.Tidy)
				{
					// Regular sorting first frees slots when stack merging is enabled.
					// A transfer can free a slot needed by an earlier kind.
					var rearranged = new HashSet<Update>();
					for (int pass = 0; pass < 10; ++pass)
					{
						int count = Consolidate(targets, rearranged, null);
						if (count == 0) break;
						moved += count;
					}
					foreach (var target in rearranged) Sort(target);
					changed.UnionWith(rearranged);
				}
				break;
			case LogisticsAuthority.Operation.Ground:
				if (!drop.IsOwner()) return -1;
				ground = LogisticsWorld.GroundItem(drop);
				if (!LogisticsModule.AllowGround(ground) || LogisticsModule.GroundExistingOnly &&
					!HasMatchingStack(targets[0].Copy, ground)) return 0;
				moved = Transfer(ground, ground.m_stack, targets[0], changed);
				break;
			default:
				return -1;
		}
		if (moved <= 0) return moved;

		foreach (var part in changed)
		{
			if (!part.Box.Record.IsOwner()) return -1;
			var packet = new ZPackage();
			part.Copy.Save(packet);
			part.Packed = packet.GetArray();
		}
		byte[] remainder = null;
		if (drop != null)
		{
			if (!drop.IsOwner()) return -1;
			ground.m_stack -= moved;
			var packet = new ZPackage();
			packet.Write((byte)Version.Item.ChunksNCheats);
			ground.Save(packet);
			remainder = packet.GetArray();
		}
		// All editable objects now belong to the server. Publish the prepared
		// states before invoking any local inventory callbacks.
		foreach (var part in changed)
		{
			part.Box.Record.Set(ZDOVars.s_items, part.Packed);
			part.Box.Changed = true;
		}
		if (drop != null)
		{
			var live = LogisticsWorld.LiveDrop(drop);
			// Headless destruction is queued by the game. Persist the drained
			// stack now so a later scan cannot collect it a second time.
			drop.Set(ZDOVars.s_itemData, remainder);
			if (ground.m_stack > 0) { if (live) live.Load(); }
			else if (live) live.m_nview.Destroy();
			else ZDOMan.instance.DestroyZDO(drop);
		}
		foreach (var part in changed) LogisticsWorld.UpdateLive(part.Box, part.Copy);
		foreach (var part in changed) LogisticsWorld.NotifyInventory(part.Box);
		return moved;
	}

	private static Update Project(LogisticsWorld.Box box)
	{
		if (box == null || !box.Record.IsOwner() || !box.Idle) return null;
		var copy = LogisticsWorld.ReadInventory(box, out var capacity);
		return copy == null ? null : new Update { Box = box, Copy = copy, Capacity = capacity };
	}

	// Gather pins the chosen chest first. Tidy only moves between chests that
	// already contain the prefab, preferring the largest holding, then nearest.
	// Never move one stack back out of a destination on the same pass.
	private static int Consolidate(Update[] boxes, HashSet<Update> changed, GameObject selected)
	{
		var kinds = boxes.SelectMany(box => box.Copy.GetAllItems()
				.Where(item => (!selected || item.m_dropPrefab == selected) && !item.m_shared.m_questItem &&
					!item.m_equipped && Inside(item.m_gridPos, box.Capacity))
				.Select(item => (box, item)))
			.GroupBy(entry => entry.item.m_dropPrefab)
			.OrderBy(group => group.Key.name, StringComparer.Ordinal).ToArray();
		int moved = 0;
		foreach (var kind in kinds)
		{
			var holders = kind.GroupBy(entry => entry.box)
				.OrderByDescending(group => group.Sum(entry => (long)entry.item.m_stack)).ToList();
			if (selected)
			{
				var first = boxes[0];
				holders.RemoveAll(group => group.Key == first);
				// The user may choose a chest which does not have this kind yet.
				for (int j = holders.Count - 1; j >= 0; --j)
					foreach (var entry in holders[j]) MoveTo(entry.box, entry.item, first);
			}
			for (int i = 0; i + 1 < holders.Count; ++i)
				for (int j = holders.Count - 1; j > i; --j)
					foreach (var entry in holders[j]) MoveTo(entry.box, entry.item, holders[i].Key);
		}
		return moved;

		void MoveTo(Update from, Item item, Update to)
		{
			if (item.m_stack <= 0) return;
			int count = Transfer(item, item.m_stack, to, changed);
			if (count == 0) return;
			Decrease(from.Copy, item, count, changed, from);
			moved += count;
		}
	}

	private static int Unload(Update origin, Update[] targets, HashSet<Update> changed)
	{
		int total = 0;
		foreach (var item in origin.Copy.GetAllItems().ToArray())
		{
			if (item.m_shared.m_questItem) continue;
			// An idle cart is an explicit ship unloader. For each destination
			// type prefer matching stacks, then the nearest available space.
			foreach (var target in targets.OrderByDescending(target => target.Box.Cargo)
				.ThenByDescending(target => HasMatchingStack(target.Copy, item)))
			{
				int count = Transfer(item, item.m_stack, target, changed);
				if (count == 0) continue;
				Decrease(origin.Copy, item, count, changed, origin);
				total += count;
				if (item.m_stack == 0) break;
			}
		}
		return total;
	}

	internal static bool HasMatchingStack(Inventory inventory, Item item) =>
		inventory.GetAllItems().Any(candidate => candidate.m_dropPrefab == item.m_dropPrefab);

	internal static bool CanCollect(LogisticsWorld.Box box, Item item)
	{
		if (box == null || item == null) return false;
		var copy = LogisticsWorld.ReadInventory(box, out var capacity);
		if (copy == null || LogisticsModule.GroundExistingOnly && !HasMatchingStack(copy, item)) return false;
		var target = new Update { Box = box, Copy = copy, Capacity = capacity };
		return Transfer(item, 1, target, new HashSet<Update>()) == 1;
	}

	// Natural drops have never been picked up. That flag is not an item variant
	// and must not prevent filling the last partial stack in a full chest.
	internal static bool StackCompatible(Item a, Item b) => ChestOrder.Stackable(a, b);

	private static bool Accepts(Update box, Item item) => DrawerRules.Accepts(box.Box.Live, item) &&
		(box.Box.Prefab.m_name != "piece_chest_drawer" ||
			box.Copy.GetAllItems().All(candidate => candidate.m_dropPrefab == item.m_dropPrefab));

	// Both projections belong to this transaction. Never debit the source if
	// the destination was changed, and never put an item into a surplus row.
	private static int Drop(Update origin, Item item, int amount, Update target, Vector2i to, Item expected,
		HashSet<Update> changed)
	{
		if (!Inside(to, target.Capacity) || !Accepts(target, item)) return -1;
		var other = ChestOrder.At(target.Copy, to);
		if (!ChestOrder.Equal(other, expected) || other != null && (other.m_shared.m_questItem || other.m_equipped))
			return -1;
		if (other != null && !StackCompatible(item, other))
		{
			if (amount != item.m_stack || amount > item.m_shared.m_maxStackSize ||
				other.m_stack > other.m_shared.m_maxStackSize || !Inside(item.m_gridPos, origin.Capacity) ||
				!Accepts(origin, other)) return -1;
			origin.Copy.m_inventory[origin.Copy.m_inventory.IndexOf(item)] = other;
			target.Copy.m_inventory[target.Copy.m_inventory.IndexOf(other)] = item;
			other.m_gridPos = item.m_gridPos;
			item.m_gridPos = to;
			changed.Add(origin);
		}
		else
		{
			amount = Math.Min(amount, item.m_shared.m_maxStackSize - (other?.m_stack ?? 0));
			if (amount <= 0) return 0;
			if (other != null) other.m_stack += amount;
			else
			{
				var part = ChestOrder.Portion(item, amount);
				part.m_gridPos = to;
				target.Copy.m_inventory.Add(part);
			}
			Decrease(origin.Copy, item, amount, changed, origin);
		}
		changed.Add(target);
		return amount;
	}

	private static int Transfer(Item item, int amount, Update destination, HashSet<Update> changed)
	{
		if (amount < 1 || item.m_shared.m_maxStackSize < 1 || !Accepts(destination, item)) return 0;
		var inventory = destination.Copy;
		int remaining = Math.Min(amount, item.m_stack);
		int requested = remaining;
		foreach (var stack in inventory.GetAllItems())
		{
			if (remaining == 0) break;
			if (!Inside(stack.m_gridPos, destination.Capacity) || !StackCompatible(stack, item)) continue;
			int delta = Math.Min(remaining, Math.Max(0, stack.m_shared.m_maxStackSize - stack.m_stack));
			stack.m_stack += delta;
			remaining -= delta;
		}
		while (remaining > 0)
		{
			var slot = FreeSlot(inventory, destination.Capacity, inventory.TopFirst(item));
			if (slot.x < 0) break;
			int delta = Math.Min(remaining, item.m_shared.m_maxStackSize);
			var part = ChestOrder.Portion(item, delta);
			part.m_gridPos = slot;
			inventory.m_inventory.Add(part);
			remaining -= delta;
		}
		if (remaining != requested) changed.Add(destination);
		return requested - remaining;
	}

	private static void Decrease(Inventory inventory, Item item, int count, HashSet<Update> changed, Update origin)
	{
		item.m_stack -= count;
		if (item.m_stack == 0) inventory.m_inventory.Remove(item);
		changed.Add(origin);
	}

	private static bool Inside(Vector2i position, Vector2i capacity) =>
		position.x >= 0 && position.y >= 0 && position.x < capacity.x && position.y < capacity.y;

	private static Vector2i FreeSlot(Inventory inventory, Vector2i capacity, bool topFirst)
	{
		for (int dy = 0; dy < capacity.y; ++dy)
		{
			int y = topFirst ? dy : capacity.y - dy - 1;
			for (int x = 0; x < capacity.x; ++x)
				if (inventory.GetItemAt(x, y) == null) return new Vector2i(x, y);
		}
		return ChestOrder.Any;
	}

	private static int Sort(Update target)
	{
		// Sort the usable rectangle with the regular chest rules. Saved surplus
		// rows remain in the snapshot, outside both sorting and stack merging.
		var copy = target.Copy;
		var sortable = new Inventory(copy.GetName(), null, target.Capacity.x, target.Capacity.y);
		var overflow = new List<Item>();
		foreach (var item in copy.GetAllItems())
		{
			if (Inside(item.m_gridPos, target.Capacity)) sortable.m_inventory.Add(item);
			else overflow.Add(item);
		}
		var before = sortable.GetAllItems().Select(item => (item, item.m_gridPos, item.m_stack)).ToArray();
		AllInOne.Storage.SortModule.SortInternal(sortable);
		int moved = before.Count(old => old.item.m_gridPos != old.m_gridPos || old.item.m_stack != old.m_stack);
		copy.m_inventory.Clear();
		copy.m_inventory.AddRange(sortable.GetAllItems());
		copy.m_inventory.AddRange(overflow);
		return moved;
	}
}
