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
    }
}
