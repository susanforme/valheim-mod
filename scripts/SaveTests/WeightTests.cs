using AllInOne;
using System.Reflection;

static class WeightTests
{
    internal static void Run()
    {
        var compute = typeof(Patch_ItemWeight).GetMethod("AllInOne_CarriedWeight", BindingFlags.Static | BindingFlags.NonPublic);
        foreach (var (player, quick, light, count, expected) in new[] {
            (false, true, false, -1, 14f), (true, true, false, -1, 7f),
            (true, true, true, -1, 3.5f), (true, false, false, 1, 12f) })
        {
            SlotWeight.Prefix(player ? Slots.PlayerInventory : new Inventory(), out var previous);
            SlotWeight.Prefix(new Inventory(), out var nested);
            if (SlotWeight.InPlayerInventory || nested != player) throw new Exception("Container contents cannot use character slot factors");
            SlotWeight.Finalizer(nested);
            LightenedSlots.Active = light;
            BackpackRuntime.Calls = 0;
            object[] args = [new ItemDrop.ItemData { Quick = quick }, count, 6f];
            compute.Invoke(null, args);
            SlotWeight.Finalizer(previous);
            if (SlotWeight.InPlayerInventory) throw new Exception("Must release weight context");
            if ((float)args[2] != expected || BackpackRuntime.Calls != 1)
                throw new Exception("Apply unit adjustment, contents and one slot factor in order");
        }
        var coins = new ItemDrop.ItemData { InCoinSlot = true };
        coins.m_shared.m_name = "$item_coins";
        void CheckCoins(float expected, bool player = true)
        {
            SlotWeight.Prefix(player ? Slots.PlayerInventory : new Inventory(), out var prior);
            object[] args = [coins, -1, 6f];
            try { compute.Invoke(null, args); }
            finally { SlotWeight.Finalizer(prior); }
            if ((float)args[2] != expected) throw new Exception("Weight exemption must be confined to a valid player coin slot");
        }
        CheckCoins(0);
        CheckCoins(14, false);
        Slots.CoinEnabled = false;
        CheckCoins(14);
        Slots.CoinEnabled = true;
        coins.InCoinSlot = false;
        CheckCoins(14);
        coins.InCoinSlot = true;
        coins.m_shared.m_name = "other";
        CheckCoins(14);
        Console.WriteLine("Inventory, coin slot and backpack weight precedence passed.");
    }
}
namespace AllInOne
{
    static class InventorySize { public static float WeightAdjustment(ItemDrop.ItemData item) => 2f; }
    static class BackpackRuntime
    {
        public static int Calls;
        public static float WithContents(ItemDrop.ItemData item, float adjusted)
        {
            Calls++;
            if (adjusted is not (8f or 10f)) throw new Exception("Adjust base weight before contents");
            return adjusted + 4f;
        }
    }
}
namespace AllInOne.InventoryFeatures
{
    static class LightenedSlots
    {
        public static bool Active;
        public static bool IsRowAffected(int row) => Active && row == 3;
        public static float WeightFactor => .25f;
    }
}
