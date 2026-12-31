using AllInOne;
using AllInOne.InventoryFeatures.Storage;
using Item = ExtraSlots.ItemDrop.ItemData;

static class PickupTests
{
    static void CheckManualPickup(Inventory inventory)
    {
        var drop = new Item();
        var bag = new Inventory();
        var expected = new Vector2i(0, 1);
        inventory.OnAddItem = item =>
        {
            if (item != drop || ManualPickup.TryFindSlot(bag, out _) ||
                !ManualPickup.TryFindSlot(inventory, out var cell) || cell != expected ||
                ManualPickup.TryFindSlot(inventory, out _))
                throw new Exception("Manual pickup should select one player cell, never a bag cell");
            return cell.x >= 0;
        };
        foreach (var cell in new[] { new Vector2i(0, 1), new(0, 3), new(1, 3), new(0, 0), new(1, 0) })
        {
            expected = cell;
            if (!ManualPickup.AddItem(inventory, drop)) throw new Exception("Missing manual pickup cell");
            inventory.m_inventory.Add(new Item { m_gridPos = cell });
        }
        expected = new(-1, -1);
        if (ManualPickup.AddItem(inventory, drop)) throw new Exception("Manual pickup used a locked or reserved cell");
        inventory.m_inventory.Clear();
        inventory.OnAddItem = _ => true; // Merged entirely into an existing stack.
        if (!ManualPickup.AddItem(inventory, drop) || ManualPickup.TryFindSlot(inventory, out _))
            throw new Exception("Stack merge leaked pickup preference");
        inventory.OnAddItem = _ => throw new OperationCanceledException();
        try { ManualPickup.AddItem(inventory, drop); }
        catch (OperationCanceledException) { }
        if (ManualPickup.TryFindSlot(inventory, out _)) throw new Exception("Interrupted pickup affected subsequent transfers");
        inventory.OnAddItem = item => !ManualPickup.TryFindSlot(inventory, out _);
        AutomaticPickup.Current = (drop, null, new Vector2i(1, 3), 1);
        if (!ManualPickup.AddItem(inventory, drop)) throw new Exception("Manual placement overrode automatic pickup");
        AutomaticPickup.Current = default;
        inventory.OnAddItem = null;
        Console.WriteLine("Manual pickup order, stack merge, bag routing and interruption cleanup passed.");
    }

    internal static void Run()
    {
        var player = Player.m_localPlayer;
        var inventory = player.GetInventory();
        var items = inventory.m_inventory;
        items.Clear();
        CheckManualPickup(inventory);
        if (AutomaticPickup.FindSlot(inventory) != new Vector2i(0, 1))
            throw new Exception("Auto-pickup should start below the hotbar");
        items.Add(new Item { m_gridPos = new(0, 1) });
        if (AutomaticPickup.FindSlot(inventory) != new Vector2i(0, 3))
            throw new Exception("Skip locked cells and reserved rows");
        LightenedSlots.Active = true;
        var lightDrop = new Item { m_stack = 4 };
        items[0].m_stack = 10;
        if (!AutomaticPickup.CanAdd(inventory, lightDrop, -1) || AutomaticPickup.Weight(lightDrop, -1) != 1)
            throw new Exception("New stacks must use the destination row's weight");
        LightenedSlots.Active = false;
        items.Add(new Item { m_gridPos = new(0, 3) });
        if (AutomaticPickup.FindSlot(inventory) != new Vector2i(1, 3))
            throw new Exception("Fill ordinary cells left to right");
        items.Add(new Item { m_gridPos = new(1, 3) });
        if (AutomaticPickup.FindSlot(inventory) != new Vector2i(0, 0))
            throw new Exception("Only use the hotbar when regular cells are occupied");

        items.Clear();
        var bag = new Inventory();
        foreach (var type in new[] { Item.ItemType.Material, Item.ItemType.Consumable, Item.ItemType.Ammo, Item.ItemType.Helmet })
        {
            var ground = new Item { m_shared = new() { m_itemType = type }, m_dropPrefab = new object() };
            var owned = new Item { m_shared = ground.m_shared, m_dropPrefab = ground.m_dropPrefab };
            bool eligible = type != Item.ItemType.Helmet;
            if (AutomaticPickup.Allowed(player, ground)) throw new Exception($"Unowned {type} must stay on ground");
            items.Add(owned);
            if (AutomaticPickup.Allowed(player, ground) != eligible) throw new Exception($"Inventory match for {type}");
            items.Clear();
            bag.m_inventory.Add(owned);
            BackpackAccess.Equipped = bag;
            if (AutomaticPickup.Allowed(player, ground) != eligible) throw new Exception($"Equipped bag match for {type}");
            owned.m_stack = 0;
            if (AutomaticPickup.Allowed(player, ground)) throw new Exception("An empty stack cannot qualify");
            owned.m_stack = 1;
            owned.m_dropPrefab = new object();
            if (AutomaticPickup.Allowed(player, ground)) throw new Exception("A shared name cannot override prefab identity");
            BackpackAccess.Equipped = null;
            bag.m_inventory.Clear();
        }

        var drop = new Item { m_stack = 4 };
        var coins = new Item { m_stack = 4 };
        coins.m_shared.m_name = "$item_coins";
        InventoryInteraction.Player_AutoPickup_PreventAutoPickupInExtraSlots.preventAddItem = false;
        if (!AutomaticPickup.Allowed(player, coins) || !AutomaticPickup.CanAdd(inventory, coins, -1) ||
            AutomaticPickup.Weight(coins, -1) != 0 || !ManualPickup.AddItem(inventory, coins) ||
            items.Count != 1 || items[0].m_gridPos != Slots.CoinSlot.GridPosition || items[0].m_stack != 4)
            throw new Exception("First coin pickup should fill the empty coin slot");
        items[0].m_stack = 8;
        items.Insert(0, new Item { m_shared = coins.m_shared, m_stack = 3, m_gridPos = new(0, 1) });
        if (!AutomaticPickup.CanAdd(inventory, coins, -1) || AutomaticPickup.Weight(coins, -1) != 2)
            throw new Exception("Only coins merged into the coin slot should be weightless");
        inventory.RefuseCell = new(0, 1);
        if (ManualPickup.AddItem(inventory, coins) || items[1].m_stack != 8 || items[0].m_stack != 3 || coins.m_stack != 4)
            throw new Exception("Failed overflow must leave both stacks and the drop unchanged");
        inventory.RefuseCell = null;
        AutomaticPickup.Current = default;
        if (!ManualPickup.AddItem(inventory, coins) || items[1].m_stack != 10 || items[0].m_stack != 5 ||
            !AutomaticPickup.CanAdd(inventory, coins, -1) || AutomaticPickup.Weight(coins, -1) != 4)
            throw new Exception("Manual pickup should fill coin slot before an earlier ordinary stack");
        InventoryInteraction.Player_AutoPickup_PreventAutoPickupInExtraSlots.preventAddItem = true;
        items.Clear();
        items.Add(new Item { m_stack = 8, Quick = true });
        if (!AutomaticPickup.Allowed(player, drop) || !AutomaticPickup.CanAdd(inventory, drop, -1) || AutomaticPickup.Weight(drop, -1) != 3 || items[0].m_stack != 8 || drop.m_stack != 4)
            throw new Exception("Two discounted units plus two regular units without mutating the drop");
        items[0].m_quality++;
        if (!AutomaticPickup.CanAdd(inventory, drop, -1) || AutomaticPickup.Weight(drop, -1) != 4) throw new Exception("No discount from incompatible stacks");
        AdventureBackpacks.Extensions.PlayerExtensions.Equipped.Item = new Item { Quick = true };
        foreach (float multiplier in new[] { .25f, 3f })
        {
            AdventureBackpacks.Assets.BackpackDefinition.Multiplier = multiplier;
            if (!AutomaticPickup.CanAdd(inventory, drop, -1) || AutomaticPickup.Weight(drop, -1) != 2f * multiplier)
                throw new Exception("Apply backpack contents multiplier and bag slot factor exactly once");
        }
        AdventureBackpacks.Extensions.PlayerExtensions.Equipped.Item = null;
        items.Clear();
        foreach (int y in new[] { 0, 1, 3 })
            for (int x = 0; x < 2; x++) items.Add(new Item { m_gridPos = new(x, y), m_stack = 10 });
        if (AutomaticPickup.CanAdd(inventory, drop, -1)) throw new Exception("Blocked extra slots must stay empty");
        items[0].m_stack = 9;
        if (AutomaticPickup.CanAdd(inventory, drop, -1) || items[0].m_stack != 9)
            throw new Exception("One spare unit cannot take an entire four-unit drop");
        items[0].m_stack = 10;
        InventoryInteraction.Player_AutoPickup_PreventAutoPickupInExtraSlots.preventAddItem = false;
        if (!AutomaticPickup.CanAdd(inventory, drop, -1) || AutomaticPickup.Weight(drop, -1) != 2)
            throw new Exception("Quick slot discount for new stacks");
        Console.WriteLine("Automatic pickup order, carried item filter, gear exclusion and projected stack weight passed.");
    }
}

namespace AllInOne
{
    static partial class SlotLock { public static bool IsLocked(Vector2i cell) => cell == new Vector2i(1, 1); }
    static class EquipmentRow { public static InventoryLayout Layout(Inventory inventory) => new(5, 1, 3, 1); }
    static class InventoryInteraction
    {
        public static class Player_AutoPickup_PreventAutoPickupInExtraSlots { public static bool preventAddItem = true; }
    }
}
namespace AllInOne.InventoryFeatures.Storage
{
    static class BackpackAccess
    {
        internal static Inventory Equipped;
        public static bool TryInventory(Player p, bool on, out Inventory inv) { inv = Equipped; return on && inv != null; }
    }
    static class StoreToBackpack
    {
        public static bool ShouldStoreToBackpack(Player p, Item item, out Inventory inv)
        {
            inv = new Inventory();
            return AdventureBackpacks.Extensions.PlayerExtensions.Equipped.Item != null;
        }
    }
}
namespace ExtraSlots
{
    readonly record struct Vector2i(int x, int y);
    partial class Inventory
    {
        public Func<Item, bool> OnAddItem;
        public bool AddItem(Item item) => OnAddItem(item);
        public Vector2i? RefuseCell;
        public bool AddItem(Item item, int count, int x, int y)
        {
            var pos = new Vector2i(x, y);
            if (RefuseCell == pos) return false;
            if (GetItemAt(x, y) is { } previous) previous.m_stack += count;
            else
            {
                item.m_gridPos = pos;
                item.InCoinSlot = pos == Slots.CoinSlot.GridPosition;
                m_inventory.Add(item);
            }
            return true;
        }
        public List<Item> GetAllItems() => m_inventory;
        public int GetWidth() => 2;
        public int GetHeight() => 6;
        public bool TopFirst(Item item) => false;
        public Vector2i FindEmptySlot(bool topFirst) => new(0, 0);
        public bool HaveEmptySlot() => true;
        public bool CanAddItem(Item item, int stack) => true;
        public Item GetItemAt(int x, int y) => m_inventory.Find(item => item.m_gridPos == new Vector2i(x, y));
    }
    static partial class ItemDrop
    {
        public partial class ItemData
        {
            public enum ItemType { Material, Consumable, Ammo, Helmet }
            public class SharedData { public ItemType m_itemType; public string m_name = "resource"; public int m_maxStackSize = 10; }
            public SharedData m_shared = new();
            public int m_worldLevel = 0, m_quality = 1;
            public object m_dropPrefab = null;
            public Dictionary<string, string> m_customData = new();
            public bool m_cheated;
            public Item Clone() => (Item)MemberwiseClone();
            public bool IsEquipable() => m_shared.m_itemType is ItemType.Ammo or ItemType.Helmet;
            public float GetWeight(int stack = -1) => stack < 0 ? m_stack : stack;
        }
    }
}

namespace AdventureBackpacks.Assets
{
    static class BackpackDefinition
    {
        internal static float Multiplier;
        internal class Definition { public Definition WeightMultiplier => this; public float Value => Multiplier; }
        internal static bool TryGetBackpackItem(this Item item, out Definition definition) { definition = new(); return true; }
    }
}
namespace AdventureBackpacks.Extensions
{
    static class PlayerExtensions
    {
        internal class Bag { public Item Item; }
        internal static Bag Equipped = new();
        internal static Bag GetEquippedBackpack(this Player player) => Equipped;
    }
}
