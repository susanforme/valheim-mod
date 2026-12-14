using AdventureBackpacks.Extensions;

namespace AllInOne.InventoryFeatures.Storage;

internal static class BackpackAccess
{
	internal static bool CanAct(Player player) =>
		!AllInOne.Settings.Dedicated && AllInOne.Settings.Ready && player != null && player == Player.m_localPlayer;

	internal static bool TryInventory(Player player, bool enabled, out Inventory inventory)
	{
		inventory = null;
		if (!enabled || !CanAct(player)) return false;
		inventory = player.GetEquippedBackpack()?.GetInventory();
		return inventory != null;
	}

	internal static bool CanTransfer(Player player, Container box, Inventory from, Inventory to, ItemDrop.ItemData item)
	{
		if (!CanAct(player) || box == null || from == null || to == null || from == to || item == null ||
			AllInOne.SlotLock.IsLocked(from, item)) return false;
		var carried = player.GetInventory();
		var opened = box.GetInventory();
		if (!(from == carried && to == opened || from == opened && to == carried)) return false;
		if (box.IsBackpackProxy())
			return TryInventory(player, true, out var equipped) && equipped == opened;
		return AllInOne.Storage.StorageTransfers.CanAccess(box, player);
	}
}
