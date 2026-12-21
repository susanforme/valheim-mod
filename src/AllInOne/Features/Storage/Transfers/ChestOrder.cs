using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Item = ItemDrop.ItemData;

namespace AllInOne.MultiUser;

internal enum ActionKind : byte { Put, Take, Move, Eat, Drop, Trash }

internal static class ChestResult
{
	// A query the server can never acknowledge would hold the entire
	// warehouse and crafting queue open on every reconnect.
	internal static bool ValidTicket(string token, long player) => player != 0 && token.Length == 48 &&
		token.StartsWith(player.ToString("X16"), StringComparison.Ordinal) &&
		Guid.TryParseExact(token.Substring(16), "N", out _);

	// Only the receipt changes. If the owner already has this exact
	// revision, do not reload the just-committed inventory on the next
	// scan. Loading can normalize stack flags and round durability.
	internal static void Forget(ZDO chest, Container live, string token)
	{
		if (!chest.IsOwner()) return;
		bool current = live && live.m_nview && live.m_nview.GetZDO() == chest &&
			!live.m_loading && live.m_lastRevision == chest.DataRevision;
		chest.Set(SaveKeys.ChestReceipts, chest.GetString(SaveKeys.ChestReceipts).Replace(token, ""));
		if (current) live.m_lastRevision = chest.DataRevision;
	}

	internal static void Write(ZPackage packet, bool success, NetworkProtocol.ChestFailure failure)
	{
		packet.Write(success);
		if (!success) packet.Write((byte)failure);
	}

	internal static (bool Success, NetworkProtocol.ChestFailure Failure) Read(ZPackage packet)
	{
		bool success = packet.ReadBool();
		var reason = !success && packet.GetPos() < packet.Size()
			? (NetworkProtocol.ChestFailure)packet.ReadByte() : NetworkProtocol.ChestFailure.Changed;
		if (packet.GetPos() != packet.Size()) throw new InvalidDataException();
		return (success, reason);
	}
}

// Every request describes an exact change. Only Put and a full-stack swap carry
// player goods. For withdrawals the owner must match the entire expected item.
internal sealed class ChestOrder
{
	internal static readonly Vector2i Any = new(-1, -1);
	internal ActionKind Kind;
	internal int Amount;
	internal Vector2i Slot, Destination, PlayerSlot;
	internal Item Expected, Other, Offer;
	internal bool Nearby, Warehouse;
	internal ChestOrder[] Parts;

	// A drag has one direction and one receipt per physical chest. Only exact,
	// disjoint slots are allowed. In particular a batch cannot encode swaps.
	internal bool ValidSelection()
	{
		if (Parts is not { Length: > 0 and <= NetworkProtocol.SelectionLimit } || Nearby ||
			Kind is not (ActionKind.Put or ActionKind.Take or ActionKind.Move)) return false;
		var chest = new HashSet<Vector2i>();
		var bag = new HashSet<Vector2i>();
		foreach (var part in Parts)
		{
			if (part == null || part.Parts != null || part.Kind != Kind || part.Nearby || part.Warehouse != Warehouse ||
				part.Amount is < 1 or > ushort.MaxValue || part.Slot.x < 0 || part.Slot.y < 0 ||
				part.PlayerSlot.x < 0 || part.PlayerSlot.y < 0 || !chest.Add(part.Slot) ||
				part.Other != null || part.Expected?.m_shared.m_questItem == true ||
				part.Expected?.m_equipped == true || part.Offer?.m_shared.m_questItem == true) return false;
			if (Kind == ActionKind.Move)
			{
				if (part.Destination != part.PlayerSlot || !chest.Add(part.Destination)) return false;
			}
			else if (part.PlayerSlot.y == 0 || !bag.Add(part.PlayerSlot)) return false;
			if (Kind == ActionKind.Put)
			{
				if (part.Destination != part.Slot || part.Offer == null || part.Offer.m_stack != part.Amount ||
					part.Offer.m_equipped || part.Expected != null && !Stackable(part.Offer, part.Expected)) return false;
			}
			else if (part.Offer != null || part.Expected == null || part.Amount > part.Expected.m_stack ||
				part.Destination != part.PlayerSlot) return false;
		}
		return true;
	}

	internal bool AllowsOffers(string containerName)
	{
		if (Parts == null) return FoodBarrelRules.Allows(containerName, Offer);
		foreach (var part in Parts)
			if (!FoodBarrelRules.Allows(containerName, part.Offer)) return false;
		return true;
	}

	internal bool Accepts(Container box)
	{
		if (Parts == null) return DrawerRules.Accepts(box, Offer);
		if (Kind != ActionKind.Put) return true;
		foreach (var part in Parts)
			if (!DrawerRules.Accepts(box, part.Offer) || box && box.m_name == "piece_chest_drawer" &&
				part.Offer.m_dropPrefab != Parts[0].Offer.m_dropPrefab) return false;
		return true;
	}

	internal Item ReturnItem => Kind switch
	{
		ActionKind.Put => Expected != null && !Stackable(Expected, Offer) ? Expected.Clone() : null,
		ActionKind.Move or ActionKind.Trash => null,
		_ => Portion(Expected, Amount)
	};

	internal static Item Portion(Item item, int amount)
	{
		var copy = item.Clone();
		copy.m_stack = amount;
		copy.m_equipped = false;
		return copy;
	}

	internal static bool Equal(Item a, Item b) => a == b || a != null && b != null &&
		a.m_cheated == b.m_cheated && SameSavedStack(a, b);

	private static bool SameSavedStack(Item a, Item b) =>
		a.m_dropPrefab == b.m_dropPrefab && a.m_quality == b.m_quality && a.m_variant == b.m_variant &&
		a.m_worldLevel == b.m_worldLevel && a.m_stack == b.m_stack &&
		a.m_crafterID == b.m_crafterID && (a.m_crafterID == 0 || a.m_crafterName == b.m_crafterName) &&
		Math.Abs(a.m_durability - b.m_durability) < 0.011f && a.m_pickedUp == b.m_pickedUp &&
		SameData(a, b);

	private static bool SameData(Item a, Item b) => a.m_customData.Count == b.m_customData.Count &&
		a.m_customData.All(pair => b.m_customData.TryGetValue(pair.Key, out string value) && pair.Value == value);

	// A prefab-derived snapshot lacks per-instance stack limits and may have
	// normalized flags or truncated durability. Use the owner's actual stacks
	// after proving every saved slot is present. Never overwrite a missing mod
	// item, an unrecognized record or an unrelated local change.
	internal static Inventory OwnerCopy(Inventory snapshot, Container box, ZDO record)
	{
		// UpdateUseVisual and receipts also bump DataRevision. A mismatch with
		// m_lastRevision says nothing about whether the saved items changed.
		if (!box || box.m_loading || !box.m_nview || box.m_nview.GetZDO() != record || !record.IsOwner()) return null;
		var live = box.GetInventory();
		if (snapshot == null || live == null || snapshot.m_inventory.Count != live.m_inventory.Count) return null;
		for (int i = 0; i < snapshot.m_inventory.Count; ++i)
		{
			var saved = snapshot.m_inventory[i];
			var current = live.m_inventory[i];
			if (current == null || current.m_gridPos != saved.m_gridPos) current = At(live, saved.m_gridPos);
			if (current?.m_shared == null || current.m_equipped != saved.m_equipped ||
				!SameSavedStack(saved, current)) return null;
		}
		return Copy(live);
	}

	// A shared chest refresh can replace every ItemData. Only rebind a cursor
	// before submission, at its original address. Apply still checks the exact order.
	internal static int DragAmount(Item current, Item held, int requested)
	{
		if (current == null || held == null || current.m_equipped || requested <= 0 ||
			current.m_stack <= 0 || held.m_stack <= 0) return 0;
		if (!Equal(current, held) && (current.m_stack == held.m_stack ||
			!Equal(Portion(current, held.m_stack), held))) return 0;
		return Math.Min(requested, Math.Min(current.m_stack, held.m_stack));
	}

	internal static bool Stackable(Item a, Item b) => a != null && b != null && a.m_shared.m_maxStackSize > 1 &&
		a.m_dropPrefab == b.m_dropPrefab && a.IsSameType(b) && a.m_cheated == b.m_cheated &&
		a.m_variant == b.m_variant && a.m_quality == b.m_quality && a.m_worldLevel == b.m_worldLevel &&
		a.m_crafterID == b.m_crafterID && (a.m_crafterID == 0 || a.m_crafterName == b.m_crafterName) &&
		a.m_durability.Equals(b.m_durability) && SameData(a, b);

	// Warehouse requests may address a precise cell, but cannot invoke arbitrary
	// shared-chest operations or obtain a swap return for an automatic placement.
	internal bool ValidWarehouse()
	{
		// Area actions never swap. A refill has an exact source and bag slot.
		if (Nearby && (PlayerSlot.x < 0 || PlayerSlot.y < 0 ||
			!(Kind == ActionKind.Put && Slot == Any && PlayerSlot.y > 0 ||
			  Kind == ActionKind.Take && Slot.x >= 0 && Slot.y >= 0 && Offer == null))) return false;
		if (Parts != null) return Warehouse && ValidSelection();
		if (!Warehouse || Amount <= 0 || Amount > ushort.MaxValue ||
			Expected?.m_shared.m_questItem == true || Other?.m_shared.m_questItem == true ||
			Offer?.m_shared.m_questItem == true) return false;
		return Kind switch
		{
			ActionKind.Put => Offer != null && Offer.m_stack == Amount && Other == null &&
				Slot == Destination && (Slot != Any || Expected == null) && PlayerSlot != Any,
			ActionKind.Take => Expected != null && Slot != Any && Other == null &&
				PlayerSlot == Destination && (Offer == null || PlayerSlot != Any && Amount == Expected.m_stack),
			ActionKind.Move => Expected != null && Slot != Any && Destination != Any && Destination != Slot &&
				PlayerSlot == Destination && Offer == null,
			_ => false
		};
	}

	internal static Inventory Copy(Inventory inventory)
	{
		var copy = new Inventory(inventory.GetName(), null, inventory.GetWidth(), inventory.GetHeight());
		foreach (var item in inventory.GetAllItems()) copy.m_inventory.Add(item.Clone());
		return copy;
	}

	internal static bool Valid(Inventory inventory, Vector2i slot) => slot.x >= 0 && slot.y >= 0 &&
		slot.x < inventory.GetWidth() && slot.y < inventory.GetHeight();

	internal static Item At(Inventory inventory, Vector2i slot) => inventory.GetItemAt(slot.x, slot.y);

	internal static int Capacity(Inventory inventory, Item item, Vector2i slot)
	{
		if (!FoodBarrelRules.Allows(inventory.GetName(), item)) return 0;
		int max = item.m_shared.m_maxStackSize;
		if (slot == Any)
		{
			// Fully occupied inventories cannot have a free cell. Avoid the
			// game's per-slot linear search for each rejected offer.
			if (inventory.m_inventory.Count < inventory.GetWidth() * inventory.GetHeight() &&
				inventory.FindEmptySlot(inventory.TopFirst(item)).x >= 0) return max;
			return inventory.GetAllItems().Where(other => Stackable(other, item))
				.Sum(other => Math.Max(0, other.m_shared.m_maxStackSize - other.m_stack));
		}
		if (!Valid(inventory, slot)) return 0;
		var target = At(inventory, slot);
		return target == null ? max : Stackable(target, item) ? Math.Max(0, target.m_shared.m_maxStackSize - target.m_stack) : 0;
	}

	// Operate on a detached snapshot. Do not fire inventory callbacks until both sides
	// of a swap have succeeded. Avoid the partial-success semantics of AddItem.
	internal static bool Insert(Inventory inventory, Item item, Vector2i slot)
	{
		if (item == null || item.m_stack <= 0 || Capacity(inventory, item, slot) < item.m_stack) return false;
		int remaining = item.m_stack;
		if (slot == Any)
		{
			foreach (var stack in inventory.GetAllItems())
			{
				if (!Stackable(stack, item)) continue;
				int n = Math.Min(remaining, Math.Max(0, stack.m_shared.m_maxStackSize - stack.m_stack));
				stack.m_stack += n;
				remaining -= n;
				if (remaining == 0) return true;
			}
			slot = inventory.FindEmptySlot(inventory.TopFirst(item));
		}
		if (!Valid(inventory, slot)) return false;
		if (At(inventory, slot) is Item existing) existing.m_stack += remaining;
		else
		{
			var copy = Portion(item, remaining);
			copy.m_gridPos = slot;
			inventory.m_inventory.Add(copy);
		}
		return true;
	}

	internal bool Apply(Inventory copy)
	{
		if (Parts != null)
		{
			foreach (var part in Parts) if (!part.Apply(copy)) return false;
			return true;
		}
		if (Amount < 1 || Amount > ushort.MaxValue || (Slot != Any && !Valid(copy, Slot))) return false;
		var source = At(copy, Slot);
		if (!Equal(source, Expected) || source?.m_shared.m_questItem == true ||
			Offer != null && (Offer.m_shared.m_questItem || Offer.m_stack < 1 || Offer.m_stack > Offer.m_shared.m_maxStackSize))
			return false;
		if (Kind == ActionKind.Put)
		{
			if (Offer == null || Offer.m_stack != Amount || Other != null) return false;
			// Choose swap versus merge from the same snapshot that determines
			// ReturnItem. A serialized durability round-off must not change this.
			if (source == null || Stackable(Expected, Offer)) return Insert(copy, Offer, Slot);
		}
		else if (source == null || Amount > source.m_stack || Kind < ActionKind.Take || Kind > ActionKind.Trash ||
			Kind == ActionKind.Eat && (Amount != 1 || source.m_shared.m_itemType != Item.ItemType.Consumable) ||
			Offer != null && (Kind != ActionKind.Take || Amount != source.m_stack)) return false;
		if (Offer != null)
		{
			if (!FoodBarrelRules.Allows(copy.GetName(), Offer)) return false;
			var incoming = Offer.Clone();
			incoming.m_gridPos = Slot;
			copy.m_inventory[copy.m_inventory.IndexOf(source)] = incoming;
			return true;
		}
		if (Kind == ActionKind.Move)
		{
			if (Destination == Slot || !Valid(copy, Destination)) return false;
			var target = At(copy, Destination);
			if (!Equal(target, Other) || target?.m_shared.m_questItem == true || target?.m_equipped == true) return false;
			if (target != null && !Stackable(target, source))
			{
				if (Amount != source.m_stack) return false;
				target.m_gridPos = Slot;
				source.m_gridPos = Destination;
				return true;
			}
			if (!Insert(copy, Portion(source, Amount), Destination)) return false;
		}
		source.m_stack -= Amount;
		if (source.m_stack == 0) copy.m_inventory.Remove(source);
		return true;
	}

	// The game's own item format includes custom data, quality, world level and the
	// cheated flag. Resolve shared attributes locally, never from network-provided data.
	internal static void WriteItem(ZPackage packet, Item item)
	{
		packet.Write(item != null);
		if (item == null) return;
		if (!item.m_dropPrefab || item.m_stack <= 0 || item.m_stack > ushort.MaxValue ||
			item.m_customData.Count > 1024 || item.m_equipped) throw new InvalidDataException();
		item.Save(packet);
		// ItemData.Save truncates durability to hundredths. Avoid compounding that
		// truncation when the server relays the order to the current owner.
		packet.Write(item.m_durability);
	}

	// Transfer and escrow packets describe an exact item, not a world load.
	// A load-time change to either side can turn a merge into a swap.
	[ThreadStatic] private static ZPackage transferPacket;
	internal static bool ReadingTransfer(ZPackage packet) => packet != null && packet == transferPacket;

	private static (int, Item) ReadPayload(ZPackage packet) =>
		ReadSaved(packet, (Version.Item)InventoryFeatures.InventorySerialization.CurrentVersion);

	internal static (int, Item) ReadSaved(ZPackage packet, Version.Item version)
	{
		var previous = transferPacket;
		transferPacket = packet;
		try { return Item.Load(packet, version); }
		finally { transferPacket = previous; }
	}

	internal static Item ReadItem(ZPackage packet)
	{
		if (!packet.ReadBool()) return null;
		var (hash, item) = ReadPayload(packet);
		item.m_durability = packet.ReadSingle();
		var prefab = ObjectDB.instance.GetItemPrefab(hash);
		if (!prefab || !prefab.TryGetComponent(out ItemDrop drop) || item.m_stack < 1 || item.m_quality < 1 ||
			item.m_equipped || float.IsNaN(item.m_durability) || float.IsInfinity(item.m_durability) ||
			item.m_variant < 0 || item.m_customData.Count > 1024) throw new InvalidDataException();
		item.m_dropPrefab = prefab;
		item.m_shared = drop.m_itemData.m_shared;
		if (item.m_variant >= Math.Max(1, item.m_shared.m_icons?.Length ?? 0)) throw new InvalidDataException();
		return item;
	}

	internal void Write(ZPackage packet)
	{
		if (Parts != null)
		{
			packet.Write(NetworkProtocol.SelectionTag);
			packet.Write(Warehouse);
			packet.Write(Parts.Length);
			foreach (var part in Parts) part.WriteSingle(packet);
			return;
		}
		WriteSingle(packet);
		if (Warehouse) packet.Write(true);
	}

	private void WriteSingle(ZPackage packet)
	{
		packet.Write((byte)Kind);
		packet.Write(Amount);
		packet.Write(Slot);
		packet.Write(Destination);
		packet.Write(PlayerSlot);
		packet.Write(Nearby);
		WriteItem(packet, Expected);
		WriteItem(packet, Other);
		WriteItem(packet, Offer);
	}

	internal static ChestOrder Read(ZPackage packet)
	{
		byte tag = packet.ReadByte();
		if (tag == NetworkProtocol.SelectionTag)
		{
			bool warehouse = packet.ReadBool();
			int count = packet.ReadInt();
			if (count is < 1 or > NetworkProtocol.SelectionLimit) throw new InvalidDataException();
			var parts = new ChestOrder[count];
			for (int i = 0; i < count; i++)
			{
				parts[i] = ReadSingle(packet, packet.ReadByte());
				parts[i].Warehouse = warehouse;
			}
			var batch = new ChestOrder { Parts = parts, Warehouse = warehouse, Kind = parts[0].Kind };
			if (!batch.ValidSelection() || packet.GetPos() != packet.Size()) throw new InvalidDataException();
			return batch;
		}
		var order = ReadSingle(packet, tag);
		// Older escrow records end after Offer. Ordinary transfers retain that format.
		if (packet.Size() - packet.GetPos() == 1 && packet.ReadBool()) order.Warehouse = true;
		if (order.Warehouse && order.Nearby && !order.ValidWarehouse()) throw new InvalidDataException();
		return order;
	}

	private static ChestOrder ReadSingle(ZPackage packet, byte kind) => new()
	{
		Kind = (ActionKind)kind, Amount = packet.ReadInt(),
		Slot = packet.ReadVector2i(), Destination = packet.ReadVector2i(), PlayerSlot = packet.ReadVector2i(),
		Nearby = packet.ReadBool(), Expected = ReadItem(packet), Other = ReadItem(packet), Offer = ReadItem(packet)
	};
}
