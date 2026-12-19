using AllInOne;
using UnityEngine;

internal static class LineBoxChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var station = new GameObject();
        var fuel = new ItemDrop { gameObject = new() { name = "Wood" } };
        var source = new Container(1, 5);
        var output = new Container(1.5f, 0);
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
        ContainerScanner.All.AddRange([unrelated, source, output, outside]);
        LineGraph.Replace([plan]);
        ProductionContainers Scan() => ProductionContainers.Nearby(station, .5f, false, true);
        check(LineBoxes.CanRequest(device, input, false, true) &&
            !LineBoxes.CanRequest(device, input, true, true) &&
            !LineBoxes.CanRequest(device, unrelated.View.m_uid, false, false) &&
            !LineBoxes.CanRequest(device, input, false, false), "Handoff used wrong direction, target or distance.");
        var boxes = Scan();
        check(boxes.Boxes.Contains(source) && !boxes.Boxes.Contains(outside), "Line range leaked into another base.");
        check(!boxes.TryTake(unrelated, "Wood", 0, out _) && unrelated.Loads == 0 &&
            !ProductionContainers.Nearby(new(), 5, false).TryTake(source, "Wood", 0, out _),
            "Unlinked station or box bypassed explicit source.");
        check(!boxes.CanStore(unrelated) && !boxes.CanStore(source) && boxes.CanStore(output) &&
            boxes.TryStore(fuel, 1, false) && output.GetInventory().CountItems("Wood") == 1,
            "Output failed to use assigned chest.");
        check(boxes.TryTakeFuel(fuel, 0) && boxes.TryTake("Wood", 0, out _) &&
            !boxes.TryTake("Wood", 0, out _) && source.GetInventory().CountItems("Wood") == 3,
            "Shared automation or fuel consumption ignored chest reserve.");
        var second = plan.Copy();
        second.Id++;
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
        LineGraph.Replace([]);
        ContainerScanner.All.Clear();
        Console.WriteLine("Explicit chest routes, direction, access, item filter, shared pause, stock and active revision checks passed.");
    }
}
