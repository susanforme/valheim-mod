using AllInOne;
using UnityEngine;

internal static class LineBoxChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var station = new GameObject();
        var fuel = new ItemDrop { gameObject = new() { name = "Wood" } };
        var source = new Container(-80, 5);
        var output = new Container(-100, 0);
        var distant = new Container(-15, 20);
        var unrelated = new Container(.1f, 9);
        var outside = new Container(3, 30);
        source.GetInventory().m_inventory[0].m_dropPrefab = fuel.gameObject;
        outside.GetInventory().m_inventory[0].m_dropPrefab = fuel.gameObject;
        var device = station.View.m_uid = new(32);
        var input = source.View.m_uid = new(33);
        var target = output.View.m_uid = new(34);
        var foreign = outside.View.m_uid = new(35);
        var plan = new LinePlan
        {
            Id = 1, Name = "Furnace", Anchor = device,
            Nodes = [device, input, target, foreign],
            Links = [new(input, device), new(device, target), new(foreign, device)],
            Boxes = [new() { Id = input, Item = "Wood", Reserve = 3 }, new() { Id = target }, new() { Id = foreign }]
        };
        ContainerScanner.All.AddRange([unrelated, distant]);
        ContainerScanner.Assigned[input] = source;
        ContainerScanner.Assigned[target] = output;
        ContainerScanner.Assigned[foreign] = outside;
        LineGraph.Replace([plan]);
        ProductionContainers Scan() => ProductionContainers.Nearby(station, .5f, false, true);
        ContainerScanner.Assigned.Remove(input);
        var waiting = Scan();
        check(LineDispatch.Needed == device && !waiting.Boxes.Contains(source),
            "An unloaded assigned chest must be serviced through the server.");
        ContainerScanner.Assigned[input] = source;
        source.View.Owner = false;
        LineDispatch.Needed = default;
        check(!Scan().Boxes.Contains(source) && LineDispatch.Needed == device,
            "A dedicated owner attempted client handoff instead of requesting remote supply.");
        source.View.Owner = true;
        check(LineBoxes.CanRequest(device, input, false, true) &&
            LineBoxes.CanRequest(device, target, true, true) &&
            !LineBoxes.CanRequest(device, unrelated.View.m_uid, false, true) &&
            !LineBoxes.CanRequest(device, input, true, true) &&
            LineBoxes.CanRequest(device, unrelated.View.m_uid, false, false) &&
            !LineBoxes.CanRequest(device, input, false, false), "Handoff used wrong direction, target or distance.");
        var searches = ContainerScanner.Searches;
        var boxes = Scan();
        check(ContainerScanner.LastRadius == .5f && ContainerScanner.Searches == searches + 1 &&
            boxes.Boxes.Count == 3 && boxes.Boxes.Contains(source) && boxes.Boxes.Contains(output) &&
            !boxes.Boxes.Contains(outside) && !boxes.Boxes.Contains(distant),
            "Remote links must not enlarge local search or reach other bases.");
        check(boxes.Boxes[0] == source && unrelated.Loads == 0 &&
            !ProductionContainers.Nearby(new(), 5, false).TryTake(source, "Wood", 0, out _),
            "Unlinked station or box bypassed explicit source.");
        check(!boxes.CanStore(unrelated) && !boxes.CanStore(source) && boxes.CanStore(output) &&
            boxes.TryStore(fuel, 1, false) && output.GetInventory().CountItems("Wood") == 1,
            "Output failed to use assigned chest.");
        var protectedStock = source.GetInventory().m_inventory[0];
        protectedStock.m_questItem = true;
        check(!boxes.TryTake(source, "Wood", 0, out _) && !boxes.TryLoadBatch(fuel, 1, null, 0, 0, false).Item1,
            "Loaded line station consumed quest stock.");
        protectedStock.m_questItem = false;
        protectedStock.m_equipped = true;
        check(!boxes.TryTake(source, "Wood", 0, out _) && !boxes.TryLoadBatch(fuel, 1, null, 0, 0, false).Item1,
            "Loaded line station consumed equipped stock.");
        protectedStock.m_equipped = false;
        check(boxes.TryTakeFuel(fuel, 0) && boxes.TryTake("Wood", 0, out _) &&
            unrelated.GetInventory().CountItems("Wood") == 9 && source.GetInventory().CountItems("Wood") == 3,
            "Explicit upstream must precede a closer unlinked chest.");
        check(boxes.TryTakeFuel(fuel, 0) && unrelated.GetInventory().CountItems("Wood") == 8 &&
            source.GetInventory().CountItems("Wood") == 3, "Reserve must trigger fallback without consuming reserved stock.");
        var second = plan.Copy();
        second.Id++;
        LineGraph.Replace([plan, second]);
        check(Scan().Boxes.Count == 3, "Shared lines duplicated assigned chests.");
        unrelated.Busy = true;
        second.Box(input).Item = "Coal";
        second.Box(input).Reserve = 0;
        second.Box(target).Input = false;
        plan.Paused = true;
        LineGraph.Replace([plan, second]);
        check(!Scan().TryTake("Wood", 0, out _) && !Scan().TryStore(fuel, 1, false),
            "A paused line bypassed a shared chest filter.");
        second.Box(input).Item = "Wood";
        second.Box(input).Output = false;
        LineGraph.Replace([plan, second]);
        check(!Scan().TryTakeFuel(fuel, 0), "Output-disabled chest supplied fuel.");
        second.Box(input).Output = true;
        second.Box(input).Reserve = 2;
        LineGraph.Replace([plan, second]);
        check(!Scan().TryLoadBatch(fuel, 2, null, 0, 0, false).Item1 &&
            Scan().TryLoadBatch(fuel, 1, null, 0, 0, false).Item1 &&
            source.GetInventory().CountItems("Wood") == 2, "Workshop batch bypassed source reserve.");
        second.Box(input).Reserve = 0;
        LineGraph.Replace([second]);
        source.Loaded = () => LineGraph.Replace([plan]);
        check(!Scan().TryTake("Wood", 0, out _) && source.GetInventory().CountItems("Wood") == 2,
            "A stale acquisition spent an item after pause.");
        source.Loaded = null;
        LineGraph.Replace([second]);
        WorldAccess.Permit = false;
        check(!Scan().TryTakeFuel(fuel, 0), "Explicit source bypassed ward.");
        WorldAccess.Permit = true;
        LineNetwork.Ready = false;
        check(!Scan().TryTakeFuel(fuel, 0), "Loading graph fell back to automatic chests.");
        LineNetwork.Ready = true;
        unrelated.Busy = false;
        var coal = new ItemDrop { gameObject = new() { name = "Coal" }, m_itemData = new() { m_name = "Coal" } };
        void Supply(Container box, string id, int count) => box.GetInventory().m_inventory.Add(
            new() { m_name = id, m_dropPrefab = new() { name = id }, m_stack = count });
        Supply(source, "Coal", 4);
        Supply(source, "TinOre", 2);
        Supply(unrelated, "TinOre", 5);
        Supply(unrelated, "Coal", 5);
        second.Box(input).Item = "Coal\nTinOre";
        second.Box(input).Reserve = 1;
        LineGraph.Replace([second]);
        boxes = Scan();
        check(boxes.TryTakeFuel(coal, 1) && boxes.TryTakeInOrder("TinOre", 1, out _) &&
            source.GetInventory().CountItems("Coal") == 3 && source.GetInventory().CountItems("TinOre") == 1 &&
            unrelated.GetInventory().CountItems("TinOre") == 5, "One chest must supply fuel and ore independently.");
        check(boxes.TryTakeInOrder("TinOre", 1, out _) && unrelated.GetInventory().CountItems("TinOre") == 4 &&
            boxes.TryTakeFuel(coal, 1) && source.GetInventory().CountItems("Coal") == 2,
            "Exhausting ore must not change the fuel source.");
        second.Box(input).Item = "Coal";
        second.Box(input).Reserve = 0;
        LineGraph.Replace([second]);
        check(Scan().TryTakeInOrder("TinOre", 0, out _) && unrelated.GetInventory().CountItems("TinOre") == 3 &&
            source.GetInventory().CountItems("TinOre") == 1, "Filter should fall back without bypassing the explicit box filter.");
        LineGraph.Replace([]);
        check(Scan().Boxes.SequenceEqual([unrelated]), "Removed links kept remote chests in range.");
        ContainerScanner.Assigned.Clear();
        ContainerScanner.All.Clear();
        ClosedLoop(check);
        Console.WriteLine("Explicit chest routes, direction, access, item filter, shared pause, stock and active revision checks passed.");
    }

    private static void ClosedLoop(Action<bool, string> check)
    {
        var kiln = new GameObject { name = "charcoal_kiln" };
        var smelter = new GameObject { name = "smelter" };
        var chest = new Container(-16, 4);
        var wood = chest.GetInventory().m_inventory[0];
        wood.m_dropPrefab = new() { name = "Wood" };
        var copper = new ItemDrop { gameObject = new() { name = "Copper" }, m_itemData = new() { m_name = "Copper" } };
        var k = kiln.View.m_uid = new(51);
        var s = smelter.View.m_uid = new(52);
        var c = chest.View.m_uid = new(53);
        var line = new LinePlan
        {
            Id = 9, Name = "Loop", Anchor = k, Nodes = [k, s, c],
            Links = [new(k, s), new(s, c), new(c, k)],
            Boxes = [new() { Id = c, Item = "Wood", Reserve = 2 }]
        };
        var packet = new ZPackage();
        line.Write(packet);
        LineGraph.Replace([LinePlan.Read(packet)]);
        ContainerScanner.Assigned[c] = chest;
        ProductionContainers Scan(GameObject device) => ProductionContainers.Nearby(device, 2, true, true, includeOpen: true);
        check(LineGraph.Connected(k, s) && LineGraph.Connected(s, c) && LineGraph.Connected(c, k) &&
            LineBoxes.At(k).Single() == c && LineBoxes.At(s).Single() == c, "Lost a direction of the shared chest loop.");
        for (int i = 1; i <= 2; i++)
        {
            check(Scan(kiln).TryTake("Wood", 0, out _) && Scan(smelter).TryStore(copper, 1, false) &&
                chest.GetInventory().CountItems("Wood") == 4 - i && chest.GetInventory().CountItems("Copper") == i,
                "Returning metal broke the next withdrawal or applied the wood filter to deposits.");
        }
        check(!Scan(kiln).TryTake("Wood", 0, out _) && !Scan(kiln).TryTake("Copper", 0, out _) &&
            !Scan(smelter).TryTake("Wood", 0, out _), "Loop ignored reserve, filter or direction.");
        chest.Busy = true;
        var blocked = Scan(smelter);
        check(blocked.Waiting && !blocked.TryStore(copper, 1, false) && chest.Saves == 4,
            "A busy shared chest must defer the outbox instead of dropping its contents.");
        chest.Busy = false;
        check(Scan(smelter).TryStore(copper, 1, false) && chest.GetInventory().CountItems("Copper") == 3,
            "Shared chest did not resume after the competing transfer.");
        ContainerScanner.Assigned.Clear();
        LineGraph.Replace([]);
    }
}
