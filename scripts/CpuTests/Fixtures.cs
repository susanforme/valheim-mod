namespace AllInOne.CommunityPatch;

static class WorldLoad
{
    internal static void Insert(Dictionary<ZDOID, ZDO> records, ZDOID key, ZDO data) => records[key] = data;
}
static class SectorChanges { internal static int Version; }
static class ModHooks
{
    public const string Trader = "p0kahontazz.immersivetrader";
    public static string TraderVersion = "1.6.9";
    public static bool Matches(string guid, string version, System.Reflection.Assembly assembly) =>
        assembly == typeof(ModHooks).Assembly &&
        (guid == Trader && version == TraderVersion ||
            (guid, version) is ("shudnal.Seasons", "1.11.0") or ("server_devcommands", "1.120"));
}
static class Rules
{
    internal static readonly Option MeshBake = new(), VertexColors = new(), WorldLoading = new();
    internal static readonly Option VegetationSamples = new(), FieldReads = new(), ActiveAreas = new(), MistQueries = new();
    internal static readonly Option ZoneOccupancy = new(), LocationZones = new(), ZdoWrites = new();
    internal static readonly Option AiPerception = new(), NavigationTiles = new(), SolidHeights = new(), SupportPairs = new();
    internal static readonly Option ParallelMap = new(), TerrainJobs = new(), SaveJobs = new();
}
class Option { public bool Enabled = true; public bool Active() => Enabled; }
static class Performance { public static Option WorldSave = new(); }
static class AllInOnePlugin
{
    internal const string PluginGuid = "fixture";
    public static readonly Logger Log = new();
    public class Logger
    {
        public readonly List<string> Messages = new();
        public void LogInfo(string msg) => Messages.Add(msg);
        public void LogWarning(string msg)
        {
            if (!msg.StartsWith("Unrecognized ZDO setter,") &&
                msg != "Parallel processing failed in DistantLod.Refresh. Continuing with the original serial calculation." &&
                msg != "Parallel processing failed in VoxelZone.ReplayDensity. Continuing with the original serial calculation.") throw new Exception(msg);
            Messages.Add(msg);
        }
    }
}
enum WorkKind { Save, Grid, Navigation, Solid, Support, Zones, Locations, CollisionIndices }
static class PerformanceMetrics
{
    internal static long Tiles, Points;
    internal static int Session = 1;
    internal static bool Enabled => Session != 0;
    internal static (bool Active, int Session, long ElapsedTicks) Start() => (Enabled, Session, 1);
    internal static IDisposable Measure(WorkKind kind) => null;
    internal static void Record(WorkKind kind, long ticks, int inspected, bool hit) {}
    internal static void Count(WorkKind kind, int count, int hits = 0) {}
    internal static void Merge(WorkKind kind, long calls, long total, long peak, long points) { Tiles += calls; Points += points; }
}
