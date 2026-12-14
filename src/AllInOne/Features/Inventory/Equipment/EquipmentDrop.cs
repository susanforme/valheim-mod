using ExtraSlots;
using Item = ItemDrop.ItemData;
using SlotSettings = ExtraSlots.ExtraSlots;

namespace AllInOne.InventoryFeatures;

internal static class EquipmentDrop
{
	private static bool Ready(Player player) =>
		Slots.IsValidPlayer(player) && !player.m_isLoading && !player.IsDead() && !player.IsTeleporting() &&
		!ServerSync.ConfigSync.ProcessingServerUpdate;

	internal static bool CanAccept(Player player, Item incoming, int amount, Slots.Slot target, Item resident) =>
		Ready(player) && target.IsEquipmentSlot && target.ItemFits(incoming) && incoming.IsEquipable() &&
		amount > 0 && amount == incoming.m_stack && target.CacheItem() == resident &&
		(resident == null || PlayerInventoryOperations.IsPlacementValid(resident)) &&
		(target.IsCustomSlot || SlotSettings.customSlotItemsCanUseRegularEquipmentSlots.Value || !Slots.IsCustomSlotItem(incoming));

	// Container transfers clone the item. Recheck the intended slot when the
	// owner confirms delivery, since the player may have changed gear by then.
	internal static void EquipDelivered(Player player, Item delivered, Item expected, Slots.Slot target, Item resident)
	{
		if (delivered != null && delivered.m_shared == expected.m_shared && delivered.m_dropPrefab == expected.m_dropPrefab)
			TryEquip(player, delivered, delivered.m_stack, target, resident ?? delivered);
	}

	internal static bool TryEquip(Player player, Item incoming, int amount, Slots.Slot target, Item resident)
	{
		if (!CanAccept(player, incoming, amount, target, resident) ||
			!PlayerInventoryOperations.IsPlacementValid(incoming)) return false;

		var source = Slots.GetItemSlot(incoming);
		if (resident != null && source != null && !source.ItemFits(resident)) return false;

		// Equip first. Vanilla checks durability, movement, DLC and world level
		// before replacing worn gear. A refusal leaves both cells untouched.
		using (PlayerInventoryOperations.Batch())
		{
			if (!player.IsItemEquiped(incoming) &&
				(!ExtraUtilitySlots.EquipReplacing(player, incoming, resident) || !player.IsItemEquiped(incoming)))
				return false;

			player.RemoveEquipAction(incoming);
			if (resident == incoming) return true;
			if (resident != null) player.RemoveEquipAction(resident);
			// Keep the actual instances, including quality, custom data and backpack contents.
			return resident == null ? PlayerInventoryOperations.MoveToSlot(incoming, target)
				: PlayerInventoryOperations.Swap(incoming, resident);
		}
	}
}
