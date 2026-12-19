using AllInOne;
using UnityEngine;
using BatchChoice = (ItemDrop Product, int Amount, (ItemDrop Item, int Count)[] Inputs, int Quality);

internal static class WorkshopChecks
{
    internal static void Run(Action<bool, string> check)
    {
        static ItemDrop Item(string name) => new() { gameObject = new() { name = name }, m_itemData = new() { m_name = name } };
        static ItemDrop.ItemData Stack(ItemDrop type, int n, int quality = 1, bool marked = false) => new()
        {
            m_name = type.m_itemData.m_name, m_dropPrefab = type.gameObject, m_stack = n, m_quality = quality, m_cheated = marked
        };

        var station = new Component();
        var a = new Container(1, 0);
        var b = new Container(2, 0);
        var c = new Container(3, 0);
        ContainerScanner.All.AddRange([a, b, c]);
        var left = a.GetInventory();
        var middle = b.GetInventory();
        var right = c.GetInventory();
        ProductionContainers Scan() => ProductionContainers.ForWorkshop(station, 5);

        station.gameObject.View.GetZDO().Set(SaveKeys.StationTarget, "mill");
        check(Scan().Boxes.SequenceEqual([a]), "Pipeline chest reached outside its base.");
        station.gameObject.View.GetZDO().Set(SaveKeys.StationTarget, "");
        var dough = Item("BreadDough");
        var flour = Item("BarleyFlour");
        BatchChoice[] knead = [(dough, 2, [(flour, 10)], 0)];
        (int Index, bool Marked) Input(BatchChoice[] recipe, int limit = 0, int reserve = 0) =>
            Scan().TryLoadWorkshop(recipe, reserve, true, limit, null, 0);
        ContainerScanner.All.Clear();
        check(Input([(dough, 2, [], 0)]).Index == 0 && Input(knead).Index < 0, "Direct-only recipe or unpaid batch");
        ContainerScanner.All.AddRange([a,b,c]);
        left.m_inventory = [Stack(flour, 20)];
        right.m_inventory = [Stack(dough, 99)];
        check(Input(knead, 100).Index == -1 && a.Loads == 0, "99 + 2 exceeds the product limit.");
        right.m_inventory[0].m_stack = 98;
        check(Input(knead, 100).Index == 0 && left.CountItems("BarleyFlour") == 10, "Missing exact stock replenishment.");
        a.Loaded = () => right.m_inventory[0].m_stack = 100;
        check(Input(knead, 100).Index == -1 && left.CountItems("BarleyFlour") == 10, "Stock changed during acquisition.");
        a.Loaded = null;
        check(Input(knead).Index == 0 && left.m_inventory.Count == 0, "Zero threshold should be unlimited.");

        var copper = Item("Copper");
        var tin = Item("Tin");
        var bronze = Item("Bronze");
        left.m_inventory = [Stack(copper, 2), Stack(tin, 1)];
        right.m_inventory = [Stack(bronze, 1)];
        check(!Scan().TryLoadBatch(copper, 2, tin, 1, 0, true, bronze, 1).Item1 &&
            Scan().TryLoadBatch(copper, 2, tin, 1, 0, true, bronze, 0).Item1, "Bronze threshold or unlimited mode.");

        var honey = Item("Honey");
        var berry = Item("Raspberry");
        var thistle = Item("Thistle");
        var coal = Item("Coal");
        var mead = Item("MeadBase");
        BatchChoice[] brew = [(mead, 1, [(honey, 10), (berry, 2), (thistle, 1), (coal, 1)], 0)];
        left.m_inventory = [Stack(honey, 5), Stack(honey, 6, marked: true), Stack(berry, 2)];
        middle.m_inventory = [Stack(berry, 2), Stack(thistle, 2)];
        right.m_inventory = [Stack(coal, 1)];
        int loads = a.Loads, saves = a.Saves;
        check(Input(brew, reserve: 1).Index == -1 && a.Loads == loads, "Incomplete batch acquired a chest.");
        right.m_inventory.Add(Stack(coal, 1));
        c.Loaded = () => left.m_inventory[2].m_stack = 1;
        check(Input(brew, reserve: 1).Index == -1 && left.CountItems("Honey") == 11 && a.Saves == saves, "Reserve revoked.");
        c.Loaded = () => b.Access = false;
        left.m_inventory[2].m_stack = 2;
        check(Input(brew, reserve: 1).Index == -1 && middle.CountItems("Thistle") == 2 && a.Saves == saves, "Access revoked.");
        b.Access = true;
        c.Loaded = null;
        check(Input(brew, reserve: 1) == (0, true) && left.CountItems("Honey") == 1 && left.CountItems("Raspberry") == 1 &&
            middle.CountItems("Raspberry") == 1 && middle.CountItems("Thistle") == 1 && right.CountItems("Coal") == 1 &&
            a.Saves == saves + 1 && b.Saves == 1 && c.Saves == 1, "Four ingredients must commit together and save once per chest.");
        check(Input([(mead, 1, [(honey, 1), (honey, 1)], 0)]).Index == -1 && left.CountItems("Honey") == 1,
            "Duplicate requirements reused the same stack.");

        var fish1 = Item("Fish1");
        var fish2 = Item("Fish2");
        var raw = Item("FishRaw");
        BatchChoice[] options = [(raw, 7, [(fish1, 1)], 5), (raw, 3, [(fish2, 1)], 1), (raw, 2, [(fish1, 1)], 1)];
        int Fish(string allowed, int max = 1, int limit = 0, int reserve = 0) =>
            Scan().TryLoadWorkshop(options, reserve, true, limit, [allowed], max).Index;
        var trophy = Stack(fish1, 1, 5);
        left.m_inventory = [trophy, Stack(fish1, 1)];
        middle.m_inventory = [Stack(fish2, 1)];
        right.m_inventory = [Stack(raw, 98)];
        check(Fish("", 5) == -1 && Fish("*", 0) == -1 && Fish("Fish3", 1) == -1, "Fish whitelist or quality bypass.");
        check(Fish("Fish1", 1, 100, 1) == -1, "Trophy counted as an ordinary fish for reserve.");
        check(Fish("*", 5, 100) == 2 && left.m_inventory.SequenceEqual([trophy]), "Use the quality and exact yield of the selected fish.");
        check(Fish("Fish1") == -1 && Fish("*", 5) == 1 && left.m_inventory.SequenceEqual([trophy]), "Low qualities should go first.");
        check(Fish("*", 1) == -1 && Fish("Fish2", 5) == -1 && Fish("Fish1", 5) == 0, "Species/quality restriction.");
        left.m_inventory = [Stack(fish1, 1)];
        a.Loaded = () => left.m_inventory[0].m_quality = 5;
        check(Fish("*") == -1 && left.m_inventory.Count == 1, "A chest refresh substituted a trophy.");
        ProductionContainers.ResetWorkshop();
        a.Loaded = null;
        left.m_inventory = [Stack(fish1, 1)];
        check(Fish("Fish1") == 2, "Recipe index not restored after a session reset.");
        ProductionContainers.ResetWorkshop();
        ContainerScanner.All.Clear();
        ContainerScanner.Searches = 0;
        Console.WriteLine("Workshop batches, complete yield limits, remote refresh, fish species and trophy protection passed.");
    }
}
