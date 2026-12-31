using System;
using AllInOne.InventoryFeatures.Storage;
using ExtraSlots;
using AdventureBackpacks.Assets;
using AdventureBackpacks.Extensions;

namespace AllInOne.InventoryFeatures;

using Item = ItemDrop.ItemData;

internal static class ManualPickup
{
	private static Inventory pending;

	// Scope the slot preference to the game's AddItem call, including delayed
	// pickups after ownership transfer. Only ground pickups get coin priority.
	internal static bool AddItem(Inventory inventory, Item item)
	{
		if (CoinPickup.Space(inventory, item) > 0)
			return CoinPickup.Collect(inventory, item);
		var previous = pending;
		pending = Settings.Ready && inventory == Player.m_localPlayer?.GetInventory() &&
			AutomaticPickup.Current.Item != item ? inventory : null;
		try { return inventory.AddItem(item); }
		finally { pending = previous; }
	}

	internal static bool TryFindSlot(Inventory inventory, out Vector2i cell)
	{
		cell = default;
		if (pending == null || inventory != pending) return false;
		pending = null;
		cell = AutomaticPickup.FindSlot(inventory);
		return true;
	}
}

internal static class AutomaticPickup
{
	internal static bool Allowed(Player player, Item item)
	{
		if (!Settings.Ready || player == null || player != Player.m_localPlayer || item?.m_shared == null) return false;
		if (CoinPickup.Space(player.GetInventory(), item) > 0) return true;
		// Valheim marks ammunition as equipable. Replenish it like other consumables.
		if (item.IsEquipable() && item.m_shared.m_itemType != Item.ItemType.Ammo) return false;
		return HasSameItem(player.GetInventory(), item) ||
			BackpackAccess.TryInventory(player, true, out var bag) && HasSameItem(bag, item);
	}

	private static bool HasSameItem(Inventory inventory, Item item)
	{
		foreach (var owned in inventory.GetAllItems())
		{
			if (owned?.m_shared == null || owned.m_stack <= 0 || owned.m_shared.m_itemType != item.m_shared.m_itemType) continue;
			if (owned.m_dropPrefab != null && item.m_dropPrefab != null
				? owned.m_dropPrefab == item.m_dropPrefab
				: !string.IsNullOrEmpty(item.m_shared.m_name) && owned.m_shared.m_name == item.m_shared.m_name) return true;
		}
		return false;
	}

	internal static Vector2i FindSlot(Inventory inventory)
	{
		var layout = EquipmentRow.Layout(inventory);
		int width = inventory.GetWidth();
		// The native hotbar is row zero. Use it only after the ordinary rows.
		for (int i = 1; i <= layout.Rows; ++i)
		{
			int y = i == layout.Rows ? 0 : i;
			if (layout.IsReserved(y)) continue;
			// A nearby drop can be checked on every physics tick. Scan each row
			// once instead of searching the inventory again for every occupied cell.
			uint occupied = 0;
			foreach (var entry in inventory.GetAllItems())
				if (entry.m_gridPos.y == y && (uint)entry.m_gridPos.x < 32) occupied |= 1u << entry.m_gridPos.x;
			for (int x = 0; x < width; ++x)
			{
				if (x < 32 ? (occupied & (1u << x)) != 0 : inventory.GetItemAt(x, y) != null) continue;
				var cell = new Vector2i(x, y);
				if (!SlotLock.IsLocked(cell)) return cell;
			}
		}
		return new Vector2i(-1, -1);
	}

	// Keep the selected destination and the corresponding weight together until
	// Humanoid.Pickup returns. The enclosing AutoPickup scope restores this state.
	internal static (Item Item, Inventory Bag, Vector2i Cell, float Weight) Current;

	internal static bool CanAdd(Inventory inventory, Item item, int stack)
	{
		Current = default;
		if (!inventory.CanAddItem(item, stack)) return false;
		if (CoinPickup.Space(inventory, item) > 0)
		{
			if (!CoinPickup.Plan(inventory, item, null, out float projected)) return false;
			Current = (item, null, Slots.CoinSlot.GridPosition, projected);
			return true;
		}
		var player = Player.m_localPlayer;
		if (StoreToBackpack.ShouldStoreToBackpack(player, item, out var bag) &&
			TryWeight(bag, item, true, out var bagWeight, out _))
		{
			var equipped = player.GetEquippedBackpack()?.Item;
			if (equipped == null || !equipped.TryGetBackpackItem(out var definition)) return false;
			Current = (item, bag, new Vector2i(-1, -1), bagWeight * definition.WeightMultiplier.Value * Factor(equipped));
			return true;
		}

		if (!TryWeight(inventory, item, false, out var weight, out var cell)) return false;
		Current = (item, null, cell, weight);
		return true;
	}

	internal static float Weight(Item item, int stackOverride) =>
		Current.Item == item ? Current.Weight : item.GetWeight(stackOverride);

	internal static float Factor(Item item) => LightenedSlots.IsRowAffected(item.m_gridPos.y)
		? LightenedSlots.WeightFactor : Slots.GetItemSlot(item) is { } slot ? SlotWeight.Factor(slot, item) : 1f;

	// Match Inventory.AddItem's stack order and quality checks. Never mutate a
	// partial stack on the ground if the entire remainder has no valid slot.
	private static bool TryWeight(Inventory inventory, Item item, bool bag, out float weight, out Vector2i cell)
	{
		cell = new Vector2i(-1, -1);
		int remaining = item.m_stack;
		weight = 0f;
		if (item.m_shared.m_maxStackSize > 1)
		{
			foreach (var stack in inventory.GetAllItems())
			{
				if (stack.m_shared.m_name != item.m_shared.m_name || stack.m_quality != item.m_quality ||
					stack.m_worldLevel != item.m_worldLevel || stack.m_stack >= stack.m_shared.m_maxStackSize) continue;
				int added = Math.Min(remaining, stack.m_shared.m_maxStackSize - stack.m_stack);
				weight += (stack.GetWeight(stack.m_stack + added) - stack.GetWeight()) * (bag ? 1f : Factor(stack));
				remaining -= added;
				if (remaining == 0) return true;
			}
		}
		if (bag)
		{
			weight += item.GetWeight(remaining);
			return inventory.HaveEmptySlot();
		}

		cell = FindSlot(inventory);
		float factor = LightenedSlots.IsRowAffected(cell.y) ? LightenedSlots.WeightFactor : 1f;
		if (cell.x < 0)
		{
			if (InventoryInteraction.Player_AutoPickup_PreventAutoPickupInExtraSlots.preventAddItem ||
				!Slots.TryFindEmptyQuickSlot(out var slot) && !Slots.TryFindFreeSlotForItem(item, out slot)) return false;
			cell = slot.GridPosition;
			factor = SlotWeight.Factor(slot, item);
		}
		weight += item.GetWeight(remaining) * factor;
		return true;
	}
}
