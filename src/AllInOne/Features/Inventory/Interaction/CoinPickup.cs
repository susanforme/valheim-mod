using System;
using System.Collections.Generic;
using AdventureBackpacks.Assets;
using AdventureBackpacks.Extensions;
using AllInOne.InventoryFeatures.Storage;
using ExtraSlots;

namespace AllInOne.InventoryFeatures;

using Item = ItemDrop.ItemData;

// The pickup loop asks for capacity and weight before Humanoid.Pickup takes
// ownership. Re-read live cells when it actually adds the item.
internal static class CoinPickup
{
	internal static int Space(Inventory inventory, Item item)
	{
		if (item?.m_shared?.m_name != "$item_coins" || item.m_stack <= 0 || !Settings.Ready ||
			inventory == null || inventory != Player.m_localPlayer?.GetInventory() ||
			Slots.CoinSlot is not { } slot || !slot.ItemFits(item)) return 0;
		var pos = slot.GridPosition;
		if (pos.x < 0 || pos.y < 0 || pos.x >= inventory.GetWidth() || pos.y >= inventory.GetHeight()) return 0;
		var current = inventory.GetItemAt(pos.x, pos.y);
		if (current == null)
			return InventoryInteraction.Player_AutoPickup_PreventAutoPickupInExtraSlots.preventAddItem ||
				SlotLock.IsLocked(pos) ? 0 : item.m_shared.m_maxStackSize;
		return slot.ItemFits(current) && Compatible(current, item) ? current.m_shared.m_maxStackSize - current.m_stack : 0;
	}

	private static bool Compatible(Item stack, Item item) => stack.m_shared.m_name == item.m_shared.m_name &&
		stack.m_quality == item.m_quality && stack.m_worldLevel == item.m_worldLevel;

	internal readonly record struct Part(Inventory Inventory, Vector2i Cell, int Count);

	private static int FillStacks(Inventory inventory, Item item, List<Part> parts, int left,
		bool inBag, ref float weight)
	{
		foreach (var stack in inventory.GetAllItems())
		{
			if ((!inBag && stack.m_gridPos == Slots.CoinSlot.GridPosition) || !Compatible(stack, item)) continue;
			int count = Math.Min(left, stack.m_shared.m_maxStackSize - stack.m_stack);
			if (count <= 0) continue;
			parts?.Add(new Part(inventory, stack.m_gridPos, count));
			weight += (stack.GetWeight(stack.m_stack + count) - stack.GetWeight()) * (inBag ? 1f : AutomaticPickup.Factor(stack));
			left -= count;
			if (left == 0) break;
		}
		return left;
	}

	// A null output is the allocation-free player inventory weight query.
	internal static bool Plan(Inventory inventory, Item item, List<Part> parts, out float weight)
	{
		weight = 0;
		int first = Math.Min(item.m_stack, Space(inventory, item));
		if (first <= 0) return false;
		parts?.Add(new Part(inventory, Slots.CoinSlot.GridPosition, first));
		if (first == item.m_stack) return true;
		int left = FillStacks(inventory, item, parts, item.m_stack - first, false, ref weight);
		if (left == 0) return true;
		if (left > item.m_shared.m_maxStackSize) return false;
		var cell = AutomaticPickup.FindSlot(inventory);
		if (cell.x >= 0)
		{
			parts?.Add(new Part(inventory, cell, left));
			weight += item.GetWeight(left) * (LightenedSlots.IsRowAffected(cell.y) ? LightenedSlots.WeightFactor : 1f);
			return true;
		}

		var player = Player.m_localPlayer;
		if (StoreToBackpack.ShouldStoreToBackpack(player, item, out var bag))
		{
			var equipped = player.GetEquippedBackpack()?.Item;
			if (equipped == null || !equipped.TryGetBackpackItem(out var definition)) return false;
			int before = parts?.Count ?? 0;
			float bagWeight = 0;
			int remainder = FillStacks(bag, item, parts, left, true, ref bagWeight);
			if (remainder > 0) cell = bag.FindEmptySlot(bag.TopFirst(item));
			if (remainder == 0 || cell.x >= 0)
			{
				if (remainder > 0)
				{
					parts?.Add(new Part(bag, cell, remainder));
					bagWeight += item.GetWeight(remainder);
				}
				weight += bagWeight * definition.WeightMultiplier.Value * AutomaticPickup.Factor(equipped);
				return true;
			}
			parts?.RemoveRange(before, parts.Count - before);
		}
		if (InventoryInteraction.Player_AutoPickup_PreventAutoPickupInExtraSlots.preventAddItem ||
			!Slots.TryFindEmptyQuickSlot(out var fallback) && !Slots.TryFindFreeSlotForItem(item, out fallback) ||
			fallback.IsCoinSlot || !fallback.ItemFits(item)) return false;
		parts?.Add(new Part(inventory, fallback.GridPosition, left));
		weight += item.GetWeight(left) * SlotWeight.Factor(fallback, item);
		return true;
	}

	internal static bool Collect(Inventory inventory, Item item)
	{
		var parts = new List<Part>(3);
		if (!Plan(inventory, item, parts, out float weight) ||
			AutomaticPickup.Current.Item == item && weight > AutomaticPickup.Current.Weight) return false;
		using var batch = PlayerInventoryOperations.Batch(inventory);
		var last = parts[parts.Count - 1].Inventory;
		using var bagBatch = last != inventory ? PlayerInventoryOperations.Batch(last) : null;
		var undo = new List<(Part Part, Item Stack, int Count, bool Cheated, Dictionary<string, string> Data)>(parts.Count);
		bool done = false;
		try
		{
			foreach (var part in parts)
			{
				// Preserve the ground stack until the entire pickup succeeds.
				var portion = item.Clone();
				portion.m_stack = part.Count;
				var pos = part.Cell;
				var previous = part.Inventory.GetItemAt(pos.x, pos.y);
				undo.Add((part, previous, previous?.m_stack ?? 0, previous?.m_cheated ?? false,
					previous?.m_customData == null ? null : new Dictionary<string, string>(previous.m_customData)));
				if (!part.Inventory.AddItem(portion, part.Count, pos.x, pos.y)) return false;
			}
			done = true;
			return true;
		}
		finally
		{
			if (!done)
			{
				foreach (var old in undo)
				{
					var target = old.Part.Inventory;
					var pos = old.Part.Cell;
					if (old.Stack == null) target.m_inventory.Remove(target.GetItemAt(pos.x, pos.y));
					else
					{
						old.Stack.m_stack = old.Count;
						old.Stack.m_cheated = old.Cheated;
						old.Stack.m_customData = old.Data;
					}
				}
				Slots.ClearCachedItems();
				PlayerInventoryOperations.MarkChanged(inventory);
				if (last != inventory) PlayerInventoryOperations.MarkChanged(last);
			}
		}
	}
}
