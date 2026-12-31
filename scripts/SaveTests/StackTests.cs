using System.Reflection;

static class StackTests
{
    internal static void Run()
    {
        var patch = typeof(InventoryPreventStackAll).GetNestedType("Inventory_StackAll_PreventStackingItemsFromSlots", BindingFlags.NonPublic);
        var flags = BindingFlags.NonPublic | BindingFlags.Static;
        var prefix = patch.GetMethod("Prefix", flags);
        var postfix = patch.GetMethod("Postfix", flags);
        var finalizer = patch.GetMethod("Finalizer", flags);
        foreach (bool interrupted in new[] { true, false })
        {
            var locked = new ItemDrop.ItemData { Locked = true };
            var quick = new ItemDrop.ItemData { Quick = true };
            var both = new ItemDrop.ItemData { Quick = true, Locked = true };
            var plain = new ItemDrop.ItemData();
            var kept = new ItemDrop.ItemData { Kept = true };
            var inventory = Slots.PlayerInventory;
            inventory.m_inventory = [locked, quick, plain, both, kept];
            var args = Array.ConvertAll(prefix.GetParameters(), p => p.Name switch {
                "fromInventory" => (object)inventory, "__state" => null, "__runOriginal" => true, _ => throw new Exception(p.Name) });
            prefix.Invoke(null, args);
            if (!inventory.m_inventory.SequenceEqual([plain])) throw new Exception("StackAll must protect locked and dedicated slots together");
            var state = args[Array.FindIndex(prefix.GetParameters(), p => p.Name == "__state")];
            if (!interrupted)
            {
                inventory.m_inventory.Remove(plain);
                postfix.Invoke(null, [state]);
            }
            finalizer.Invoke(null, [state]);
            if (PlayerInventoryOperations.Depth != 0 || !inventory.m_inventory.SequenceEqual(interrupted ? new[] {locked,quick,plain,both,kept} : new[] {locked,quick,both,kept}))
                throw new Exception("StackAll must restore excluded items exactly once, even on interruption");
        }
        Console.WriteLine("Shared StackAll exclusions and interruption recovery passed.");
    }
}
namespace AllInOne.Storage
{
    static class KeptItems { public static bool Protects(Inventory inventory, ItemDrop.ItemData item) => item.Kept; }
}
namespace AllInOne
{
    static partial class SlotLock { public static bool IsLocked(Inventory inventory, ItemDrop.ItemData item) => item.Locked; }
}
namespace ExtraSlots
{
    partial class Inventory
    {
        public bool m_temoraryInventory { get; set; }
        public void UpdateTotalWeight() {}
        public List<ItemDrop.ItemData> m_inventory = [];
        public List<ItemDrop.ItemData> GetHotbar() => [];
    }
    static partial class ItemDrop { public partial class ItemData { public bool Locked, Quick, Kept, InCoinSlot; public int m_stack = 2; public Vector2i m_gridPos = new(0, 3); } }
    partial class Player
    {
        public static Player m_localPlayer = new();
        public bool IsItemEquiped(ItemDrop.ItemData item) => false;
        public Inventory GetInventory() => Slots.PlayerInventory;
    }
    class PlayerInventoryOperations : IDisposable
    {
        public static int Depth;
        public static IDisposable Batch(Inventory inventory) { Depth++; return new PlayerInventoryOperations(); }
        public static void MarkChanged(Inventory inventory) {}
        public void Dispose() => Depth--;
    }
    static class Slots
    {
        public static Inventory PlayerInventory = new();
        public static bool CoinEnabled = true;
        public static Slot CoinSlot = new() { IsCoinSlot = true };
        public static Slot GetItemSlot(ItemDrop.ItemData item) => item.InCoinSlot ? new() { IsCoinSlot = true } : item.Quick ? new() : null;
        public static bool TryFindEmptyQuickSlot(out Slot slot) { slot = new(); return true; }
        public static bool TryFindFreeSlotForItem(ItemDrop.ItemData item, out Slot slot) { slot = null; return false; }
        public static void ClearCachedItems() {}
        public class Slot
        {
            public Vector2i GridPosition => IsCoinSlot ? new(1, 5) : new(0, 5);
            public bool IsCoinSlot;
            public bool IsActive => !IsCoinSlot || CoinEnabled;
            public bool ItemFits(ItemDrop.ItemData item) => IsActive && (!IsCoinSlot || item.m_shared.m_name == "$item_coins");
            public bool IsQuickSlot => !IsCoinSlot;
            public bool IsEquipmentSlot => false;
            public bool IsMiscSlot => false;
            public bool IsAmmoSlot => false;
            public bool IsFoodSlot => false;
        }
    }
    class ExtraSlots
    {
        public static void LogDebug(string message) {}
        public bool Value => true;
        public static Weight itemWeightFactorQuickSlots = new(), itemWeightFactorEquipmentSlots = new(), itemWeightFactorAmmoSlots = new(), itemWeightFactorFoodSlots = new(), itemWeightFactorMiscSlots = new();
        public class Weight { public float Value => .5f; }
        public static ExtraSlots hotbarPreventStackAll = new(), quickSlotsPreventStackAll = new(), equipmentSlotsPreventStackAll = new(), miscSlotsPreventStackAll = new(), ammoSlotsPreventStackAll = new(), foodSlotsPreventStackAll = new();
    }
}
