using System.Collections.Generic;
using AllInOne.Logistics;
using AllInOne.MultiUser;
using AllInOne.MultiUser.Client;
using Item = ItemDrop.ItemData;

namespace AllInOne.Storage;

// The warehouse grid contains clones. Keep the original stack, count and
// address, never a display copy or an index into a later search result.
internal readonly struct SelectedStack(StockBox box, Vector2i slot, Item item, int? count = null)
{
	internal readonly StockBox Box = box;
	internal readonly Vector2i Slot = slot;
	internal readonly Item Item = item;
	internal readonly int Count = count ?? item?.m_stack ?? 0;

	internal bool Allowed(Player player) => Item?.m_shared != null && Item.m_dropPrefab && Count > 0 &&
		!Item.m_shared.m_questItem && !Item.m_equipped &&
		(Box is not null || !KeptItems.Contains(Item.m_shared.m_name) && !LogisticsModule.ProtectedSlot(player, player.GetInventory(), Slot, Item));

	private bool SameItem(Item current) => Box is null ? ReferenceEquals(Item, current) :
		current?.m_equipped != true && ChestOrder.Equal(Item, current);

	internal bool Matches(SelectedStack other) => ReferenceEquals(Box, other.Box) && Slot == other.Slot &&
		SameItem(other.Item) && Count == other.Count;

	internal bool Current(Player player) => Allowed(player) && Item.m_stack == Count && Item.m_gridPos == Slot &&
		(Box is null || Box) && SameItem(ChestOrder.At(Box is null ? player.GetInventory() : Box.GetInventory(), Slot));
}

internal static partial class StorageTransfers
{
	internal static bool MoveSelection(Player player, List<SelectedStack> stacks, StockBox destination, Vector2i start, bool warehouse)
	{
		if (!Active(player) || Session.Busy || ChestTransfers.Busy || LogisticsAuthority.AwaitingResult ||
			stacks.Count == 0 || warehouse && !LogisticsModule.Enabled) return false;
		var bag = player.GetInventory();
		bool toBag = destination is null, fromBag = stacks[0].Box is null;
		if (!toBag && !CanAccess(destination, player)) return false;
		var target = toBag ? bag : destination.GetInventory();
		if (start != ChestOrder.Any && (!ChestOrder.Valid(target, start) ||
			toBag && LogisticsModule.ProtectedSlot(player, bag, start, ChestOrder.At(bag, start)))) return false;
		if (!fromBag && !toBag && stacks.Exists(entry => entry.Box.Id != destination.Id))
		{
			// The unified view may include stacks already in the destination.
			stacks.RemoveAll(entry => entry.Box.Id == destination.Id);
			return warehouse && LogisticsAuthority.RequestSelection(destination, stacks, start);
		}
		bool rearrange = fromBag == toBag;
		var slots = new DropSlots(target, start, rearrange,
			toBag ? (slot, item) => LogisticsModule.ProtectedSlot(player, bag, slot, item) : null);
		var groups = new Dictionary<StockBox, List<ChestOrder>>();
		int planned = 0;
		foreach (var entry in stacks)
		{
			var item = entry.Item;
			if (!slots.Reserve(item, out var to, out int amount)) continue;
			if (fromBag && toBag)
			{
				item.m_gridPos = to;
				planned++;
				continue;
			}
			var box = fromBag ? destination : entry.Box;
			if (!groups.TryGetValue(box, out var parts)) groups.Add(box, parts = new());
			parts.Add(new ChestOrder
			{
				Kind = rearrange ? ActionKind.Move : fromBag ? ActionKind.Put : ActionKind.Take,
				Slot = fromBag ? to : entry.Slot, Destination = to, PlayerSlot = fromBag ? entry.Slot : to,
				Expected = fromBag ? ChestOrder.At(target, to)?.Clone() : item.Clone(),
				Offer = fromBag ? ChestOrder.Portion(item, amount) : null,
				Amount = amount, Warehouse = warehouse
			});
			if (amount == entry.Count) planned++;
		}
		if (fromBag && toBag)
		{
			if (planned > 0) bag.Changed();
			return planned > 0;
		}
		if (groups.Count == 0) return false;
		bool accepted = true;
		int token = Session.Begin();
		try
		{
			using var batch = InventoryFeatures.PlayerInventoryOperations.Batch(bag);
			foreach (var pair in groups)
				accepted &= ChestTransfers.StartSelection(pair.Key, bag, pair.Value.ToArray(), warehouse);
		}
		finally { Session.End(token); }
		if (!ChestTransfers.Busy && InventoryGui.instance) InventoryGui.instance.UpdateCraftingPanel();
		if (accepted && planned < stacks.Count) NearbyStorageWindow.Notify(Loc.T("storage.selection.partial"));
		else if (accepted && ChestTransfers.Busy) NearbyStorageWindow.Notify(Loc.T("logistics.window.pending"));
		return accepted;
	}
}
