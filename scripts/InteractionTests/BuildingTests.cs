using AllInOne;
using UnityEngine;
using CameraRules = BuildingPlacement.BuildCameraController;

static class StationGround { internal static bool Enabled; }

class PieceTable : UnityObject
{
    public string name;
    public List<string> pieces = [];
}
namespace BuildingPieces.PrefabManagement
{
    record PrefabConfig(string Table, string Id);
}
namespace AllInOne.BuildMenu.Hammers
{
    static class HammerTables
    {
        internal static Action Restore;
        internal static void Reset() => Restore();
    }
}
namespace BuildingPieces.PieceManagement
{
    using BuildingPieces.PrefabManagement;
    static class PieceTableManager
    {
        internal static int Reads;
        internal static string TableName(PrefabConfig config) { Reads++; return config.Table; }
        internal static void UpdatePieceTable(PieceTable table, IEnumerable<PrefabConfig> configs)
        {
            table.pieces.Clear();
            table.pieces.AddRange(configs.Select(c => c.Id));
        }
    }
}
namespace UnityEngine
{
    static class Resources
    {
        public static int Scans;
        public static T[] FindObjectsOfTypeAll<T>() where T : new() { Scans++; return [new T()]; }
    }
}
namespace BuildingPlacement
{
    static class BuildCameraController
    {
        public class ValueEntry<T> { public T Value; }
        public static ValueEntry<bool> Enabled = new();
        public static ValueEntry<float> distanceCanBuildFromAvatar = new() { Value = 21 };
    }
}
static class WorldAccess
{
    public static bool Within(Vector3 origin, Vector3 target, float radius) =>
        Vector3.Distance(origin, target) <= radius;
    public static bool CanChange(Vector3 point, long actor, float radius) => actor == 1 && radius <= 3;
}
static class BuildingTests
{
    public static void Run()
    {
        int plans = 0, snaps = 0, menus = 0;
        PieceTable[] tables = null;
        void RefreshPlans()
        {
            plans++;
            tables = BuildingCatalog.Tables();
            if (plans == 1) BuildingCatalog.IconsChanged();
        }
        void RefreshSnaps()
        {
            snaps++;
            var next = BuildingCatalog.Tables();
            if (plans == 1 && tables != next) throw new Exception("Unshared piece scan");
        }
        void Flush(bool dedicated = false, bool snapsChanged = false) =>
            BuildingCatalog.Flush(dedicated, snapsChanged, RefreshPlans, RefreshSnaps, () => menus++);
        void Expect(int p, int s, int m, int scans)
        {
            if ((plans, snaps, menus, Resources.Scans) != (p, s, m, scans))
                throw new Exception($"Unexpected refresh counts {plans}/{snaps}/{menus}/{Resources.Scans}");
        }
        BuildingCatalog.TablesChanged();
        BuildingCatalog.TablesChanged();
        Flush();
        Expect(1, 1, 1, 1);
        Flush();
        Flush();
        Expect(2, 1, 2, 2);
        Flush(snapsChanged: true);
        Expect(2, 2, 2, 3);
        BuildingCatalog.TablesChanged();
        Flush(dedicated: true, snapsChanged: true);
        Expect(3, 2, 2, 4);
        BuildingCatalog.TablesChanged();
        BuildingCatalog.Reset();
        Flush();
        Expect(3, 2, 2, 4);
        if (PlacementRules.Reach(7) != 7) throw new Exception("Disabled camera still extends build reach");
        CameraRules.Enabled.Value = true;
        if (PlacementRules.Reach(7) != 7) throw new Exception("Placement switch did not override camera reach");
        StationGround.Enabled = true;
        if (PlacementRules.Reach(7) != 21 || PlacementRules.Reach(24) != 24) throw new Exception("Build reach mismatch");
        if (!PlacementRules.CanChange(default, 1, 3) || PlacementRules.CanChange(default, 2) ||
            PlacementRules.CanChange(default, 1, 4)) throw new Exception("Lost actor or footprint");
        Location.Forbidden = true;
        if (PlacementRules.CanChange(default, 1)) throw new Exception("No-build zone bypass");
        Location.Forbidden = false;
        Location.MaxX = 2;
        if (PlacementRules.CanChange(default, 1, 3) || !PlacementRules.CanChange(default, 1, 1))
            throw new Exception("Build footprint reaches into forbidden area");
        var extra = new PieceTable { name = "extra" };
        var hammer = new PieceTable { name = "hammer", pieces = ["retired"] };
        AllInOne.BuildMenu.Hammers.HammerTables.Restore = () =>
        {
            if (!hammer.pieces.Remove("retired")) throw new Exception("Rules edited merged table before restoring sources");
            extra.pieces.Add("retired");
        };
        BuildingCatalog.ReplacePieces([extra, hammer], [new("extra", "replacement"), new("hammer", "floor")]);
        if (!extra.pieces.SequenceEqual(["replacement"]) || !hammer.pieces.SequenceEqual(["floor"]) ||
            BuildingPieces.PieceManagement.PieceTableManager.Reads != 2) throw new Exception("Stale merged pieces or repeated rule scans");
        Console.WriteLine("Shared building catalog, dedicated refresh, world reset and build authority tests passed");
    }
}
