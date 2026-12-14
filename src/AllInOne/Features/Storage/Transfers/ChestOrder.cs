using System;
using System.IO;
using System.Linq;
using Item = ItemDrop.ItemData;

namespace AllInOne.MultiUser;

internal enum ActionKind : byte { Put, Take, Move, Eat, Drop, Trash }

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
		a.m_dropPrefab == b.m_dropPrefab && a.m_quality == b.m_quality && a.m_variant == b.m_variant &&
		a.m_worldLevel == b.m_worldLevel && a.m_stack == b.m_stack && a.m_cheated == b.m_cheated &&
		a.m_crafterID == b.m_crafterID && (a.m_crafterID == 0 || a.m_crafterName == b.m_crafterName) &&
		Math.Abs(a.m_durability - b.m_durability) < 0.011f && a.m_pickedUp == b.m_pickedUp &&
		SameData(a, b);

	private static bool SameData(Item a, Item b) => a.m_customData.Count == b.m_customData.Count &&
		a.m_customData.All(pair => b.m_customData.TryGetValue(pair.Key, out string value) && pair.Value == value);

	internal static bool Stackable(Item a, Item b) => a != null && b != null && a.m_shared.m_maxStackSize > 1 &&
		a.m_dropPrefab == b.m_dropPrefab && a.IsSameType(b) && a.m_cheated == b.m_cheated &&
		a.m_variant == b.m_variant && a.m_quality == b.m_quality && a.m_worldLevel == b.m_worldLevel &&
		a.m_crafterID == b.m_crafterID && (a.m_crafterID == 0 || a.m_crafterName == b.m_crafterName) &&
		a.m_durability.Equals(b.m_durability) && SameData(a, b);

	// Warehouse requests may address a precise cell, but cannot invoke arbitrary
	// shared-chest operations or obtain a swap return for an automatic placement.
	internal bool ValidWarehouse()
	{
		if (!Warehouse || Nearby || Amount <= 0 || Amount > ushort.MaxValue ||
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
		int max = item.m_shared.m_maxStackSize;
		if (slot == Any)
		{
			if (inventory.FindEmptySlot(inventory.TopFirst(item)).x >= 0) return max;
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

	internal static Item ReadItem(ZPackage packet)
	{
		if (!packet.ReadBool()) return null;
		var (hash, item) = Item.Load(packet, Version.Item.ChunksNCheats);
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
		packet.Write((byte)Kind);
		packet.Write(Amount);
		packet.Write(Slot);
		packet.Write(Destination);
		packet.Write(PlayerSlot);
		packet.Write(Nearby);
		WriteItem(packet, Expected);
		WriteItem(packet, Other);
		WriteItem(packet, Offer);
		// Older escrow records end after Offer. Ordinary transfers retain that format.
		if (Warehouse) packet.Write(true);
	}

	internal static ChestOrder Read(ZPackage packet)
	{
		var order = new ChestOrder
		{
			Kind = (ActionKind)packet.ReadByte(), Amount = packet.ReadInt(),
			Slot = packet.ReadVector2i(), Destination = packet.ReadVector2i(), PlayerSlot = packet.ReadVector2i(),
			Nearby = packet.ReadBool(), Expected = ReadItem(packet), Other = ReadItem(packet), Offer = ReadItem(packet)
		};
		if (packet.Size() - packet.GetPos() == 1 && packet.ReadBool()) order.Warehouse = true;
		if (order.Warehouse && order.Nearby) throw new InvalidDataException();
		return order;
	}
}
