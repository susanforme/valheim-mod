using AllInOne;
using AllInOne.Storage;
using AllInOne.InventoryFeatures.Recipes;
using Item = ItemDrop.ItemData;

internal static class KeptItemChecks
{
    internal static void Run(Player player, Action<bool, string> check)
    {
        var bag = player.GetInventory();
        var one = new Item { m_name = "$wood%\n1", m_stack = 2 };
        var two = one.Clone();
        two.m_quality++;
        var food = new Item { m_name = "$food" };
        bag.m_inventory.AddRange([one, two, food]);
        player.m_customData[SaveKeys.StackPreferences] = "F$wood\nS2,3";
        KeptItems.Toggle(player, one);
        check(KeptItems.Protects(bag, two) && !KeptItems.Protects(new Inventory(), two) &&
            !KeptItems.Protects(bag, food), "Protection must cover every quality in the character inventory only.");
        check(!AutomaticItems.Skip(bag, one.m_name), "Manual removal was blocked.");
        using (CraftingContext.Enter())
        {
            check(AutomaticItems.Skip(bag, one.m_name) && !AutomaticItems.Skip(bag, food.m_name) &&
                !AutomaticItems.Skip(new Inventory(), one.m_name), "Filtered the wrong material or inventory.");
        }
        AutomaticItems.StationScope.AllInOne_StartStation(player, [null, player, null], out var previous);
        check(AutomaticItems.Skip(bag, two.m_name), "Station input used kept stock.");
        AutomaticItems.StationScope.AllInOne_StartStation(player, [null, player, one], out var nested);
        check(!AutomaticItems.Skip(bag, one.m_name), "Explicit input was blocked.");
        AutomaticItems.StationScope.AllInOne_EndStation(nested);
        check(AutomaticItems.Skip(bag, two.m_name), "Lost the outer station selection scope.");
        AutomaticItems.StationScope.AllInOne_EndStation(previous);
        check(!AutomaticItems.Skip(bag, two.m_name), "Station filter leaked into manual operations.");
        KeptItems.Clear();
        KeptItems.AllInOne_LoadKeptItems(player);
        check(KeptItems.Protects(bag, one), "Lost a kept type after reload.");
        var later = one.Clone();
        bag.m_inventory.Add(later);
        bag.m_inventory.Remove(one);
        bag.m_inventory.Remove(two);
        KeptItems.AllInOne_InventoryChanged(player);
        check(KeptItems.Protects(bag, later), "Moving some stacks cleared protection for the remaining stack.");
        KeptItems.AllInOne_BeginSwap(new InventoryGrid { m_inventory = bag }, bag, out var moving);
        bag.m_inventory.Remove(later);
        KeptItems.AllInOne_InventoryChanged(player);
        bag.m_inventory.Add(one);
        KeptItems.AllInOne_EndSwap(moving);
        check(KeptItems.Protects(bag, one), "A swap temporarily emptied the slot and lost protection.");
        bag.m_inventory.Remove(one);
        KeptItems.AllInOne_InventoryChanged(player);
        bag.m_inventory.Add(one);
        check(!KeptItems.Protects(bag, one) && !player.m_customData.ContainsKey(SaveKeys.KeptItems) &&
            player.m_customData[SaveKeys.StackPreferences] == "F$wood\nS2,3", "Reacquired protection or changed favorites.");
        KeptItems.Restore(bag, one.m_name);
        check(KeptItems.Protects(bag, one), "Rejected transfer failed to restore returned goods.");
        KeptItems.Toggle(player, one);
        KeptItems.Toggle(player, food);
        var other = Player.Local = new Player();
        KeptItems.AllInOne_LoadKeptItems(other);
        check(!KeptItems.Any, "Kept items leaked between characters.");
        Player.Local = player;
        bag.m_inventory.Clear();
        KeptItems.AllInOne_LoadKeptItems(player);
        check(!KeptItems.Any && !player.m_customData.ContainsKey(SaveKeys.KeptItems), "Missing item survived load.");
        Console.WriteLine("Kept item types, independent favorites, swaps, loading and final removal passed.");
    }
}

namespace AllInOne.InventoryFeatures.Recipes
{
    static class CraftingContext
    {
        internal readonly struct Scope : IDisposable { public void Dispose() => IsActive = false; }
        internal static bool IsActive { get; private set; }
        internal static Scope Enter() { IsActive = true; return new Scope(); }
    }
}
