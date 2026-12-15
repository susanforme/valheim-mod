using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch
{
    // In-memory fixtures for the production caches, not a running Valheim scene.
    static class PerformanceChecks
    {
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Static;
        static void Assert(bool ok, string name)
        {
            if (!ok) throw new Exception("Performance regression: " + name);
        }

        public static void Run()
        {
            PerformanceMetrics.Reset();
            var log = AllInOnePlugin.Log;
            var warnings = new List<string>();
            var onWarning = log.OnWarning;
            log.OnWarning = warnings.Add;
            QueryHooks.Warn(typeof(PerformanceChecks), nameof(Run));
            QueryHooks.Warn(typeof(PerformanceChecks), nameof(Run));
            QueryHooks.Warn(typeof(PerformanceChecks), "Removed");
            log.OnWarning = onWarning;
            Assert(warnings.Count == 2 && warnings[0].Contains("Run() IL=") && warnings[0].Contains("Harmony=[") &&
                warnings[1].Contains("Removed [MethodCount=0]"),
                "one diagnostic per method including missing methods");
            PerformanceMetrics.Poll();
            Assert(!PerformanceMetrics.Enabled, "no timing work at normal log levels");
            log.DebugEnabled = true;
            PerformanceMetrics.Poll();
            Assert(PerformanceMetrics.Enabled, "debug enables timing work");
            int previous = log.DebugCount;
            foreach (WorkKind kind in Enum.GetValues<WorkKind>())
            {
                using var timer = PerformanceMetrics.Measure(kind);
                PerformanceMetrics.Count(kind, 4, 2);
                PerformanceMetrics.Merge(kind, 2, 5, 3, 1);
            }
            Time.unscaledTime += 31;
            PerformanceMetrics.Poll();
            Assert(log.DebugCount - previous == Enum.GetValues<WorkKind>().Length + 1 &&
                log.Debug[previous].Contains(Loc.T("CommunityPatch.spawn.fallback")), "one status and one report per task");
            log.DebugEnabled = false;
            PerformanceMetrics.Poll();
            Assert(!PerformanceMetrics.Enabled, "leaving debug stops timing work");
            var source = new ZDOMan();
            var cache = new SectorQueryCache();
            List<ZDO> near = new(), far = new();
            bool Read(int zone = 0, int distance = 2)
            {
                near.Clear();
                far.Clear();
                bool hit = cache.Read(source, new(zone), new(distance), near, far);
                Assert(near.SequenceEqual(source.Near) && far.SequenceEqual(source.Far), "sector order or membership");
                return hit;
            }
            Time.unscaledTime = 0;
            Assert(!Read() && Read() && source.Reads == 1, "unchanged scene");
            near.Reverse();
            Assert(Read() && !Read(-1) && !Read(-1, 3), "independent list, moved zone, simulation distance");
            source.Near.Add(new());
            SectorChanges.Changed();
            Assert(!Read(-1, 3) && Read(-1, 3), "new member");
            source.Near.RemoveAt(0);
            SectorChanges.Changed();
            Assert(!Read(-1, 3), "destroyed member");
            Time.unscaledTime = .25f;
            Assert(!Read(-1, 3), "periodic rescan");
            source = new ZDOMan();
            Assert(!Read(-1, 3), "switch server");
            cache.Clear();
            Assert(!Read(-1, 3), "disconnect");

            var find = typeof(ZDOMan).GetMethod("FindSectorObjects")!;
            var count = typeof(SpawnSystem).GetMethod("GetNrOfZDOInstances")!;
            var rewrite = typeof(SpawnQueries).GetMethod("Rewrite", Private)!;
            List<CodeInstruction> input = [new(OpCodes.Callvirt, find)];
            var partial = (IEnumerable<CodeInstruction>)rewrite.Invoke(null, [input])!;
            Assert(partial.Single().Calls(find), "partial spawn patch");
            input.Add(new(OpCodes.Call, count));
            var output = (IEnumerable<CodeInstruction>)rewrite.Invoke(null, [input])!;
            Assert(output.All(op => ((MethodInfo)op.operand).DeclaringType == typeof(SpawnQueries)), "spawn call signatures");
            bool Known(string target, string owner, Type type, string kind) =>
                (bool)typeof(SpawnQueries).GetMethod("Known", Private)!.Invoke(null,
                    [target, owner, type.GetMethod(kind), kind])!;
            var cllc = typeof(CreatureLevelControl.CreatureLevelControl.PatchSpawnLevelSpawnSystem);
            var trader = typeof(HypnoCode.Sea.SeaLabPatches.NoCreatures);
            Assert(Known("Spawn", ModHooks.Levels, cllc, "Prefix") && Known("Spawn", ModHooks.Levels, cllc, "Transpiler") &&
                !Known("GetNrOfZDOInstances", ModHooks.Levels, cllc, "Prefix") && !Known("Spawn", "other", cllc, "Prefix") &&
                Known("UpdateSpawnList", ModHooks.Trader, trader, "Prefix") && !Known("Spawn", ModHooks.Trader, trader, "Prefix"),
                "compatibility must be restricted to reviewed hooks");
            ModHooks.Version = "5.0.8";
            Assert(!Known("Spawn", ModHooks.Levels, cllc, "Prefix"), "unknown CLLC version");
            SectorChanges.Ready = true;
            typeof(SpawnQueries).GetField("compatible", Private)!.SetValue(null, true);
            void SpawnCall(string method, params object[] args) =>
                typeof(SpawnQueries).GetMethod(method, Private)!.Invoke(null, args);
            void Scan()
            {
                near.Clear();
                SpawnCall("Find", source, new Vector2s(2), new SimulationDistance(3), near, null!);
            }
            int Count(bool events) => (int)typeof(SpawnQueries).GetMethod("Count", Private)!
                .Invoke(null, [new GameObject(), near, events])!;
            SpawnCall("Enter", -1L);
            int before = source.Reads;
            Scan();
            Scan();
            Assert(source.Reads == before + 1 && Count(false) == 2 && Count(false) == 2 &&
                Count(true) == 1 && SpawnSystem.Counts == 2, "event and ordinary spawn counts");
            SpawnCall("BeforeSpawn", 0L);
            Scan();
            Assert(source.Reads == before + 2, "spawn invalidation");
            SpawnCall("AfterSpawn", 0L, new SpawnSystem.SpawnData());
            int calls = SpawnSystem.Counts;
            Count(false); Count(false);
            Assert(SpawnSystem.Counts == calls + 2, "postfix must discard nested queries");
            SpawnCall("Leave", -1L);
            Scan();
            Assert(source.Reads == before + 3, "outside spawning scope");
            SectorChanges.Ready = false;
            SpawnCall("Enter", -1L);
            Scan();
            calls = SpawnSystem.Counts;
            Assert(Count(false) == 2 && Count(false) == 2 && SpawnSystem.Counts == calls + 1, "count-only reuse");
            source.Near.Add(new());
            Scan();
            Assert(source.Reads == before + 5 && Count(false) == 3, "external sector hook must run on every list");
            SectorChanges.Changed();
            calls = SpawnSystem.Counts;
            Count(false); Count(false);
            Assert(SpawnSystem.Counts == calls + 2, "sector invalidation in count-only mode");
            Rules.SpawnQueries.Value = false;
            Scan();
            calls = SpawnSystem.Counts;
            Count(false); Count(false);
            Assert(SpawnSystem.Counts == calls + 2, "disabled by server");
            Rules.SpawnQueries.Value = true;
            SpawnCall("Leave", -1L);
            previous = log.DebugCount;
            SpawnQueries.Report();
            Assert(log.DebugCount == previous, "unexpected spawn diagnostics outside debug mode");
            log.DebugEnabled = true;
            PerformanceMetrics.Poll();
            object[] state = [0L];
            SpawnCall("Enter", state);
            var start = state[0];
            SpawnCall("BeforeSpawn", state);
            SpawnCall("AfterSpawn", state[0], new SpawnSystem.SpawnData());
            SpawnCall("Leave", start);
            Assert(log.DebugCount == previous, "logging inside spawn");
            Time.unscaledTime += 31;
            PerformanceMetrics.Poll();
            Assert(log.Debug[previous].Contains(Loc.T("CommunityPatch.spawn.countOnly")) &&
                log.Debug[previous + 1].Contains("creature"), "missing mode or slowest spawn");
            previous = log.DebugCount;
            SpawnQueries.Report();
            Assert(log.DebugCount == previous, "duplicate diagnostics");
            log.DebugEnabled = false;
            PerformanceMetrics.Poll();

            typeof(SupportGroups).GetField("compatible", Private)!.SetValue(null, true);
            var tile = new Heightmap();
            var first = new WearNTear();
            var second = new WearNTear();
            SupportGroups.Add(tile, first.ClearCachedSupport);
            SupportGroups.Add(tile, second.ClearCachedSupport);
            Assert(tile.Subscribers == 1, "duplicate tile subscriptions");
            tile.Clear();
            Rules.SupportGroups.Value = false;
            SupportGroups.Remove(tile, first.ClearCachedSupport);
            SupportGroups.Add(tile, first.ClearCachedSupport);
            tile.Clear();
            SupportGroups.Remove(tile, second.ClearCachedSupport);
            SupportGroups.Remove(tile, first.ClearCachedSupport);
            Assert(tile.Subscribers == 0 && first.Calls == 2 && second.Calls == 2, "mixed subscriptions after toggle");

            Rules.SupportGroups.Value = true;
            foreach (int size in new[] { 5000, 10000, 20000 })
            {
                var pieces = Enumerable.Range(0, size).Select(_ => new WearNTear()).ToArray();
                foreach (var piece in pieces) SupportGroups.Add(tile, piece.ClearCachedSupport);
                Assert(tile.Subscribers == 1, "large tile handler count");
                tile.Clear();
                for (int i = 0; i < size; i += 2) SupportGroups.Remove(tile, pieces[i].ClearCachedSupport);
                tile.Clear();
                for (int i = 0; i < size; ++i)
                {
                    Assert(pieces[i].Calls == 1 + (i % 2), "support callback lost or repeated");
                    if (i % 2 == 1) SupportGroups.Remove(tile, pieces[i].ClearCachedSupport);
                }
                Assert(tile.Subscribers == 0, "handler survived tile unload");
                Console.WriteLine($"Support fixture: {size} pieces, one tile handler, zero after unload.");
            }
            typeof(SupportGroups).GetField("compatible", Private)!.SetValue(null, false);
            SupportGroups.Add(tile, first.ClearCachedSupport);
            SupportGroups.Add(tile, second.ClearCachedSupport);
            Assert(tile.Subscribers == 2, "incompatible hooks must use direct subscriptions");
            SupportGroups.Remove(tile, first.ClearCachedSupport);
            SupportGroups.Remove(tile, second.ClearCachedSupport);

            Time.frameCount = 2;
            Client.FrameBudget.Tick();
            Time.frameCount++;
            Client.FrameBudget.Tick();
            Assert(Client.BuildingBatch.Trace == "TBBT", "display scheduling fairness");
            Console.WriteLine("Sector epochs, spawn passes, support callbacks and display scheduling passed.");
        }
    }

    readonly record struct Vector2s(int X);
    readonly record struct SimulationDistance(int Near);
    class ZDO { public bool Distant { get; set; } }
    class ZNetScene {}
    class ZDOMan
    {
        public readonly List<ZDO> Near = [new(), new()], Far = [new()];
        public int Reads;
        public void FindSectorObjects(Vector2s zone, SimulationDistance distance, List<ZDO> local, List<ZDO> far)
        {
            Reads++;
            local.AddRange(Near);
            far?.AddRange(Far);
        }
    }
    class GameObject
    {
        public string name => "creature";
        public static implicit operator bool(GameObject obj) => obj != null;
    }
    static class SpawnSystem
    {
        public class SpawnData { public GameObject m_prefab = new(); }
        public static int Counts;
        public static int GetStableHashCode(this string name) => name.GetHashCode();
        public static int GetNrOfZDOInstances(GameObject prefab, List<ZDO> objects, bool events)
        {
            Counts++;
            return events ? 1 : objects.Count;
        }
    }
    static class ModHooks
    {
        public const string Levels = "org.bepinex.plugins.creaturelevelcontrol", Trader = "p0kahontazz.immersivetrader";
        public static string Version = "5.0.7";
        public static bool Matches(string guid, string version, Assembly assembly) =>
            assembly == typeof(ModHooks).Assembly && version == (guid == Levels ? Version : "1.6.9");
    }
    class Heightmap
    {
        public event Action m_clearConnectedWearNTearCache;
        public int Subscribers => m_clearConnectedWearNTearCache?.GetInvocationList().Length ?? 0;
        public void Clear() => m_clearConnectedWearNTearCache?.Invoke();
    }
    class WearNTear { public int Calls; public void ClearCachedSupport() => Calls++; }
    class Switch { public bool Value = true; public bool Active() => Value; }
    static class Rules
    {
        public static Switch SpawnQueries = new(), SceneQueries = new(), SupportGroups = new();
        public static (float Value, int Other) DisplayBudget = (2, 0);
    }
}
namespace AllInOne { static class Settings { public static bool Ready => true; } }
namespace CreatureLevelControl
{
    class CreatureLevelControl
    {
        public class PatchSpawnLevelSpawnSystem { public static void Prefix() {} public static void Transpiler() {} }
    }
}
namespace HypnoCode.Sea { class SeaLabPatches { public class NoCreatures { public static void Prefix() {} } } }
namespace AllInOne.CommunityPatch.Client
{
    static class BuildingBatch { public static string Trace = ""; public static void Tick(long until) => Trace += "B"; }
    static class TerrainEdges { public static void Tick(long until) => BuildingBatch.Trace += "T"; }
}

namespace AllInOne.Logistics
{
    readonly record struct Vector3(int X);
    readonly record struct Vector2s(int X);
    record ZDO(int Hash)
    {
        internal bool IsValid() => true;
        internal int GetPrefab() => Hash;
    }

    static class ZoneSystem
    {
        internal struct SectorIndex {}
        internal static Vector2s GetZone(Vector3 center) => new(center.X);
    }

    static partial class LogisticsWorld
    {
        static int scans;
        static readonly List<ZDO> World = new();
        static bool HasContainer(int prefab) => prefab == 1;
        static class WorldSectors
        {
            internal static int Extent(float radius) => (int)Math.Ceiling(radius / 64);
            internal static void Fill(Vector2s sector, int extent, List<ZDO> output, HashSet<ZoneSystem.SectorIndex> seen)
            {
                scans++;
                output.AddRange(World);
            }
        }

        internal static void CheckAreas()
        {
            CommunityPatch.SectorChanges.Ready = true;
            var areas = new PollAreas();
            foreach (int drops in new[] { 100, 500, 1000 })
            {
                scans = 0;
                World.Clear();
                for (int i = 0; i < drops; ++i) World.Add(new ZDO(2));
                World.Add(new ZDO(1));
                World.Add(new ZDO(1));
                if (areas.Read(new(0), 40).Count != drops + 2) throw new Exception("Missing drops.");
                for (int i = 0; i < 32; i++)
                {
                    var candidates = areas.Read(new(0), 25, true);
                    if (candidates.Count != 2 || !ReferenceEquals(candidates[0], World[drops]) ||
                        !ReferenceEquals(candidates[1], World[drops + 1])) throw new Exception("Changed candidate order.");
                }
                if (scans != 1) throw new Exception("Identical scans repeated.");
                Console.WriteLine($"Ground storage fixture: {drops} drops, 32 candidate queries, {scans} area scan.");
                areas.Read(new(0), 65);
                CommunityPatch.SectorChanges.Changed();
                areas.Read(new(0), 40);
                if (scans != 3) throw new Exception("Extent or membership change ignored.");
                for (int z = 1; z < 12; z++)
                    if (areas.Read(new(z), 25, true).Count != 2) throw new Exception("Area cap dropped a match.");
                areas.Clear();
            }
            CommunityPatch.SectorChanges.Ready = false;
            scans = 0;
            areas.Read(new(0), 25, true);
            World.Add(new ZDO(1));
            if (areas.Read(new(0), 25, true).Count != 3 || scans != 2)
                throw new Exception("Missing hooks must force a fresh scan.");
            areas.Clear();
        }
    }
}
