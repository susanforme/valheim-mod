using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using AllInOne.CommunityPatch;
using UnityEngine;
using Tile = HeightmapBuilder.HMBuildData;

static class Checks
{
    const BindingFlags Hidden = BindingFlags.Static | BindingFlags.NonPublic;

    static void Assert(bool ok, string what)
    {
        if (!ok) throw new Exception(what);
    }

    public static void Run()
    {
        var optimized = Bindings.Verify();
        WorldChecks.Run();
        BatchChecks.Run();
        LoadingChecks.Run();
        MulticoreChecks.Run();
        RenderChecks.Run();
        SimulationChecks.Run();
        Terrain(optimized);
        Saves();
    }

    // Opt-in because timings under a concurrently running suite aren't comparable.
    internal static void Benchmark(string label, Action serial, Action parallel)
    {
        if (Environment.GetEnvironmentVariable("AIO_CPU_BENCH") != "1" || CpuWork.Limit < 2) return;
        double Measure(Action action)
        {
            // Keep a collection caused by one path out of the other path's timing.
            GC.Collect(2, GCCollectionMode.Forced, blocking: true);
            var timer = Stopwatch.StartNew();
            action();
            return timer.Elapsed.TotalMilliseconds;
        }
        var old = new double[9];
        var next = new double[9];
        for (int i = -3; i < old.Length; i++)
        {
            if (i < 0) { serial(); parallel(); continue; }
            if (i % 2 == 0) { old[i] = Measure(serial); next[i] = Measure(parallel); }
            else { next[i] = Measure(parallel); old[i] = Measure(serial); }
        }
        Array.Sort(old);
        Array.Sort(next);
        System.Console.WriteLine($"{label}, median ms over 9 pairs: {old[4]:F2} -> {next[4]:F2}");
    }

    static void Terrain(Action<HeightmapBuilder, Tile> optimized)
    {
        var world = (World)RuntimeHelpers.GetUninitializedObject(typeof(World));
        var gen = (WorldGenerator)RuntimeHelpers.GetUninitializedObject(typeof(WorldGenerator));
        gen.m_world = world;
        gen.m_riverCacheLock = new();
        gen.m_riverPoints = new();
        gen.m_cachedRiverGrid = new Vector2i(int.MinValue, int.MinValue);
        gen.m_riverPoints[gen.GetRiverGrid(0, 0)] = [new WorldGenerator.RiverPoint(new Vector2(1, 2), 32)];
        gen.m_offset0 = 1241;
        gen.m_offset1 = -3214;
        gen.m_offset2 = 6712;
        gen.m_offset3 = -8215;
        gen.m_offset4 = 4232;
        gen.maxMarshDistance = 6000;
        gen.minDarklandNoise = 0.4f;
        WorldGenerator.m_noiseGen = new FastNoise(4);
        WorldGenerator.m_instance = gen;
        var builder = (HeightmapBuilder)RuntimeHelpers.GetUninitializedObject(typeof(HeightmapBuilder));
        typeof(TerrainJobs).GetField("compatible", Hidden).SetValue(null, true);
        TerrainJobs.Poll();
        TerrainJobs.Poll();
        long points = 0;
        int mixed = 0, uniform = 0;
        var pairs = new List<(Tile, Tile)>();
        void Compare(int x, int z, int width, float scale, bool distant)
        {
            Tile Create() => new(new Vector3(x, 0, z), width, scale, distant, gen);
            var expected = Create();
            var actual = Create();
            builder.Build(expected);
            optimized(builder, actual);
            TerrainJobs.Poll();
            Assert(MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(expected.m_baseHeights)).SequenceEqual(
                MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(actual.m_baseHeights))), $"Height mismatch {x}/{z}");
            Assert(MemoryMarshal.AsBytes(expected.m_baseMask.AsSpan()).SequenceEqual(
                MemoryMarshal.AsBytes(actual.m_baseMask.AsSpan())), $"Color mismatch {x}/{z}");
            Assert(expected.m_cornerBiomes.SequenceEqual(actual.m_cornerBiomes), "Corner sectors");
            if (!distant)
            {
                var corners = new HashSet<Heightmap.Biome>();
                foreach (int dx in new[] { -1, 1 })
                foreach (int dz in new[] { -1, 1 })
                    corners.Add(gen.GetBiome(x + dx * width * scale / 2, z + dz * width * scale / 2));
                if (corners.Count == 1) uniform++;
                else mixed++;
            }
            pairs.Add((expected, actual));
            points += expected.m_baseHeights.Count;
        }
        Compare(0, 0, 32, 0.125f, false);
        Compare(-960, 1200, 33, 1.3f, false);
        for (int i = -6; i <= 6; i++) Compare(i * 875, i * 1181, 64, 2, false);
        Compare(-4100, -6400, 64, 8, true);
        Compare(7300, 5100, 128, 3.7f, true);
        foreach (var (expected, actual) in pairs)
        {
            Assert(MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(expected.m_baseHeights)).SequenceEqual(
                MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(actual.m_baseHeights))), "Later tile overwrote earlier heights");
            Assert(MemoryMarshal.AsBytes(expected.m_baseMask.AsSpan()).SequenceEqual(
                MemoryMarshal.AsBytes(actual.m_baseMask.AsSpan())), "Later tile overwrote earlier masks");
        }
        Assert(mixed > 0 && uniform > 0, "Mixed and single biome coverage");
        System.Console.WriteLine($"Terrain with deterministic noise, {pairs.Count} tiles, " +
            $"{points} bit-identical height and RGBA samples, {PerformanceMetrics.Tiles} parallel tiles, worker limit {CpuWork.Limit}.");
        if (CpuWork.Limit > 1)
        {
            Assert(PerformanceMetrics.Tiles == pairs.Count && PerformanceMetrics.Points == points, "Parallel branch skipped");
            Benchmark("17 tiles, synthetic noise",
                () => { foreach (var pair in pairs) builder.Build(pair.Item1); },
                () => { foreach (var pair in pairs) optimized(builder, pair.Item2); });
            TerrainJobs.Poll();
            long previous = PerformanceMetrics.Tiles;
            Assert(CpuWork.TryEnter(), "Worker reservation leaked");
            try { Compare(0, 0, 64, 2, false); }
            finally { CpuWork.Leave(); }
            Assert(PerformanceMetrics.Tiles == previous, "Nested workers");
        }
        else Assert(PerformanceMetrics.Tiles == 0, "Low core count must keep the serial path");
        var terrain = TerrainCompatibilityChecks.Islands();
        TerrainJobs.Reset();
        typeof(TerrainJobs).GetField("trader", Hidden).SetValue(null, terrain);
        typeof(TerrainJobs).GetField("compatible", Hidden).SetValue(null, true);
        TerrainJobs.Poll();
        TerrainJobs.Poll();
        var before = PerformanceMetrics.Tiles;
        Compare(0, 0, 64, 2, false);
        Assert(PerformanceMetrics.Tiles == before, "Island ran on workers");
        Compare(-1200, 1200, 64, 2, false);
        Assert(PerformanceMetrics.Tiles == before + (CpuWork.Limit > 1 ? 1 : 0), "Ordinary terrain lost parallel path");
        HypnoCode.Sea.SeaTerrain.Table = [];
        Compare(0, 0, 64, 2, false);
        Assert(PerformanceMetrics.Tiles == before + (CpuWork.Limit > 1 ? 2 : 0), "Old island layout persisted");
        long calls = PerformanceMetrics.Tiles;
        world.m_biomeData = (AltBiomeWorldData)RuntimeHelpers.GetUninitializedObject(typeof(AltBiomeWorldData));
        Compare(5, -12, 32, 2, false);
        Assert(calls == PerformanceMetrics.Tiles, "World still generating");
        world.m_biomeData = null;
        TerrainJobs.Reset();
        Compare(0, 0, 64, 2, false);
        Assert(calls == PerformanceMetrics.Tiles, "Work continued after reset");
        gen.m_riverCacheLock.Dispose();
    }

    static void Saves()
    {
        ZDOID.Reset();
        var ids = new HashSet<ZDOID>();
        Assert(!ChunkSnapshot.HasParallelWork(), "Empty save scheduled workers");
        static void Add<T>(Dictionary<ZDOID, BinarySearchDictionary<int, T>> table, ZDOID id, T value)
        {
            var fields = new BinarySearchDictionary<int, T>();
            fields.Add(17, value);
            table.Add(id, fields);
        }
        for (uint i = 0; i < 20000; i++)
        {
            var id = new ZDOID(123, i);
            if (i % 4 != 0) ids.Add(id);
            Add(ZDOExtraData.s_ints, id, (int)i);
            Add(ZDOExtraData.s_floats, id, i / 3f);
            Add(ZDOExtraData.s_longs, id, (long)i);
            if (i % 3 != 0) continue;
            Add(ZDOExtraData.s_strings, id, i.ToString());
            Add(ZDOExtraData.s_vec3, id, new Vector3(i, 2, 3));
            Add(ZDOExtraData.s_quats, id, new Quaternion(1, 2, 3, i));
            Add(ZDOExtraData.s_byteArrays, id, BitConverter.GetBytes(i));
        }
        typeof(ChunkSnapshot).GetField("included", Hidden).SetValue(null, ids);
        if (CpuWork.Limit > 1) Assert(ChunkSnapshot.TryBatch(), "Large snapshot skipped");
        else ChunkSnapshot.CloneBatch(ids);
        void Verify<T>(Dictionary<ZDOID, BinarySearchDictionary<int, T>> live,
            Dictionary<ZDOID, BinarySearchDictionary<int, T>> saved)
        {
            Assert(saved.Keys.SequenceEqual(ChunkSnapshot.CopyFields(live, ids).Keys), "Serial snapshot order");
            foreach (var (key, fields) in live)
            {
                Assert(saved.TryGetValue(key, out var copy) == ids.Contains(key), "Wrong save membership");
                if (copy != null) Assert(!ReferenceEquals(fields, copy) &&
                    EqualityComparer<T>.Default.Equals(fields[17], copy[17]), "Changed field or aliased container");
            }
        }
        Verify(ZDOExtraData.s_ints, ZDOExtraData.s_saveInts);
        Verify(ZDOExtraData.s_floats, ZDOExtraData.s_saveFloats);
        Verify(ZDOExtraData.s_longs, ZDOExtraData.s_saveLongs);
        Verify(ZDOExtraData.s_strings, ZDOExtraData.s_saveStrings);
        Verify(ZDOExtraData.s_vec3, ZDOExtraData.s_saveVec3s);
        Verify(ZDOExtraData.s_quats, ZDOExtraData.s_saveQuats);
        Verify(ZDOExtraData.s_byteArrays, ZDOExtraData.s_saveByteArrays);
        Benchmark("15,000 selected ZDOs, field copy", () =>
        {
            ZDOExtraData.s_saveFloats = ChunkSnapshot.CopyFields(ZDOExtraData.s_floats, ids);
            ZDOExtraData.s_saveVec3s = ChunkSnapshot.CopyFields(ZDOExtraData.s_vec3, ids);
            ZDOExtraData.s_saveQuats = ChunkSnapshot.CopyFields(ZDOExtraData.s_quats, ids);
            ZDOExtraData.s_saveInts = ChunkSnapshot.CopyFields(ZDOExtraData.s_ints, ids);
            ZDOExtraData.s_saveLongs = ChunkSnapshot.CopyFields(ZDOExtraData.s_longs, ids);
            ZDOExtraData.s_saveStrings = ChunkSnapshot.CopyFields(ZDOExtraData.s_strings, ids);
            ZDOExtraData.s_saveByteArrays = ChunkSnapshot.CopyFields(ZDOExtraData.s_byteArrays, ids);
        }, () => ChunkSnapshot.CloneBatch(ids));
        var ints = ZDOExtraData.s_saveInts;
        var bytes = ZDOExtraData.s_saveByteArrays;
        var bad = bytes.Keys.First();
        ZDOExtraData.s_byteArrays[bad] = null;
        try { ChunkSnapshot.CloneBatch(ids); throw new Exception("Expected failed worker"); }
        catch (AggregateException e) when (e.GetBaseException() is NullReferenceException) { }
        Assert(ints == ZDOExtraData.s_saveInts && bytes == ZDOExtraData.s_saveByteArrays, "Partial commit");
        ZDOExtraData.s_floats.Clear();
        ZDOExtraData.s_longs.Clear();
        ZDOExtraData.s_strings.Clear();
        ZDOExtraData.s_vec3.Clear();
        ZDOExtraData.s_quats.Clear();
        ZDOExtraData.s_byteArrays.Clear();
        Assert(!ChunkSnapshot.TryBatch(), "Single-table save scheduled workers");
        ids.Clear();
        Assert(!ChunkSnapshot.TryBatch(), "Small batch started workers");
        System.Console.WriteLine("20,000 ZDOs, 15,000 selected. All seven snapshots matched. Worker failure preserved the previous snapshot.");
    }
}
