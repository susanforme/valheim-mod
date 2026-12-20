using AllInOne;
using UnityEngine;

static class BaseChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var scene = ZNetScene.instance;
        var world = ZDOMan.instance.Objects;
        var bench = new CraftingStation();
        var upgrade = new StationExtension { m_craftingStation = bench };
        scene.m_prefabs.Add(new() { name = "piece_workbench", Bench = bench });
        scene.m_prefabs.Add(new() { name = "forge", Bench = new() { m_name = "forge" } });
        scene.m_prefabs.Add(new() { name = "extension", Extension = upgrade });
        var record = new ZDO { Prefab = "piece_workbench", Position = new(22, 0, 0) };
        var part = new ZDO { Prefab = "extension", m_uid = new(2), Position = new(21, 0, 0) };
        world.AddRange([record, part, new() { Prefab = "forge", m_uid = new(3) }]);

        var area = BaseDetection.At(default);
        check(area.Inside && area.Reach == 50 && area.Contains(new(46, 100, 0)), "unloaded upgraded bench");
        check(ReferenceEquals(area, BaseDetection.At(default)), "same frame geometry was not reused");
        check(!BaseDetection.At(new(-3, 0, 0)).Inside, "strict boundary or wrong station accepted");
        Settings.Ready = false;
        check(!BaseDetection.At(default).Inside, "lookup before server sync");
        Settings.Ready = true;
        AllInOnePlugin.StationRangeEnabled.Value = true;
        AllInOnePlugin.StationBuildRange.Value = 10;
        BaseDetection.RangeChanged();
        check(!BaseDetection.At(default).Inside, "custom server range");
        AllInOnePlugin.StationBuildRange.Value = 30;
        BaseDetection.RangeChanged();
        check(BaseDetection.At(default).Reach == 70, "changed range cached within frame");
        PlacementRules.Enabled = false;
        BaseDetection.RangeChanged();
        check(BaseDetection.At(default).Reach == 50, "placement switch must restore bench range");
        PlacementRules.Enabled = true;
        AllInOnePlugin.StationRangeEnabled.Value = false;
        BaseDetection.RangeChanged();

        var furniture = new Piece { m_craftingStation = bench };
        check(StationCoverage.HasRequiredStation(bench, new(0, 80, 0)), "horizontal boat check");
        check(!StationCoverage.CanPlace(furniture, new(0, 80, 0), new(4)), "vertical placement check");
        check(StationCoverage.CanPlace(furniture, default, new(4)), "upgraded furniture station");
        check(!StationCoverage.CanPlace(furniture, default, part.m_uid), "moving upgrade counted itself");
        check(!StationCoverage.CanPlace(furniture, default, record.m_uid), "moving bench counted itself");
        ZoneSystem.instance.FreeBuild = true;
        furniture.Extension = upgrade;
        check(!StationCoverage.CanPlace(furniture, default, part.m_uid) &&
            StationCoverage.CanPlace(furniture, new(21, 0, 0), part.m_uid), "extension connection in free build");
        check(!BaseDetection.At(new(100, 0, 0)).Inside, "free build granted base coverage");
        ZoneSystem.instance.FreeBuild = false;

        world.Add(new() { Prefab = "extension", m_uid = new(5), Position = new(23, 0, 0) });
        check(BaseDetection.At(default).Reach == 50, "duplicate upgrade");
        upgrade.m_stack = true;
        Time.frameCount++;
        check(BaseDetection.At(default).Reach == 60, "stackable upgrade");
        part.Health = 0;
        Time.frameCount++;
        check(BaseDetection.At(default).Reach == 50, "destroyed upgrade");
        var bridge = new ZDO { Prefab = "piece_workbench", m_uid = new(6), Position = new(66, 0, 0) };
        var far = new ZDO { Prefab = "piece_workbench", m_uid = new(7), Position = new(105, 0, 0) };
        world.AddRange([far, bridge]);
        Time.frameCount++;
        area = BaseDetection.At(new(10, 0, 0));
        check(area.Contains(new(124, 0, 0)) && !area.Contains(new(46, 0, 10)), "upgrade bridge and gap");
        check(StationState.CanRequest(9, far, 0, allowBase: true) && !StationState.CanRequest(9, far, 0),
            "graph editing must not broaden the touch interaction");
        LineNetwork.Ready = false;
        check(!StationState.CanRequest(9, far, 0, allowBase: true), "remote editing before graph sync");
        LineNetwork.Ready = true;
        LineSettings.Active = false;
        check(!StationState.CanRequest(9, far, 0, allowBase: true), "disabled remote editing");
        LineSettings.Active = true;
        var ends = new ZDO { Prefab = "piece_workbench", m_uid = new(8), Position = new(144, 0, 0) };
        var remote = new ZDO { Prefab = "piece_workbench", m_uid = new(9), Position = new(183, 0, 0) };
        world.AddRange([remote, ends]);
        Time.frameCount++;
        area = BaseDetection.At(default);
        check(area.Contains(new(202, 0, 0)) && ReferenceEquals(area, BaseDetection.MembershipAt(remote.Position)),
            "chain beyond initial sector search and reuse");
        var receiver = new ZDO { m_uid = new(12), Position = new(202, 0, 0), Input = "Forge" };
        world.Add(receiver);
        check(LineDispatch.SameBase(record, receiver, area) && !LineDispatch.SameBase(record, record, area) &&
            !LineDispatch.SameBase(record, new() { m_uid = new(13), Position = new(46, 0, 10) }, area),
            "Assigned devices must share connected workbench coverage.");
        check(LineDispatch.Lookup(area, "FORGE").SequenceEqual([receiver.m_uid]), "Far named receiver missing or duplicated.");
        int reads = ZDOMan.instance.SectorReads;
        check(LineDispatch.Lookup(area, "Forge").Count == 1 && ZDOMan.instance.SectorReads == reads,
            "Repeated delivery rescanned sectors.");
        bridge.Health = 0;
        Time.frameCount++;
        check(!LineDispatch.SameBase(record, receiver, BaseDetection.At(default)), "Disconnected receiver still eligible.");
        bridge.Health = 10;
        Time.frameCount++;
        world.Remove(receiver);
        Time.unscaledTime++;
        check(LineDispatch.Lookup(BaseDetection.At(default), "Forge").Count == 0, "Named destination cache did not refresh.");
        LineDispatch.ResetLookup();
        foreach (var use in new[] { MaterialUse.Craft, MaterialUse.Build, MaterialUse.Plant })
        {
            var search = new MaterialSearch(default, use);
            check(search.Reach >= 202 && search.Contains(new(202, 80, 0)) &&
                !search.Contains(new(0, 0, 16)) && !search.Contains(new(46, 0, 10)) &&
                !new MaterialSearch(new(0, 0, 16), use).Contains(default),
                $"{use} must allow distant connected chests and exclude exterior chests and gaps");
        }
        var feeding = new MaterialSearch(default, MaterialUse.Feed);
        check(feeding.Contains(new(0, 0, 16)) && !feeding.Contains(remote.Position), "Manual feeding radius changed");
        // After warmup, unrelated sector records must not create a new
        // world-sized array each time the building HUD asks for stock.
        int benches = world.Count;
        for (int i = 0; i < 5000; ++i) world.Add(new() { Prefab = "woodwall", m_uid = new(100+i) });
        Time.frameCount++;
        BaseDetection.At(default);
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10; ++i)
        {
            Time.frameCount++;
            check(BaseDetection.At(default).Contains(remote.Position), "sector buffer reused stale results");
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        check(allocated < 200000, "large sector query buffers were not reused");
        Console.WriteLine($"10 base queries with 5,000 unrelated records allocated {allocated} bytes.");
        var ward = new ZDO { Prefab = "ward", m_uid = new(7000) };
        world.Add(ward);
        var batch = new WorldAccess.WardBatch(42);
        check(!batch.Allows(default), "ward batch granted access to a restricted box");
        reads = ZDOMan.instance.SectorReads;
        check(batch.Allows(new(-12, 0, 0)) && ZDOMan.instance.SectorReads == reads,
            "ward batch rescanned the same sector or reused a permission decision");
        world.Remove(ward);
        start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 10; ++i)
            check(new WorldAccess.WardBatch(42).Allows(default), "ward batch reused a removed ward");
        allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        Console.WriteLine($"10 ward batches with 5,000 unrelated records allocated {allocated} bytes.");
        check(allocated < 200000, "ward batches allocated a new sector buffer for every page");
        world.RemoveRange(benches, 5000);
        world.Remove(remote);
        world.Remove(ends);
        world[3].Health = 0;
        Time.frameCount++;
        foreach (var use in new[] { MaterialUse.Craft, MaterialUse.Build, MaterialUse.Plant })
            check(!new MaterialSearch(new(10, 0, 0), use).Contains(far.Position), $"{use} crossed a broken bridge");
        AllInOnePlugin.StationRangeEnabled.Value = true;
        AllInOnePlugin.StationBuildRange.Value = 23;
        BaseDetection.RangeChanged();
        check(BaseDetection.At(far.Position).Contains(record.Position), "custom radius connects in reverse");
        bridge.Health = 0;
        Time.frameCount++;
        check(!BaseDetection.At(far.Position).Contains(record.Position), "destroyed bridge");
        check(!StationState.CanRequest(9, far, 0, allowBase: true), "remote edit crossed a removed bridge");
        world.Remove(bridge);
        world.Remove(far);
        world[3].Health = 1;
        AllInOnePlugin.StationRangeEnabled.Value = false;
        BaseDetection.RangeChanged();
        var live = new CraftingStation { m_rangeBuild = 35, position = record.Position };
        live.m_nview.State = record;
        scene.Live[record.m_uid] = new() { Bench = live };
        Time.frameCount++;
        check(BaseDetection.At(default).Reach == 70, "live station radius");
        ZNet.instance = new() { Server = false };
        check(!BaseDetection.At(default).Inside, "new session inherited old server coverage");
        CraftingStation.m_allStations.Add(live);
        Time.frameCount++;
        check(BaseDetection.At(default).Reach == 70, "client preview");
        var other = new CraftingStation { m_rangeBuild = 20, position = bridge.Position };
        bridge.Health = 1;
        other.m_nview.State = bridge;
        CraftingStation.m_allStations.Add(other);
        Time.frameCount++;
        check(BaseDetection.At(default).Contains(new(85, 0, 0)), "live client overlap");
        CraftingStation.m_allStations.Remove(other);
        live.m_rangeBuild = 15;
        BaseDetection.RangeChanged();
        check(live.m_updateExtensionTimer >= 2 && !BaseDetection.At(default).Inside, "live station refresh");
        live.m_rangeBuild = 35;
        BaseDetection.RangeChanged();
        check(BaseDetection.At(default).Inside, "live range restored");
        Settings.Ready = false;
        check(!BaseDetection.At(default).Inside, "cached preview before sync");
        Settings.Ready = true;
        CraftingStation.m_allStations.Clear();
        BaseDetection.Reset();
        check(!BaseDetection.At(default).Inside, "world reset kept cached coverage");
        BaseStorageChecks.Run(check);
    }
}
