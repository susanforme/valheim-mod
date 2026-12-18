using System;
using AllInOne.InventoryFeatures;
using ExtraSlots;
using Item = ItemDrop.ItemData;

internal static class EquipmentChecks
{
	internal static void Run()
	{
		var player = Player.m_localPlayer = new();
		var bag = player.Main;
		var slot = Slots.Helmet;
		var first = bag.Source = new Item();
		bool Drop(Item item, Item resident, int amount = 1) => EquipmentDrop.TryEquip(player, item, amount, slot, resident);
		if (!Drop(first, null) || bag.Source != null || bag.Head != first || player.Worn != first || player.Calls != 1)
			throw new Exception("Dropping into an empty helmet slot must equip immediately.");

		var second = bag.Source = new Item();
		ServerSync.ConfigSync.ProcessingServerUpdate = true;
		if (Drop(second, first)) throw new Exception("Equipped while synchronizing.");
		ServerSync.ConfigSync.ProcessingServerUpdate = false;
		slot.Active = false;
		if (Drop(second, first)) throw new Exception("Equipped into a disabled slot.");
		slot.Active = true;
		second.Helmet = false;
		if (Drop(second, first)) throw new Exception("Wrong equipment type.");
		second.Helmet = true;
		if (Drop(second, null) || Drop(second, first, 0) || Drop(new Item(), first) || player.Calls != 1)
			throw new Exception("Stale or partial drop reached EquipItem.");
		second.Broken = true;
		if (Drop(second, first) || bag.Source != second || bag.Head != first || player.Worn != first)
			throw new Exception("Rejected equip displaced the old helmet.");
		second.Broken = false;
		if (!Drop(second, first) || bag.Head != second || bag.Source != first || player.Worn != second || player.Calls != 3)
			throw new Exception("Full bag swap failed to return the original helmet to the source cell.");
		if (!Drop(second, second) || player.Calls != 3 || player.Worn != second)
			throw new Exception("Dropping on self toggled equipment.");

		var delivered = bag.Head = new Item();
		var original = new Item();
		EquipmentDrop.EquipDelivered(player, delivered, original, slot, null);
		if (player.Worn != delivered || player.Calls != 4) throw new Exception("Did not equip delivered instance.");
		var next = bag.Source = new Item();
		EquipmentDrop.EquipDelivered(player, next, original, slot, second);
		if (player.Worn != delivered || player.Calls != 4) throw new Exception("Stale delivery replaced changed gear.");
		EquipmentDrop.EquipDelivered(player, next, original, slot, delivered);
		if (player.Worn != next || bag.Source != delivered || bag.Head != next || player.Calls != 5)
			throw new Exception("Chest replacement did not retain the old helmet in the bag.");
		if (EquipmentDrop.TryRemove(player, next, 1, default, null)) throw new Exception("Occupied slot overwritten.");
		bag.Source = null;
		if (!EquipmentDrop.TryRemove(player, next, 1, default, null) || player.Worn != null ||
			bag.Source != next || bag.Head != null) throw new Exception("Could not unequip into bag.");
		Console.WriteLine("Immediate equipment drops, full bag replacement, rejection and delivery passed.");
	}
}

public readonly record struct Vector2i(int x, int y);
public sealed partial class Inventory
{
	public Item Source, Head;
	public Item GetItemAt(int x, int y) => y == 0 ? Source : Head;
	public bool ContainsItem(Item item) => item == Source || item == Head;
}
public sealed partial class Player
{
	public Item Worn;
	public void UnequipItem(Item item, bool triggerEquipEffects) { if (Worn == item) Worn = null; }
	public int Calls;
	public bool m_isLoading, Dead;
	public bool IsDead() => Dead;
	public bool IsTeleporting() => false;
	public bool IsItemEquiped(Item item) => Worn == item;
	public void RemoveEquipAction(Item item) { }
}
public partial class ItemDrop
{
	public partial class ItemData
	{
		public bool Helmet = true, Broken;
		public int m_stack = 1;
		public string m_shared = "helmet", m_dropPrefab = "helmet";
		public bool IsEquipable() => true;
	}
}
namespace ServerSync { static class ConfigSync { public static bool ProcessingServerUpdate; } }
namespace ExtraSlots
{
	static class ExtraSlots
	{
		public static bool IsAwaitingForSlotsUpdate() => false;
		public static readonly System.Lazy<bool> customSlotItemsCanUseRegularEquipmentSlots = new(() => false);
	}
	static class Slots
	{
		public static Inventory PlayerInventory => Player.m_localPlayer.Main;
		public static readonly Slot Helmet = new();
		public static Slot GetItemSlot(Item item) => item == PlayerInventory.Head ? Helmet : null;
		public static bool IsCustomSlotItem(Item item) => false;
		public static bool IsValidPlayer(Player player) => player == Player.m_localPlayer && AllInOne.Settings.Ready;
		public class Slot
		{
			public Vector2i GridPosition => new(0, 1);
			public bool Active = true;
			public bool IsEquipmentSlot => true;
			public bool IsCustomSlot => false;
			public bool ItemFits(Item item) => Active && item.Helmet;
			public Item CacheItem() => PlayerInventory.Head;
		}
	}
}
namespace AllInOne.InventoryFeatures
{
	static class PlayerInventoryOperations
	{
		static Inventory Bag => Slots.PlayerInventory;
		public static IDisposable Batch() => null;
		public static bool IsPlacementValid(Item item) => item == Bag.Head || item == Bag.Source;
		public static bool Move(Item item, Vector2i pos)
		{
			if (Bag.Head != item || Bag.Source != null || pos.y != 0) return false;
			(Bag.Source, Bag.Head) = (item, null);
			return true;
		}
		public static bool MoveToSlot(Item item, Slots.Slot slot) => Swap(item, null);
		public static bool Swap(Item item, Item resident)
		{
			if (Bag.Source != item || Bag.Head != resident) return false;
			(Bag.Source, Bag.Head) = (resident, item);
			return true;
		}
	}
	static class ExtraUtilitySlots
	{
		public static bool EquipReplacing(Player player, Item item, Item resident)
		{
			player.Calls++;
			if (item.Broken) return false;
			player.Worn = item;
			return true;
		}
	}
}
