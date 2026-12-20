using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using AllInOne.CommunityPatch;
using UnityEngine;
using Biome = Heightmap.Biome;

static class LoadingChecks
{
    internal static Action<Heightmap, WorldGenerator, Vector3> Original, Patched;
    const BindingFlags Hidden = BindingFlags.Static | BindingFlags.NonPublic;
    static T Blank<T>() => (T)RuntimeHelpers.GetUninitializedObject(typeof(T));
    static void Assert(bool ok, string msg)
    {
        if (!ok) throw new Exception(msg);
    }

    internal static void Run()
    {
        Colors();
        Bake();
        Streams();
        Sectors();
    }

    static void Colors()
    {
        typeof(TerrainMeshJobs).GetField("colors", Hidden).SetValue(null, true);
        var tile = Blank<Heightmap>();
        var gen = Blank<WorldGenerator>();
        gen.m_world = Blank<World>();
        var map = gen.m_world.m_biomeData = Blank<AltBiomeWorldData>();
        map.PointsGenerated = map.SectorsCalculated = true;
        map.PointSectors = new BiomeSector[2048, 2048];
        BiomeSector Sector(Biome biome) => new(null, biome);
        var a = Sector(Biome.Swamp);
        var b = Sector(Biome.Mistlands);
        var c = Sector(Biome.AshLands);
        var d = Sector(Biome.Mountain);
        var alt = Blank<AltBiome>();
        alt.m_terrainTextureOverride = Biome.BlackForest;
        c.AltBiomes.Add(alt);
        var mixed = new[] { a, b, c, d };
        for (int y = 980; y < 1110; y++)
            for (int x = 980; x < 1110; x++) map.PointSectors[x, y] = mixed[(x + 3 * y) % 4];
        var origin = new Vector3(-63.125f, 0, -111.75f);
        long vertices = 0;
        int cases = 0;
        void Compare(int width, BiomeSector[] corners, bool distant)
        {
            tile.m_scale = 2.125f;
            tile.m_width = width;
            tile.m_cornerBiomes = corners;
            tile.m_isDistantLod = distant;
            Original(tile, gen, origin);
            var colors = Heightmap.s_tempColors.ToArray();
            var uv = Heightmap.s_tempUVs.ToArray();
            Patched(tile, gen, origin);
            Assert(colors.Length == (width + 1) * (width + 1) &&
                MemoryMarshal.AsBytes(colors.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(Heightmap.s_tempColors))),
                "Vertex colors " + width);
            Assert(MemoryMarshal.AsBytes(uv.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(Heightmap.s_tempUVs))),
                "UV mismatch " + width);
            vertices += colors.Length;
            ++cases;
        }
        foreach (int width in new[] { 32, 47, 64, 128, 256 })
        {
            Compare(width, [b, b, b, b], false);
            Compare(width, mixed, false);
            Compare(width, mixed, false);
            alt.m_terrainTextureOverride = Biome.Plains;
            Compare(width, mixed, false);
            Compare(width, mixed, true);
            alt.m_terrainTextureOverride = Biome.BlackForest;
        }
        Assert(CpuWork.Limit < 2 || typeof(TerrainMeshJobs).GetField("far", Hidden).GetValue(null) != null,
            "Parallel branch not exercised");
        var serial = typeof(TerrainMeshJobs).GetField("serialDistant", Hidden);
        serial.SetValue(null, true);
        Compare(64, mixed, true);
        Compare(128, mixed, true);
        serial.SetValue(null, false);
        if (CpuWork.Limit > 1) TerrainCompatibilityChecks.SeasonsOnCaller(tile, gen, origin);
        Compare(16, mixed, false);
        if (CpuWork.TryEnter())
        {
            try
            {
                Compare(47, mixed, false);
                Compare(47, mixed, true);
                foreach (var field in new[] { "near", "far" })
                    Assert(((VertexGrid)typeof(TerrainMeshJobs).GetField(field, Hidden).GetValue(null)).Width == 47,
                        "Busy worker must still reuse the serial grid");
                Assert(!CpuWork.TryEnter(), "Grid released another task's worker slot");
            }
            finally { CpuWork.Leave(); }
        }
        System.Console.WriteLine($"Mesh: {cases} near/far grids, {vertices} bit-identical RGBA and UV pairs.");
        var reversed = mixed.Reverse().ToArray();
        void Measure(Action<Heightmap, WorldGenerator, Vector3> render)
        {
            tile.m_isDistantLod = false;
            tile.m_width = 64;
            for (int i = 0; i < 100; ++i)
            {
                tile.m_cornerBiomes = i % 2 == 0 ? mixed : reversed;
                render(tile, gen, origin);
            }
        }
        Checks.Benchmark("100 changing 65x65 vertex grids", () => Measure(Original), () => Measure(Patched));
        foreach (int width in new[] { 32, 64, 128 })
        {
            var grid = new VertexGrid(width);
            var pa = VertexPalette.Capture(mixed);
            var pb = VertexPalette.Capture(reversed);
            int iterations = width == 128 ? 20 : 100;
            void Run(int workers)
            {
                for (int j = 0; j < iterations; ++j) grid.Nearby(j % 2 == 0 ? pa : pb, workers);
            }
            Checks.Benchmark($"nearby width {width}, serial vs {CpuWork.Limit} stripes", () => Run(1), () => Run(CpuWork.Limit));
            Run(1);
            long start = GC.GetAllocatedBytesForCurrentThread();
            Run(1);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - start;
            Assert(allocated == 0, "Serial palette fill allocated a closure");
            Assert(!TerrainMeshJobs.CanOverlap(width, pb, grid), "Cached grid scheduled bake");
            Assert(TerrainMeshJobs.CanOverlap(width, pa, grid) == (width >= 64), "Wrong bake threshold");
            Assert(!TerrainMeshJobs.CanOverlap(width, new VertexPalette(pa.A, pa.A, pa.A, pa.A), grid),
                "Uniform tile scheduled bake");
            System.Console.WriteLine($"nearby width {width}, {iterations} serial builds allocated {allocated} bytes");
        }
        TerrainMeshJobs.Reset();
        Compare(32, mixed, false);
    }

    static void Bake()
    {
        using var ready = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        int caller = Environment.CurrentManagedThreadId;
        bool done = false;
        TerrainMeshJobs.Overlap(() =>
        {
            Assert(Environment.CurrentManagedThreadId != caller, "Baking ran on caller");
            ready.Set();
            Assert(release.Wait(5000), "Color task not concurrent");
            done = true;
        }, () =>
        {
            Assert(ready.Wait(5000), "Bake not concurrent");
            release.Set();
        });
        Assert(done, "Assignment before bake");
        done = false;
        try { TerrainMeshJobs.Overlap(() => done = true, () => throw new InvalidOperationException()); }
        catch (InvalidOperationException) { Assert(done, "Color exception did not join bake"); }
        try { TerrainMeshJobs.Overlap(() => throw new IOException(), () => { }); throw new Exception("Hidden bake error"); }
        catch (IOException) { }
        System.Console.WriteLine("Bake orchestration: overlap, completion barrier and worker failures passed.");
    }

    sealed class Fault(byte[] bytes, bool permanent) : MemoryStream(bytes)
    {
        int calls;
        internal bool Worker;
        readonly int owner = Environment.CurrentManagedThreadId;
        public override int Read(byte[] buffer, int offset, int count)
        {
            if (Environment.CurrentManagedThreadId != owner) Worker = true;
            if (++calls == 2 || (permanent && calls > 2))
            {
                base.ReadByte();
                throw new IOException("Injected read failure");
            }
            return base.Read(buffer, offset, count);
        }
    }

    static object Invoke(string method, params object[] args) =>
        typeof(WorldLoading).GetMethod(method, Hidden).Invoke(null, args);

    static void Enable(string name) => typeof(WorldLoading).GetField(name, Hidden).SetValue(null, true);

    static void Streams()
    {
        byte[] bytes = new byte[2 * 1024 * 1024 + 121];
        new System.Random(602).NextBytes(bytes);
        var fault = new Fault(bytes, false);
        using (var reader = new BinaryReader(new ChunkReadAhead(new BinaryReader(fault), new byte[32768], new byte[32768])))
        {
            Assert(reader.ReadBytes(bytes.Length + 4).SequenceEqual(bytes), "Read-ahead bytes");
            Assert(fault.Worker && reader.BaseStream.Position == bytes.Length, "Missing worker or wrong position");
            reader.BaseStream.Seek(-500, SeekOrigin.End);
            Assert(reader.ReadBytes(500).SequenceEqual(bytes[^500..]), "Seek from end");
        }
        Assert(!fault.CanRead, "Leaked input");
        using (var input = new ChunkReadAhead(new BinaryReader(new Fault(bytes, true)), new byte[128], new byte[128]))
        {
            input.ReadByte();
            try { Assert(input.Read(new byte[127], 0, 127) == 127, "Read tail"); input.ReadByte(); throw new Exception("Read failure suppressed"); }
            catch (IOException) { }
        }
        using (var reader = new BinaryReader(new ChunkReadAhead(new BinaryReader(new MemoryStream(bytes)),
            new byte[4096], new byte[4096])))
        {
            reader.ReadByte();
            Assert(reader.BaseStream.Seek(4094, SeekOrigin.Current) == 4095, "Seek with pending worker");
            Assert(reader.ReadInt32() == BitConverter.ToInt32(bytes, 4095), "Split integer");
            reader.BaseStream.Position = 0;
            Assert(reader.ReadInt32() == BitConverter.ToInt32(bytes), "Rewind");
        }
        string path = Path.GetTempFileName();
        Enable("chunks");
        Enable("files");
        Invoke("AllInOne_BeginChunks", Blank<ZDOMan>(), null);
        try
        {
            File.WriteAllBytes(path, bytes);
            long ReadFile(bool optimized)
            {
                using var data = optimized ? (SaveFileHelper.SaveReader)Invoke("Open", path, FileHelpers.FileSource.Local)
                    : SaveFileHelper.CreateZPackageForReading(path, FileHelpers.FileSource.Local);
                long sum = 0;
                for (int i = 0; i < bytes.Length / 4; ++i) sum += data.Pkg.ReadInt();
                return sum;
            }
            long before = 0, after = 0;
            Checks.Benchmark("2 MiB local chunk, 524,318 integers", () => before = ReadFile(false), () => after = ReadFile(true));
            Assert(before == after, "Package read mismatch");
            using var saved = (SaveFileHelper.SaveReader)Invoke("Open", path, FileHelpers.FileSource.Local);
            Assert(saved.m_reader.BaseStream is BufferedStream stream && stream.UnderlyingStream is ChunkReadAhead,
                "Local input path");
            Assert(ReferenceEquals(saved.Pkg.m_reader, saved.m_reader), "Save reader handoff");
            for (int i = 0; i < bytes.Length / 4; ++i)
                Assert(saved.Pkg.ReadInt() == BitConverter.ToInt32(bytes, i * 4), "Package integer");
            Assert(saved.Pkg.ReadByte() == bytes[^1], "Final byte");
            try { saved.Pkg.ReadByte(); throw new Exception("EOF suppressed"); }
            catch (EndOfStreamException) { }
        }
        finally
        {
            Invoke("AllInOne_EndChunks", new object[] { null });
            File.Delete(path);
            WorldLoading.Reset();
        }
        System.Console.WriteLine($"Read-ahead: {bytes.Length} bytes via game reader, seek, retry, persistent error and EOF passed.");
    }

    static ZDOMan Manager()
    {
        var manager = Blank<ZDOMan>();
        manager.m_objectsBySector = new List<ZDO>[512 * 512];
        typeof(ZDOMan).GetField("m_dirtyChunks").SetValue(manager, new HashSet<ZoneSystem.ChunkIndex>[] { new(), new() });
        return manager;
    }

    static void Sectors()
    {
        var random = new System.Random(661);
        var records = new List<ZDO>();
        for (int i = 0; i < 100000; ++i)
        {
            var item = Blank<ZDO>();
            item.m_uid = new ZDOID(123, (uint)(i + 1));
            item.m_position = i % 7 == 0 ? new Vector3(-32.01f, 300, 32) :
                new Vector3(random.Next(-4000, 4000), 4, random.Next(-4000, 4000));
            item.Persistent = i % 2 == 0;
            records.Add(item);
        }
        Enable("chunks");
        void Load(ZDOMan manager, bool optimized)
        {
            var dictionary = new Dictionary<ZDOID, ZDO>(records.Count);
            if (optimized) Invoke("AllInOne_BeginChunks", manager, null);
            try
            {
                var first = optimized ? (List<ZDO>.Enumerator)Invoke("Index", records) : records.GetEnumerator();
                while (first.MoveNext()) dictionary.Add(first.Current.m_uid, first.Current);
                var second = optimized ? (List<ZDO>.Enumerator)Invoke("Register", records) : records.GetEnumerator();
                while (second.MoveNext())
                {
                    var obj = second.Current;
                    manager.InitialAddToSector(obj, ZoneSystem.GetSectorIndex(obj.GetPosition()));
                }
                Assert(dictionary.Count == records.Count, "Dictionary population");
            }
            finally { if (optimized) Invoke("AllInOne_EndChunks", new object[] { null }); }
        }
        {
            var expected = Manager();
            var actual = Manager();
            Load(expected, false);
            Load(actual, true);
            Assert(actual.DirtyChunks.SetEquals(expected.DirtyChunks), "Dirty chunks");
            for (int i = 0; i < expected.m_objectsBySector.Length; ++i)
            {
                var a = actual.m_objectsBySector[i];
                var b = expected.m_objectsBySector[i];
                Assert(a == null ? b == null : a.SequenceEqual(b, ReferenceEqualityComparer.Instance), "Sector order");
            }
        }
        Checks.Benchmark("100,000 scattered objects, dictionary and sectors",
            () => Load(Manager(), false), () => Load(Manager(), true));
        // SaveChunks writes objects in sector order within each chunk.
        for (int i = 0; i < records.Count; ++i)
            records[i].m_position = new Vector3((i / 50 % 64) * 64, 30, (i / 3200) * 64);
        if (CpuWork.Limit > 1)
        {
            Invoke("AllInOne_BeginChunks", Manager(), null);
            Invoke("Index", records);
            Assert(!CpuWork.TryEnter(), "Missing background indexing");
            Invoke("AllInOne_EndChunks", new object[] { null });
            Assert(CpuWork.TryEnter(), "Aborted loader retained worker budget");
            CpuWork.Leave();
        }
        // A second run in an earlier sector must append in order.
        records[^1].m_position = records[0].m_position;
        var baseline = Manager();
        var changed = Manager();
        Load(baseline, false);
        Load(changed, true);
        Assert(CpuWork.Limit == 1 || SectorChanges.Version == records.Count, "Index path disabled");
        for (int i = 0; i < baseline.m_objectsBySector.Length; ++i)
        {
            var a = baseline.m_objectsBySector[i];
            var b = changed.m_objectsBySector[i];
            Assert(a == null ? b == null : a.SequenceEqual(b, ReferenceEqualityComparer.Instance), "Grouped order");
        }
        Assert(changed.DirtyChunks.SetEquals(baseline.DirtyChunks), "Grouped dirty chunks");
        var occupied = Manager();
        var end = records[^2].GetSectorIndex().Sector;
        occupied.m_objectsBySector[end] = new List<ZDO> { records[0] };
        int version = SectorChanges.Version;
        Load(occupied, true);
        Assert(occupied.m_objectsBySector[end].Count == baseline.m_objectsBySector[end].Count + 1 &&
            occupied.m_objectsBySector[end][0] == records[0] && SectorChanges.Version == version &&
            occupied.m_objectsBySector.Sum(list => list?.Count ?? 0) == records.Count + 1, "Partial sector publication");
        Checks.Benchmark("100,000 objects grouped by sector",
            () => Load(Manager(), false), () => Load(Manager(), true));
        WorldLoading.Reset();
        System.Console.WriteLine($"Load: {records.Count} objects, sector order and dirty flags matched for grouped and scattered records.");
    }
}
