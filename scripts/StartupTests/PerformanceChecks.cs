using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne
{
    // Linked production sources resolve this clock only in the offline test assembly.
    static class Stopwatch
    {
        internal static int Reads;
        internal static long? Now;
        internal static long Frequency => System.Diagnostics.Stopwatch.Frequency;
        internal static long GetTimestamp()
        {
            Reads++;
            return Now ?? System.Diagnostics.Stopwatch.GetTimestamp();
        }
    }
}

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

        static void RoomChecks()
        {
            var collapse = typeof(HypnoCode.Sea.SeaPiecePatches.NoCollapse).GetMethod("Prefix");
            var snow = typeof(Seasons.WearNTear_OnDestroy_SnowRuntime).GetMethod("Prefix");
            var caps = typeof(Seasons.WearNTear_OnDestroy_PooledCaps).GetMethod("Prefix");
            Assert(QueryHooks.SupportPrefix("UpdateSupport", ModHooks.Trader, collapse) &&
                QueryHooks.SupportPrefix("OnDestroy", "shudnal.Seasons", snow) &&
                QueryHooks.SupportPrefix("OnDestroy", "shudnal.Seasons", caps) &&
                !QueryHooks.SupportPrefix("Start", "shudnal.Seasons", snow) &&
                !QueryHooks.SupportPrefix("UpdateSupport", "unknown", collapse), "restricted support compatibility");
            Patch Hook(MethodInfo method, string owner) => new(method, 0, owner, 400, [], [], false);
            var enter = Hook(typeof(SectorQueryCache).GetMethod("Prefix", Private), AllInOnePlugin.PluginGuid);
            var save = Hook(typeof(SectorQueryCache).GetMethod("Postfix", Private), AllInOnePlugin.PluginGuid);
            var rooms = Hook(typeof(HypnoCode.Dungeons.KeepRoomsAlive).GetMethod("Postfix"), ModHooks.Trader);
            Assert(SectorQueryCache.SupportsRooms(new Patches([enter], [rooms, save], [], [], [])) &&
                !SectorQueryCache.SupportsRooms(new Patches([enter], [rooms], [], [], [])) &&
                !SectorQueryCache.SupportsRooms(new Patches([enter], [rooms, save], [rooms], [], [])) &&
                !SectorQueryCache.SupportsRooms(new Patches([enter], [rooms, save, rooms], [], [], [])),
                "unknown or incomplete sector hooks must use full queries");
            ModHooks.TraderVersion = "1.6.11";
            Assert(SectorQueryCache.SupportsRooms(new Patches([enter], [save, rooms], [], [], [])) &&
                QueryHooks.SupportPrefix("UpdateSupport", ModHooks.Trader, collapse), "standalone trader port");
            ModHooks.TraderVersion = "1.6.12";
            Assert(!SectorQueryCache.SupportsRooms(new Patches([enter], [save, rooms], [], [], [])) &&
                !QueryHooks.SupportPrefix("UpdateSupport", ModHooks.Trader, collapse), "unreviewed trader hooks");
            ModHooks.TraderVersion = "1.6.9";
            SectorChanges.Rooms = true;
            var cache = new SectorQueryCache();
            var source = new ZDOMan { Room = new() };
            List<ZDO> local = new(), far = new();
            bool Read()
            {
                local.Clear();
                far.Clear();
                var hit = cache.Read(source, new(1), new(3), local, far);
                Assert(far.SequenceEqual(source.Far) && local.SequenceEqual(source.Room == null ?
                    source.Near : source.Near.Append(source.Room)), "room leaked between queries");
                return hit;
            }
            Assert(!Read(), "first scan must execute");
            source.Room = new();
            Assert(Read(), "moved room should reuse the base scan");
            source.Room = null;
            Assert(Read() && source.Reads == 1 && source.Callbacks == 3, "run room hook on every hit");
            SectorChanges.Changed();
            Assert(!Read(), "room cache invalidation");
            SectorChanges.Reset();
            Assert(!SectorChanges.CanQuery, "no sector compatibility across sessions");
        }

        static void BudgetChecks()
        {
            long ms = System.Diagnostics.Stopwatch.Frequency / 1000;
            var budget = new FrameBudget();
            budget.Begin(5, ms);
            Assert(!budget.Exhausted(5, 4 * ms, 4) && budget.Exhausted(5, 5 * ms, 4),
                "full placement must count before its proxy starts");
            budget.Begin(5, 5 * ms);
            budget.End(5, 7 * ms);
            budget.End(5, 8 * ms);
            Assert(!budget.Exhausted(5, 20 * ms, 8), "nested proxy double counted");
            budget.Begin(5, 21 * ms);
            budget.End(5, 22 * ms);
            Assert(budget.Exhausted(5, 22 * ms, 8) && !budget.Exhausted(5, 22 * ms, 0) &&
                !budget.Exhausted(6, 22 * ms, 4), "same-frame accumulation, disabled and new frame");
            var batch = new CreationBudget(4);
            Assert(batch.Waiting && batch.Limit(10, 50 * ms) == 10, "sorting spent object budget");
            batch.Start(50 * ms);
            batch.Start(53 * ms);
            Assert(!batch.Waiting && batch.Limit(10, 54 * ms - 1) == 10 &&
                batch.Limit(10, 54 * ms) == 0, "shared near and distant deadline");
            batch = new CreationBudget(0);
            batch.Start(50 * ms);
            Assert(!batch.Waiting && batch.Limit(10, 60 * ms) == 10, "disabled creation budget");
        }

        static void SharedBudgetChecks()
        {
            long ms = FrameBudget.Ticks(1);
            Time.frameCount = 30;
            Client.DisplayWork.Reset();
            Stopwatch.Now = 10 * ms;
            using (var outer = FrameBudget.Enter())
            {
                Stopwatch.Now += ms;
                using (var nested = FrameBudget.Enter())
                {
                    Assert(nested.Deadline(3) == 13 * ms, "nested deadline ignores in-flight work");
                    Stopwatch.Now += ms;
                }
                Stopwatch.Now += ms;
            }
            Stopwatch.Now += 100 * ms;
            using (var later = FrameBudget.Enter())
            {
                Assert(later.Deadline(4) == Stopwatch.Now + ms, "gap or nested work charged twice");
                Assert(later.Deadline(2) == Stopwatch.Now, "earlier work must reduce optional rendering");
            }
            long expired = Stopwatch.Now.Value;
            Assert(Client.DisplayWork.AllowLod(expired, true), "distant initial progress");
            Assert(!Client.DisplayWork.AllowLod(expired, false), "distant overrun");
            for (int i = 1; i <= 4; ++i)
            {
                ++Time.frameCount;
                using var slice = FrameBudget.Enter();
                Assert(slice.Deadline(2) == Stopwatch.Now + 2 * ms, "new frame inherited old cost");
                Assert(Client.DisplayWork.AllowLod(expired, true) == (i == 4), "distant starvation protection");
            }
            FrameBudget.Shared = default;
            Client.DisplayWork.Reset();
            Stopwatch.Now = null;
            Time.frameCount = 0;
        }

        static void MovementChecks()
        {
            var batch = new CreationBudget(4, 12);
            batch.Start(10);
            Assert(batch.Limit(24, 11) == 12 && batch.Limit(10, 11) == 10 &&
                batch.Limit(20, 11, true) == 11, "shared scene ceiling and inclusive distant check");
            batch.Protected = true;
            Assert(batch.Limit(24, long.MaxValue) == 24 && batch.Limit(10, long.MaxValue, true) == 0,
                "priority applies only in the sorted nearby loop");
            batch = new CreationBudget(0, 1);
            Assert(batch.Limit(10, 55) == 1 && batch.Limit(10, 55, true) == 0,
                "count-only budget still permits a first distant object");
            var tiles = new TileBudget();
            int? a = null, b = null, c = null;
            for (int frame = 15; frame <= 19; frame++)
            {
                Assert(tiles.Allow(frame, 1, false, ref a), "terrain budget did not reset");
                Assert(tiles.Allow(frame, 1, false, ref b) == (frame == 19), "bounded queue retry");
                Assert(tiles.Allow(frame, 1, true, ref c), "nearby tile throttled");
            }
            Assert(b == null && tiles.Allow(19, 0, false, ref b), "terrain wait cleanup and opt-out");
            for (int frame = 20; frame <= 24; frame++)
                Assert(tiles.Allow(frame, 1, false, ref a, busy: true) == (frame == 24), "busy tile retry");
            Assert(tiles.Allow(24, 1, true, ref b, busy: true) && tiles.Allow(24, 0, false, ref c, busy: true),
                "shared budget delayed nearby or opt-out tile");
            var restores = new RestoreBudget();
            Assert(restores.Allow(30, false, false, ref a) && !restores.Allow(30, false, false, ref b),
                "two distant cave snapshots admitted together");
            for (int frame = 30; frame < 34; ++frame)
                Assert(!restores.Allow(frame, false, true, ref b) && !restores.Allow(frame, false, true, ref c),
                    "busy cave restore ran early");
            Assert(restores.Allow(34, false, true, ref b) && b == null && !restores.Allow(34, false, true, ref c) &&
                restores.Allow(35, false, true, ref c) && c == null, "overdue restores bunched up or starved");
            Assert(!restores.Allow(35, false, false, ref a) && restores.Allow(35, true, true, ref a) && a == null,
                "approaching a waiting cave must bypass the gate");
            restores = default;
            Assert(restores.Allow(35, false, false, ref a), "cave slot survived reset");
            for (int i = 0; i < 72; ++i)
            {
                float center = (CompassRuler.Left(i * 5) + .25f) * CompassRuler.Width;
                Assert(Math.Abs(center - i * 20) < .001 && CompassRuler.TickHeight(i) ==
                    (i % 9 == 0 ? 9 : i % 3 == 0 ? 6 : 3), "compass mark alignment");
            }
            Assert(CompassRuler.Left(360) - CompassRuler.Left(0) == 1, "north seam");
        }

        static void SpawnTraceChecks()
        {
            var log = AllInOnePlugin.Log;
            var disabled = new FrameTrace.SpawnTimer(Phase.Spawn);
            Assert(disabled.Start < 0 && !FrameTrace.InSpawn, "disabled spawn recording");
            Time.frameCount = 40;
            int before = log.DebugCount;
            log.DebugEnabled = true;
            PerformanceMetrics.Poll();
            var cycle = new FrameTrace.SpawnTimer(Phase.UpdateSpawning);
            var scan = new FrameTrace.SpawnTimer(Phase.SpawnSectors);
            int reads = Stopwatch.Reads;
            scan.Finish(out _, 407, true);
            Assert(Stopwatch.Reads == reads + 1, "spawn summary re-read the clock");
            reads = Stopwatch.Reads;
            using (FrameTrace.Measure(Phase.FindSectorObjects)) { }
            Assert(Stopwatch.Reads == reads + 2, "scene query must read one timestamp pair");
            var outer = new FrameTrace.SpawnTimer(Phase.Spawn);
            Assert(FrameTrace.InSpawn, "missing spawn scope");
            var nested = new FrameTrace.SpawnTimer(Phase.Spawn);
            GC.Collect(0);
            nested.Finish(out _, prefab: "nested");
            Assert(FrameTrace.InSpawn, "lost outer scope");
            using (new FrameTrace.SpawnTimer(Phase.SpawnInstantiate))
            using (new FrameTrace.SpawnTimer(Phase.CllcAwake)) { }
            outer.Finish(out _, prefab: "outer");
            Assert(!FrameTrace.InSpawn, "spawn scope leaked");
            cycle.Dispose();
            Assert(before == log.DebugCount, "logging inside spawn timer");
            Time.frameCount++;
            PerformanceMetrics.Poll();
            string line = log.Debug.Last();
            Assert(log.DebugCount == before + 1 && line.Contains("frame=40") && line.Contains("nested") &&
                line.Contains("GC0") && line.Contains("outer") && line.Contains("CllcAwake") && line.Contains("SpawnInstantiate") &&
                line.Contains(" entries 407, cache hits 1"), "per-creature trace and query hits");
            for (int i = 0; i < 10; i++) new FrameTrace.SpawnTimer(Phase.Spawn).Finish(out _, prefab: "test" + i);
            Time.frameCount++;
            PerformanceMetrics.Poll();
            Assert(log.Debug.Last().Contains(" | 2 additional spawn calls in totals only") &&
                !log.Debug.Last().Contains("test9"), "bound detail per frame");
            new FrameTrace.SpawnTimer(Phase.SpawnHumanoidStart).Dispose();
            FrameTrace.Peak(Phase.SpawnHumanoidStart, "test", origin: 41);
            Time.frameCount++;
            PerformanceMetrics.Poll();
            Assert(log.Debug.Last().Contains(" source frame 41"),
                "deferred Start needs its source frame");
            log.DebugEnabled = false;
            PerformanceMetrics.Poll();
            Time.frameCount = 0;
        }

        static void TraceChecks()
        {
            var log = AllInOnePlugin.Log;
            var proxy = new CreationTrace { FirstAwake = 110, LastAwake = 175 };
            proxy.SetWindow(100, 200);
            Assert(proxy.BeforeAwake == 10 && proxy.AfterAwake == 25, "proxy clone boundaries");
            proxy.SetWindow(125, 180);
            Assert(proxy.BeforeAwake == -1 && proxy.AfterAwake == -1, "unrelated Awake leaked into clone");
            var samples = new FrameTrace.Sample[Enum.GetValues<Phase>().Length];
            int baseline = log.DebugCount;
            long step = Stopwatch.Frequency / 1000;
            void Sample(int frame, int start, int split)
            {
                samples[(int)Phase.PerformanceLog].Start = step * start;
                samples[(int)Phase.AllInOneLateUpdate].Start = step * (start + split);
                CrossingTrace.Accumulate(frame, .1f, samples, step * (start + 100), frame == 3);
            }
            for (int frame = -3; frame <= 1; ++frame)
            {
                CrossingTrace.Observe(frame, -5, 0);
                Sample(frame, (frame + 4) * 100, frame == -3 ? 80 : 20);
            }
            CrossingTrace.Observe(2, -4, 0);
            for (int frame = 2; frame < 14; ++frame)
            {
                CrossingTrace.Observe(frame, -4, 0);
                samples[(int)Phase.NearObject].Calls = frame == 8 ? 3 : 0;
                samples[(int)Phase.DistantObject].Calls = frame == 2 ? 2 : 0;
                samples[(int)Phase.Regenerate].Calls = frame == 2 || frame == 8 ? 2 : 0;
                Sample(frame, (frame + 4) * 100, 30);
            }
            Assert(log.DebugCount == baseline + 4 && log.Debug[baseline].Contains("(-4,0)") &&
                log.Debug[baseline].Contains("0–400 ms") && log.Debug[baseline+2].Contains("800–1200 ms") &&
                log.Debug[baseline].Contains((-1d).ToString("F1") + " ms") &&
                log.Debug[baseline+1].Contains(600d.ToString("F1") + " ms"),
                "crossing windows did not align to the first frame");
            Assert(log.Debug.Last().StartsWith("Crossing split at frame 2 ") &&
                log.Debug.Last().Contains($"Before 4 frames {20d:F2}/{80d:F2} ms, after 4 frames {30d:F2}/{70d:F2} ms") &&
                log.Debug.Last().Contains("terrain yields=1, distant overlaps=1, multiple rebuilds=1"), "crossing baseline, phase split or overlapping work");
            CrossingTrace.Observe(14, -5, 0);
            CrossingTrace.Reset();
            Sample(14, 1800, 30);
            Assert(log.DebugCount == baseline + 4, "incomplete window survived exit");
            int previous = log.DebugCount;
            long ms = System.Diagnostics.Stopwatch.Frequency / 1000;
            Assert(FrameTrace.Begin() == 0, "timing while disabled");
            log.DebugEnabled = true;
            Time.frameCount = 70;
            PerformanceMetrics.Poll();
            Time.unscaledDeltaTime = .01f;
            Assert(FrameTrace.Record(Phase.SpawnLocation, 101, 3 * ms), "first location");
            FrameTrace.Peak(Phase.SpawnLocation, "WoodHouse11", -3, 7, "Full");
            Assert(!FrameTrace.Record(Phase.SpawnLocation, 102, 2 * ms), "smaller sample replaced peak");
            Time.frameCount++;
            FrameTrace.DeferTile();
            FrameTrace.Record(Phase.UpdateCamera, 103, ms);
            var house = CreationTrace.Begin();
            house.Instantiate = 17 * ms;
            Assert(house.Finish(Phase.ProxyInstantiate, house.Instantiate), "proxy peak");
            FrameTrace.Record(Phase.CreateObjectsSorted, 104, ms);
            FrameTrace.Backlog(Phase.CreateObjectsSorted, 372);
            var create = CreationTrace.Begin();
            create.Start -= 2 * ms;
            create.Instantiate = ms;
            create.Tree = ms / 2;
            Assert(create.Finish(Phase.NearObject), "near timing");
            var cheap = CreationTrace.Begin();
            Assert(!cheap.Finish(Phase.NearObject), "cheap object replaced the peak");
            FrameTrace.Budget(1, 2 * ms);
            FrameTrace.Record(Phase.Regenerate, 105, ms);
            FrameTrace.Terrain(874, -3, 1, "Poke(2)", ms);
            FrameTrace.Terrain(874, -3, 1, "Poke(2)", ms);
            PerformanceMetrics.Poll();
            PerformanceMetrics.Poll();
            Assert(log.DebugCount == previous + 1 && log.Debug.Last().Contains("frame=70") &&
                log.Debug.Last().Contains("SpawnLocation ×2") && log.Debug.Last().Contains("QPC=101") &&
                log.Debug.Last().Contains("(-3,7) Full WoodHouse11") && !log.Debug.Last().Contains("UpdateCamera"),
                "inclusive stage threshold and previous frame isolation");
            Time.frameCount++;
            Time.unscaledDeltaTime = .05f;
            PerformanceMetrics.Poll();
            Assert(log.DebugCount == previous + 2 && log.Debug.Last().Contains("UpdateCamera") &&
                log.Debug.Last().Contains("ProxyInstantiate") && log.Debug.Last().Contains("TraceFormat") &&
                log.Debug.Last().Contains("TraceWrite") &&
                log.Debug.Last().Contains(string.Format(" shared work {0:F2}/{1:F2} ms", 2d, 1d)) &&
                log.Debug.Last().Contains(" | deferred terrain tiles 1") &&
                log.Debug.Last().Contains("Poke(2) ×2") && log.Debug.Last().Contains("372") &&
                log.Debug.Last().Contains(string.Format(" | {0} peak breakdown (ms) GetPrefab={1:F3} Instantiate={2:F3} Awake (including patches) ZNetView={3:F3} TreeBase={4:F3} Piece={5:F3} WearNTear={6:F3} StaticPhysics={7:F3}", Phase.NearObject, 0d,
                    ms * 1000d / Stopwatch.Frequency, 0d, (ms / 2) * 1000d / Stopwatch.Frequency, 0d, 0d, 0d)),
                "slow interval must preserve fast stages");
            FrameTrace.ReportIntervals();
            Assert(log.DebugCount == previous + 3 && log.Debug.Last().Contains(
                string.Format("Frame intervals over {0} frames, approximate P99 {1:F2} ms, peak {2:F2} ms, {3} above 25 ms, {4} over the shared work budget", 2, 50d, 50d, 1, 1)), "summary counted duplicate polls");
            previous++;
            FrameTrace.Record(Phase.CreateObjects, 104, 12 * ms);
            log.DebugEnabled = false;
            PerformanceMetrics.Poll();
            Time.frameCount++;
            log.DebugEnabled = true;
            PerformanceMetrics.Poll();
            Assert(log.DebugCount == previous + 2, "stale frame after toggling diagnostics");
            // Exercise the production two-frame buffers after history wraps.
            Time.unscaledDeltaTime = 1f / 64;
            for (int i = 1; i <= 240; ++i)
            {
                Time.frameCount++;
                Stopwatch.Now = i * Stopwatch.Frequency / 64;
                PerformanceMetrics.Poll();
                CrossingTrace.Observe(Time.frameCount, i < 160 ? 0 : 1, 0);
                if (i == 160) FrameTrace.DeferDistantForTerrain();
                FrameTrace.Record(Phase.AllInOneLateUpdate, Stopwatch.Now.Value + 3 * ms, 1);
            }
            Stopwatch.Now = null;
            Assert(log.Debug.Last().StartsWith($"Crossing split at frame {Time.frameCount - 80} ") &&
                log.Debug.Last().Contains($"Before 25 frames {3d:F2}/{12.625d:F2} ms, after 26 frames {3d:F2}/{12.625d:F2} ms") &&
                log.Debug.Last().Contains("terrain yields=1, distant overlaps=0, multiple rebuilds=0"), "poll timestamps, wrapped history or per-frame yield reset");
            Time.unscaledDeltaTime = 0;
            Time.frameCount = 0;
            log.DebugEnabled = false;
            PerformanceMetrics.Poll();
        }

        static void DisabledChecks()
        {
            var log = AllInOnePlugin.Log;
            log.DebugEnabled = true;
            PerformanceMetrics.Poll();
            var pending = PerformanceMetrics.Start();
            var sample = PerformanceMetrics.Measure(WorkKind.Grid);
            var mesh = FrameTrace.Measure(Phase.CaveChunk);
            StreamingStats.Clone(Phase.NearObject, 7, "pending", 1, -1, -1);
            StreamingStats.Staged(100);
            Assert(pending.Active && pending.Start > 0, "debug clock not wired");
            log.DebugEnabled = false;
            PerformanceMetrics.Stop();
            int reads = Stopwatch.Reads;
            Assert(!pending.Active && pending.ElapsedTicks == 0, "disabled during mesh swap");
            PerformanceMetrics.Poll();
            int messages = log.DebugCount;
            foreach (var phase in Enum.GetValues<Phase>())
            {
                using var trace = FrameTrace.Measure(phase);
                Assert(!trace.Timer.Active && FrameTrace.Begin() == 0, "disabled phase " + phase);
                FrameTrace.Peak(phase, "ignored");
                FrameTrace.Backlog(phase, 1);
            }
            foreach (var kind in Enum.GetValues<WorkKind>())
            {
                using var scope = PerformanceMetrics.Measure(kind);
                PerformanceMetrics.Count(kind, 1);
                PerformanceMetrics.Merge(kind, 1, 1, 1, 1);
            }
            new FrameTrace.SpawnTimer(Phase.Spawn).Dispose();
            FrameTrace.DeferTile();
            FrameTrace.Terrain(1, 2, 3, "ignored", 4);
            Assert(!StreamingStats.First(Phase.NearObject, 7), "requested prefab name while disabled");
            StreamingStats.Clone(Phase.NearObject, 7, "disabled", 1, -1, -1);
            StreamingStats.Deferred(true);
            StreamingStats.Forced();
            StreamingStats.House();
            StreamingStats.Replay(500, true);
            StreamingStats.Staged(10);
            StreamingStats.Report();
            static long DisabledAllocations()
            {
                long baseline = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 100000; i++)
                {
                    StreamingStats.Clone(Phase.NearObject, i, null, 1, -1, -1);
                    StreamingStats.Deferred(true);
                    StreamingStats.Replay(i, true);
                    using var trace = FrameTrace.Measure(Phase.CompassFormat);
                }
                return GC.GetAllocatedBytesForCurrentThread() - baseline;
            }
            long cold = DisabledAllocations();
            long allocated = DisabledAllocations();
            Console.WriteLine($"Disabled streaming diagnostics: {cold} then {allocated} bytes.");
            Assert(allocated == 0, "disabled streaming diagnostics allocated");
            PerformanceMetrics.Poll();
            Assert(Stopwatch.Reads == reads && log.DebugCount == messages, "disabled metrics read clock or wrote log");
            FrameBudget.Available(long.MaxValue);
            Assert(Stopwatch.Reads == reads + 1, "budget clock disabled");
            log.DebugEnabled = true;
            PerformanceMetrics.Poll();
            reads = Stopwatch.Reads;
            sample.Dispose();
            mesh.Dispose();
            Assert(!pending.Active && pending.ElapsedTicks == 0 && Stopwatch.Reads == reads,
                "re-enabled collection charged work from previous session");
            messages = log.DebugCount;
            StreamingStats.Report();
            Assert(log.DebugCount == messages && StreamingStats.First(Phase.NearObject, 7), "stale streaming diagnostics");
            StreamingStats.Clone(Phase.NearObject, 7, "sample", FrameBudget.Ticks(5), -1, -1);
            StreamingStats.Clone(Phase.NearObject, 7, null, FrameBudget.Ticks(11), 0, 0);
            Assert(!StreamingStats.First(Phase.NearObject, 7), "repeated prefab name lookup");
            StreamingStats.Report();
            StreamingStats.Report();
            Assert(log.DebugCount == messages + 2 && log.Debug.Last() == string.Format("Instantiate {0} {1} ×{2} total {3:F2} ms, mean {4:F3} ms, ≥4 ms ×{5}, ≥10 ms ×{6}. Peak {7:F3} ms at frame {8}, before first timed Awake {9:F3} ms, after last timed Awake {10:F3} ms.",
                Phase.NearObject, "sample", 2, 16d, 8d, 2, 1, 11d, Time.frameCount, 0d, 0d),
                "missing or duplicate prefab summary");
            log.DebugEnabled = false;
            PerformanceMetrics.Poll();
        }

        public static void Run()
        {
            PerformanceMetrics.Reset();
            DisabledChecks();
            RenderTimingChecks.Run();
            BudgetChecks();
            SharedBudgetChecks();
            AdaptiveBudgetChecks.Run();
            DisplayBudgetChecks.Run();
            LocationLeadTests.Run();
            MovementChecks();
            SpawnTraceChecks();
            TraceChecks();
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
                log.Debug[previous].Contains("compatibility check failed, using original queries"), "one status and one report per task");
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
            RoomChecks();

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
            object[] pass = [null];
            SpawnCall("Enter", pass);
            var interval = typeof(SpawnQueries).GetMethod("IntervalKey", Private)!;
            typeof(SpawnQueries).GetField("cacheKeys", Private)!.SetValue(null, true);
            foreach (var key in new[] { ("s", "Greyling", 1), ("e", "Greyling", 1),
                ("s", "Greyling", 12), ("s", "Greyling", 1), ("s", "Troll", 1) })
                Assert((int)interval.Invoke(null, [key.Item1, key.Item2, key.Item3])! ==
                    (key.Item1 + key.Item2 + key.Item3).GetStableHashCode(), "vanilla spawn interval key mismatch");
            typeof(SpawnQueries).GetField("cacheKeys", Private)!.SetValue(null, false);
            int before = source.Reads;
            int offReads = Stopwatch.Reads;
            Scan();
            Scan();
            Assert(source.Reads == before + 1 && Count(false) == 2 && Count(false) == 2 &&
                Count(true) == 1 && SpawnSystem.Counts == 2, "event and ordinary spawn counts");
            Assert(Stopwatch.Reads == offReads, "disabled scan and count must not touch the diagnostic clock");
            SpawnCall("BeforeSpawn", default(FrameTrace.SpawnTimer));
            Scan();
            Assert(source.Reads == before + 2, "spawn invalidation");
            SpawnCall("AfterSpawn", default(FrameTrace.SpawnTimer), new SpawnSystem.SpawnData());
            int calls = SpawnSystem.Counts;
            Count(false); Count(false);
            Assert(SpawnSystem.Counts == calls + 2, "postfix must discard nested queries");
            SpawnCall("Leave", pass);
            Scan();
            Assert(source.Reads == before + 3, "outside spawning scope");
            SectorChanges.Ready = false;
            SpawnCall("Enter", pass);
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
            SpawnCall("Leave", pass);
            SectorChanges.Rooms = true;
            SpawnCall("Enter", pass);
            before = source.Reads;
            source.Room = new();
            Scan();
            Assert(Count(false) == 4, "spawn scan must include trader room");
            source.Room = null;
            Scan();
            Assert(Count(false) == 3 && source.Reads == before + 1, "cached sector must recount after room removal");
            SpawnCall("Leave", pass);
            SectorChanges.Reset();
            previous = log.DebugCount;
            SpawnQueries.Report();
            Assert(log.DebugCount == previous, "unexpected spawn diagnostics outside debug mode");
            log.DebugEnabled = true;
            PerformanceMetrics.Poll();
            object[] state = [default(FrameTrace.SpawnTimer)];
            SpawnCall("Enter", pass);
            var start = pass[0];
            int timedReads = Stopwatch.Reads;
            Scan();
            Count(false);
            Assert(Stopwatch.Reads == timedReads + 4, "spawn scan and count each need one timestamp pair");
            timedReads = Stopwatch.Reads;
            typeof(SceneQueries).GetMethod("Find", Private)!.Invoke(null,
                [source, new Vector2s(2), new SimulationDistance(3), new List<ZDO>(), new List<ZDO>()]);
            Assert(Stopwatch.Reads == timedReads + 2, "scene summary and detail double timed the same query");
            SpawnCall("BeforeSpawn", state);
            SpawnCall("AfterSpawn", state[0], new SpawnSystem.SpawnData());
            SpawnCall("Leave", start);
            Assert(log.DebugCount == previous, "logging inside spawn");
            Time.unscaledTime += 31;
            PerformanceMetrics.Poll();
            Assert(log.Debug[previous].Contains("running every sector query and reusing creature counts only within each result") &&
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
            Client.DisplayWork.Tick();
            Time.frameCount++;
            Client.DisplayWork.Tick();
            Assert(Client.BuildingBatch.Trace == "TBBT", "display scheduling fairness");
            for (int i = 0; i < 8; ++i)
            {
                Time.frameCount++;
                Client.DisplayWork.Tick();
            }
            Assert(Client.BuildingBatch.Guaranteed == "TBTB", "minimum display work under contention");
            Console.WriteLine("Sector epochs, spawn passes, support callbacks and display scheduling passed.");
        }
    }

    readonly record struct Vector2s(int X) { public int x => X; public int y => 0; }
    readonly record struct SimulationDistance(int Near);
    class ZDO { public bool Distant { get; set; } }
    class ZNetScene {}
    class ZDOMan
    {
        public readonly List<ZDO> Near = [new(), new()], Far = [new()];
        public int Reads, Callbacks;
        public ZDO Room;
        public void FindSectorObjects(Vector2s zone, SimulationDistance distance, List<ZDO> local, List<ZDO> far)
        {
            if (SectorQueryCache.Prefix(local, far, out var state))
            {
                Reads++;
                local.AddRange(Near);
                far?.AddRange(Far);
            }
            SectorQueryCache.Postfix(local, far, state);
            Callbacks++;
            if (Room != null) local.Add(Room);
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
    static class SpawnTimings
    {
        internal static void Report() { }
        internal static void Reset() { }
    }
    static class ModHooks
    {
        public const string Levels = "org.bepinex.plugins.creaturelevelcontrol", Trader = "p0kahontazz.immersivetrader";
        public static string Version = "5.0.7", TraderVersion = "1.6.9";
        public static bool Matches(string guid, string version, Assembly assembly) =>
            assembly == typeof(ModHooks).Assembly && version == (guid == Levels ? Version : guid == Trader ? TraderVersion : "1.11.0");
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
    }
}
namespace AllInOne { static class Settings { public static bool Ready => true; public static bool Dedicated { get; set; } } }
namespace CreatureLevelControl
{
    class CreatureLevelControl
    {
        public class PatchSpawnLevelSpawnSystem { public static void Prefix() {} public static void Transpiler() {} }
    }
}
namespace HypnoCode.Sea
{
    class SeaLabPatches { public class NoCreatures { public static void Prefix() {} } }
    class SeaPiecePatches { public class NoCollapse { public static bool Prefix() => true; } }
}
namespace HypnoCode.Dungeons { class KeepRoomsAlive { public static void Postfix() {} } }
namespace Seasons
{
    class WearNTear_OnDestroy_SnowRuntime { public static void Prefix() {} }
    class WearNTear_OnDestroy_PooledCaps { public static void Prefix() {} }
}
namespace AllInOne.CommunityPatch.Client
{
    static class BuildingBatch
    {
        public static string Trace = "", Guaranteed = "";
        public static void Tick(long until, bool guarantee)
        {
            Trace += "B";
            if (guarantee) Guaranteed += "B";
        }
    }
    static class TerrainEdges
    {
        public static void Tick(long until, bool guarantee)
        {
            BuildingBatch.Trace += "T";
            if (guarantee) BuildingBatch.Guaranteed += "T";
        }
    }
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
            // Immersive Trader affects FindSectorObjects only. Reuse the
            // lower-level FindObjects scan within a poll under that profile.
            CommunityPatch.SectorChanges.Rooms = true;
            scans = 0;
            for (int i = 0; i < 32; i++)
            {
                var candidates = areas.Read(new(0), 25, true);
                if (candidates.Count != 2 || !ReferenceEquals(candidates[0], World[^2]) ||
                    !ReferenceEquals(candidates[1], World[^1])) throw new Exception("Trader changed storage order.");
            }
            if (scans != 1) throw new Exception("Trader disabled ground scan reuse.");
            World.Add(new ZDO(1));
            CommunityPatch.SectorChanges.Changed();
            if (areas.Read(new(0), 25, true).Count != 3 || scans != 2)
                throw new Exception("Trader scan ignored sector change.");
            World.RemoveAt(World.Count - 1);
            areas.Clear();
            if (areas.Read(new(0), 25, true).Count != 2 || scans != 3)
                throw new Exception("Trader scan crossed poll boundary.");
            CommunityPatch.SectorChanges.Rooms = false;
            scans = 0;
            areas.Read(new(0), 25, true);
            World.Add(new ZDO(1));
            if (areas.Read(new(0), 25, true).Count != 3 || scans != 2)
                throw new Exception("Missing hooks must force a fresh scan.");
            areas.Clear();
        }
    }
}
