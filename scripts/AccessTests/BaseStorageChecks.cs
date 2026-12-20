using AllInOne;
using AllInOne.Logistics;
using UnityEngine;

partial class Container : IMaterialSource
{
    public Container transform => this;
    public Vector3 position;
    public bool m_inUse, Allowed = true;
    public uint m_lastRevision;
    public int DeerHide, Replicated;
    public object Identity => this;
    public int Count(string name, int quality) => name == "DeerHide" ? DeerHide : 0;
    public bool Acquire() => CanWrite;
    public bool CanWrite => Allowed && !m_inUse;
    public void Spend(string name, int quality, int amount) => DeerHide -= amount;
}

namespace AllInOne.Logistics
{
    static partial class LogisticsModule
    {
        static bool Accessible(Container box, Player player) => box.Allowed;
    }
}

static class ContainerScanner
{
    internal static readonly ContainerIndex<Container> Index = new(b => (b.position.x, b.position.z), _ => true);
    internal static IReadOnlyList<Container> All => Index.All;
    internal static List<Container> Candidates(Vector3 center, float radius) =>
        Index.Candidates(center.x, center.z, radius, Time.frameCount);
    internal static void Refresh(Container box)
    {
        box.m_lastRevision = box.View.State.DataRevision;
        box.DeerHide = box.Replicated;
    }
}

static class BaseStorageChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var scene = ZNetScene.instance;
        var stations = CraftingStation.m_allStations;
        var world = ZDOMan.instance.Objects;
        world.Clear();
        scene.Live.Clear();
        var player = new Player();
        var bench = new CraftingStation { position = new(32, 0, 0), m_rangeBuild = 50 };
        var record = bench.m_nview.State = new() { Prefab = "piece_workbench", Position = bench.position };
        stations.Add(bench);
        world.Add(record);
        scene.Live[record.m_uid] = new() { Bench = bench };
        var corner = new Container { position = new(102, 30, 0), View = new(), Replicated = 100 };
        corner.View.State.DataRevision++;
        var index = ContainerScanner.Index;
        index.Add(new() { position = new(82, 0, 0), View = new() });
        for (int i = 0; i < 400; i++) index.Add(new() { position = new(-200-i, 0, 0), View = new() });
        index.Add(corner);
        // Initial registration precedes the final network pose. Until the
        // stationary bucket audit reaches this box a player-relative query
        // returned 100 on one side of the same bench and 0 on the other.
        ContainerScanner.Candidates(default, 100);
        corner.position = new(81, 30, 0);
        Time.frameCount++;
        int IndexedCount(int x) => ContainerScanner.Candidates(new(x, 0, 0), 100).Contains(corner) ? corner.Replicated : 0;
        Console.WriteLine($"Stale position fixture, indexed DeerHide at x=0 and x=-17: {IndexedCount(0)}, {IndexedCount(-17)}.");
        var near = new Container { position = bench.position, View = new(), Replicated = 1 };
        near.View.State.DataRevision++;
        index.Add(near);
        var totals = new StorageTotals();
        var snapshot = new MaterialCountSnapshot();
        foreach (bool server in new[] { false, true })
        {
            ZNet.instance = new() { Server = server };
            // Two stationary chests, empty backpack. Cross back and forth for
            // longer than a full index audit, including a change while idle.
            for (int i = 0; i < 96; i++)
            {
                Time.frameCount++;
                int x = i / 8 % 2 == 0 ? -17 : 0;
                player.position = new(x, 0, 0);
                if (i == 43 || i == 67)
                {
                    corner.Replicated = i == 43 ? 75 : 100;
                    corner.View.State.DataRevision++;
                }
                int expected = 1 + corner.Replicated;
                int indexed = 1 + IndexedCount(x);
                if (i >= 32) check(indexed == expected, "Original index did not converge after audit");
                totals.Clear();
                int slot = 0;
                foreach (var box in LogisticsModule.BaseBoxes(BaseDetection.MembershipAt(player.position), player))
                    totals.Add("DeerHide", slot++, "DeerHide", "DeerHide", box.DeerHide);
                snapshot.Clear();
                var craft = new MaterialSearch(player.position, MaterialUse.Craft);
                foreach (var box in LogisticsModule.BaseBoxes(craft.Area, player))
                {
                    snapshot.BeginBox();
                    snapshot.Add("DeerHide", box.DeerHide, leaveOne: false);
                }
                check(totals.Containers == 2 && totals.Total == expected && snapshot.Read("DeerHide", int.MaxValue) == expected,
                    $"Warehouse or recipe lost stock at x={x}, frame={i}, server={server}");
            }
        }
        Console.WriteLine("A/B warehouse and recipe totals matched 101 -> 76 -> 101 on both paths. Original index converged after audit.");
        index.Remove(near);
        foreach (bool server in new[] { false, true })
        {
            ZNet.instance = new() { Server = server };
            for (int x = -17; x <= 81; ++x)
            {
                Time.frameCount++;
                player.position = new(x, 0, 0);
                var area = BaseDetection.At(player.position);
                var search = new MaterialSearch(player.position, MaterialUse.Craft);
                var boxes = LogisticsModule.BaseBoxes(area, player).ToList();
                check(boxes.SequenceEqual([corner]) && search.Contains(corner.position) &&
                    LogisticsModule.BaseBoxes(search.Area, player).Single().DeerHide == 100,
                    $"Hunter table preview lost the corner chest at x={x}, server={server}");
            }
        }
        ZNet.instance = new() { Server = false };
        player.position = new(-17, 0, 0);
        var baseArea = BaseDetection.At(player.position);
        corner.Allowed = false;
        check(!LogisticsModule.BaseBoxes(baseArea, player).Any(), "Access change ignored");
        corner.Allowed = true;
        corner.m_inUse = true;
        corner.View.State.DataRevision++;
        corner.Replicated = 75;
        check(LogisticsModule.BaseBoxes(baseArea, player).Single().DeerHide == 100, "Overwrote an open inventory");
        corner.m_inUse = false;
        check(LogisticsModule.BaseBoxes(baseArea, player).Single().DeerHide == 75, "Missed a replicated inventory update");
        corner.View.State.DataRevision++;
        corner.Replicated = 100;
        var sources = new List<Container> { new() }; // Empty backpack.
        sources.AddRange(LogisticsModule.BaseBoxes(baseArea, player));
        var cost = new MaterialPlan<Container>();
        cost.Require("DeerHide", 1, 1);
        check(cost.Prepare(sources, -1) && cost.Commit() && !cost.Commit() && corner.DeerHide == 99,
            "Spend exactly once from the far side of one workbench");
        var variant = new CraftingStation { position = new(108, 0, 0), m_rangeBuild = 30 };
        var other = variant.m_nview.State = new() { Prefab = "wood_variant", Position = variant.position, m_uid = new(42) };
        scene.m_prefabs.Add(new() { name = other.Prefab, Bench = variant });
        stations.Add(variant);
        world.Add(other);
        var hunter = new CraftingStation { m_name = "hunter", position = new(156, 0, 0), m_rangeBuild = 30 };
        hunter.m_nview.State = new() { Prefab = "HunterTable_DO", Position = hunter.position, m_uid = new(43) };
        scene.m_prefabs.Add(new() { name = "HunterTable_DO", Bench = hunter });
        stations.Add(hunter);
        world.Add(hunter.m_nview.State);
        foreach (bool server in new[] { false, true })
        {
            ZNet.instance = new() { Server = server };
            var area = BaseDetection.At(player.position);
            check(area.Count == 2 && area.Contains(new(137, 0, 0)) && !area.Contains(hunter.position),
                $"Only stations providing wood workbench coverage should extend a base, server={server}");
        }
        stations.Clear();
        Time.frameCount++;
        check(BaseDetection.At(player.position).Contains(new(137, 0, 0)), "Unloaded variant missing on server");
        Console.WriteLine("Checked 99 points on both client and server paths, inventory revision, access and single debit.");
        index.Reset();
        BaseDetection.Reset();
    }
}
