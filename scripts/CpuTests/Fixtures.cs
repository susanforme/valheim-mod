namespace AllInOne.CommunityPatch;

static class SectorChanges { internal static int Version; }
static class Rules
{
    internal static readonly Option MeshBake = new(), VertexColors = new(), WorldLoading = new();
    internal static readonly Option VegetationSamples = new(), FieldReads = new(), ActiveAreas = new(), MistQueries = new();
    internal static readonly Option ZoneOccupancy = new(), LocationZones = new(), ZdoWrites = new();
    internal static readonly Option NavigationTiles = new(), SolidHeights = new(), SupportPairs = new();
    internal static readonly Option ParallelMap = new(), TerrainJobs = new(), SaveJobs = new();
}
class Option { public bool Active() => true; }
static class Performance { public static Option WorldSave = new(); }
static class AllInOnePlugin
{
    internal const string PluginGuid = "fixture";
    public static readonly Logger Log = new();
    public class Logger { public void LogWarning(string msg) => throw new Exception(msg); }
}
static class Loc { public static string T(string msg, object arg) => msg + arg; }
enum WorkKind { Save, Grid, Navigation, Solid, Support, Zones, Locations }
static class PerformanceMetrics
{
    internal static long Tiles, Points;
    internal static bool Enabled => true;
    internal static IDisposable Measure(WorkKind kind) => null;
    internal static void Count(WorkKind kind, int count, int hits = 0) {}
    internal static void Merge(WorkKind kind, long calls, long total, long peak, long points) { Tiles += calls; Points += points; }
}
