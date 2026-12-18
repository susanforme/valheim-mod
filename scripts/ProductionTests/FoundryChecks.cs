using AllInOne;
using ValheimWorks;
using UnityEngine;

internal static class FoundryChecks
{
    internal static void Run(Action<bool,string> check)
    {
        // Every legacy hopper combination must either be full or accept exactly one more cast.
        for (int c = 0; c <= Batch.CopperMax; c++)
        for (int t = 0; t <= Batch.TinMax; t++)
        {
            var old = Batch.Read(new Batch { Copper = c, Tin = t, Started = 7 }.Pack());
            var need = old.NextCharge;
            int before = old.Available;
            bool accepted = old.Add(need.Copper, need.Tin, false, 12);
            check(accepted == (before < 20) && old.Available == before + (accepted ? 1 : 0), "Wrong charge capacity.");
            if (accepted)
                check(old.Started == (before == 0 ? 12 : 7) && need.Copper <= 2 && need.Tin <= 1 &&
                    (c != 2*t || need == (2,1)), "Changed batch time or ignored existing ingots.");
        }
        var batch = new Batch();
        check(batch.Add(1, 1, false, 1) && !batch.Working && batch.NeedCopper == 1 && batch.NeedTin == 0, "Manual input must count.");
        check(batch.Add(1, 0, true, 200) && batch.Started == 200, "Idle time credited.");
        batch.Advance(209, 10);
        check(batch.Bronze == 0 && batch.Marked, "Early output or lost provenance.");
        batch.Advance(210, 10);
        batch.Advance(210, 10);
        check(batch.Bronze == 1 && batch.Copper == 0 && batch.Tin == 0, "Duplicate settlement.");
        batch.Drain(212);
        check(!batch.Marked && batch.Add(40, 20, false, 212) && !batch.Add(1, 0, false, 213), "Incorrect capacity.");
        batch.Advance(100000, 10);
        check(batch.Bronze == 20 && batch.Add(2, 1, false, 100000) && !batch.Working, "Full output must stall.");
        batch.Drain(100005);
        check(batch.Working && batch.Started == 100005, "Blocked time counted.");
        batch.Advance(100, 10);
        check(batch.Started == 100 && batch.Bronze == 0, "Clock rollback.");

        var random = new Random(157);
        long now = 63000000000;
        int copperIn = 0, tinIn = 0, outCount = 0;
        batch = default;
        for (int i = 0; i < 100000; i++)
        {
            now += random.Next(5);
            batch.Advance(now, random.Next(1, 50));
            if (random.Next(9) == 0)
            {
                outCount += batch.Bronze;
                batch.Drain(now);
            }
            int c = random.Next(3), t = random.Next(2);
            if (batch.Add(c, t, i % 13 == 0, now)) { copperIn += c; tinIn += t; }
            var saved = Batch.Read(batch.Pack());
            check(saved.Equals(batch) && saved.Copper <= 40 && saved.Tin <= 20 && saved.Bronze <= 20 &&
                copperIn == 2 * (outCount + saved.Bronze) + saved.Copper &&
                tinIn == outCount + saved.Bronze + saved.Tin, "Conservation or save/load failed.");
            batch = saved;
        }

        var copper = new ItemDrop { m_itemData = new() { m_name = "Copper" } };
        var tin = new ItemDrop { m_itemData = new() { m_name = "Tin" } };
        ItemDrop.ItemData Stack(ItemDrop type, int n, bool cheat = false) =>
            new() { m_name = type.m_itemData.m_name, m_dropPrefab = type.gameObject, m_stack = n, m_cheated = cheat };
        var station = new Component();
        var a = new Container(1,0);
        var b = new Container(2,0);
        ContainerScanner.All.AddRange([a,b]);
        var left = a.GetInventory();
        var right = b.GetInventory();
        ProductionContainers Scan() => ProductionContainers.ForWorkshop(station, 5);
        left.m_inventory = [Stack(copper, 2), Stack(copper, 1, true)];
        right.m_inventory = [Stack(tin, 1)];
        check(!Scan().TryLoadBatch(copper, 2, tin, 1, 1, true).Item1 && left.CountItems("Copper") == 3 && a.Saves == 0, "Missing tin took copper.");
        right.m_inventory = [Stack(tin, 2)];
        b.Open = true;
        check(!Scan().TryLoadBatch(copper, 2, tin, 1, 0, true).Item1, "Open chest.");
        b.Open = false;
        b.Access = false;
        check(!Scan().TryLoadBatch(copper, 2, tin, 1, 0, true).Item1, "Private chest.");
        b.Access = true;
        b.Loaded = () => a.View.OwnerRevision++;
        check(!Scan().TryLoadBatch(copper, 2, tin, 1, 1, true).Item1 && left.CountItems("Copper") == 3, "Ownership race.");
        b.Loaded = () => station.gameObject.View.OwnerRevision++;
        check(!Scan().TryLoadBatch(copper, 2, tin, 1, 1, true).Item1 && right.CountItems("Tin") == 2, "Station changed owner.");
        b.Loaded = null;
        left.m_inventory = [Stack(copper,1),Stack(copper,2,true)];
        check(Scan().TryLoadBatch(copper, 2, tin, 1, 1, true) == (true,true) &&
            a.Saves == 1 && b.Saves == 1 && left.CountItems("Copper") == 1 && right.CountItems("Tin") == 1, "Split stacks / per-chest reserve.");
        left.m_inventory.Add(Stack(tin,1));
        right.m_inventory.Add(Stack(copper,2));
        check(!Scan().TryLoadBatch(copper, 2, tin, 1, 1, true).Item1 &&
            Scan().TryLoadBatch(copper, 2, tin, 1, 1, false).Item1, "Shared reserve differs from per-chest reserve.");
        left.m_inventory = [Stack(copper,2), Stack(tin,1)];
        int savedBefore = a.Saves;
        check(Scan().TryLoadBatch(copper, 2, tin, 1, 0, true).Item1 && a.Saves == savedBefore + 1 &&
            left.m_inventory.Count == 0, "Single chest should save once.");
        check(Scan().TryLoadBatch(copper, 0, tin, 1, 0, true).Item1, "Failed to top up manual batch.");
        ContainerScanner.All.Clear();
        ContainerScanner.Searches = 0;
        Console.WriteLine("Foundry checks passed, including 100,000 save/load and conservation steps.");
    }
}
