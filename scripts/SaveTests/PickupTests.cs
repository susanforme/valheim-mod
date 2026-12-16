using AllInOne;
using Item = ExtraSlots.ItemDrop.ItemData;

static class PickupTests
{
    internal static void Run()
    {
        var player = Player.m_localPlayer;
        var inventory = player.GetInventory();
        var items = inventory.m_inventory;
        items.Clear();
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

        var gear = new Item { m_shared = new() { m_itemType = Item.ItemType.Helmet, m_name = "helm" } };
        var ammo = new Item { m_shared = new() { m_itemType = Item.ItemType.Ammo } };
        if (AutomaticPickup.Allowed(player, gear) || !AutomaticPickup.Allowed(player, ammo))
            throw new Exception("Unowned equipment must remain on ground, ammunition must stay eligible");
        items.Add(new Item { m_shared = gear.m_shared });
        if (!AutomaticPickup.Allowed(player, gear)) throw new Exception("Matching equipment is eligible");
        items[^1].m_dropPrefab = new object();
        gear.m_dropPrefab = new object();
        if (AutomaticPickup.Allowed(player, gear)) throw new Exception("A shared name cannot override prefab identity");

        items.Clear();
        var drop = new Item { m_stack = 4 };
        items.Add(new Item { m_stack = 8, Quick = true });
        if (!AutomaticPickup.CanAdd(inventory, drop, -1) || AutomaticPickup.Weight(drop, -1) != 3 || items[0].m_stack != 8 || drop.m_stack != 4)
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
        Console.WriteLine("Automatic pickup order, equipment filter and projected stack weight passed.");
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
    static class BackpackAccess { public static bool TryInventory(Player p, bool on, out Inventory inv) { inv = null; return false; } }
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
        public List<Item> GetAllItems() => m_inventory;
        public int GetWidth() => 2;
        public bool HaveEmptySlot() => true;
        public bool CanAddItem(Item item, int stack) => true;
        public Item GetItemAt(int x, int y) => m_inventory.Find(item => item.m_gridPos == new Vector2i(x, y));
    }
    static partial class ItemDrop
    {
        public partial class ItemData
        {
            public enum ItemType { Material, Ammo, Helmet }
            public class SharedData { public ItemType m_itemType; public string m_name = "resource"; public int m_maxStackSize = 10; }
            public SharedData m_shared = new();
            public int m_worldLevel = 0, m_quality = 1;
            public object m_dropPrefab = null;
            public bool IsEquipable() => m_shared.m_itemType != ItemType.Material;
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
