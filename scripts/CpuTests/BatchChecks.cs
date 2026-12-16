using System.Reflection;
using System.Reflection.Emit;
using AllInOne.CommunityPatch;
using UnityEngine;

static class BatchChecks
{
    internal static readonly Dictionary<Type, DynamicMethod> Getters = new();
    internal static Func<Vector2s, Vector3, SimulationDistance, float, bool> Area;
    static void Enable(Type patch, string field = "compatible") =>
        patch.GetField(field, BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
    static void Assert(bool ok, string detail)
    {
        if (!ok) throw new Exception(detail);
    }

    internal static void Run()
    {
        Bounds();
        Fields();
        Mist();
        Vegetation();
    }

    static void Bounds()
    {
        var rng = new System.Random(5107);
        int checks = 0;
        foreach (var zone in new[] { new Vector2s(0, 0), new Vector2s(-95, 70), new Vector2s(71, -41) })
        foreach (float size in new[] { 32f, 64f, 80.5f })
        foreach (int near in Enumerable.Range(1, 5))
        foreach (bool classic in new[] { false, true })
        {
            var distance = new SimulationDistance(near, 2, classic);
            var area = new ActiveAreas.Bounds(zone, distance, size);
            void Compare(float x, float z)
            {
                var p = ZoneSystem.GetZonePos(zone) + new Vector3(x * size, 5000, z * size);
                Assert(area.Contains(p) == Area(zone, p, distance, size), "Active area mismatch");
                ++checks;
            }
            foreach (float x in new[] { 0, 1f, 1.5f, 1.75f, -1.5f, 1.05f, float.NaN })
            foreach (float z in new[] { 0f, 1f, -1.4f, 1.5f, MathF.BitIncrement(1.5f), MathF.BitDecrement(1.5f) })
                Compare(x, z);
            for (int i = 0; i < 500; i++) Compare(rng.NextSingle() * 4 - 2, rng.NextSingle() * 4 - 2);
        }
        System.Console.WriteLine($"Active areas: {checks} comparisons matched the original IL with injected settings.");
    }

    static void Fields()
    {
        Enable(typeof(ZdoReads));
        Enable(typeof(EquipmentFields));
        ZdoReads.Poll();
        var id = new ZDOID(123, 42);
        var missing = new ZDOID(123, 43);
        int checks = 0;
        void Compare<T>(Dictionary<ZDOID, BinarySearchDictionary<int, T>> table, T value, T fallback)
        {
            var read = Getters[typeof(T)].CreateDelegate<Func<ZDOID, int, T, T>>();
            ZDOHelper.InitAndSet(table, id, 2, value);
            foreach (var zid in new[] { id, missing })
            foreach (int key in new[] { 1, 2, int.MinValue, int.MaxValue })
            {
                T expected = ZDOHelper.GetValueOrDefault(table, zid, key, fallback);
                T actual = read(zid, key, fallback);
                Assert(EqualityComparer<T>.Default.Equals(actual, expected), "ZDO field " + typeof(T));
                ++checks;
            }
            Assert(table.Count == 1 && table[id].Count == 1, "Reads created fields");
            table.Clear();
        }
        Compare(ZDOExtraData.s_ints, 0, -1);
        Compare(ZDOExtraData.s_longs, long.MaxValue, -1L);
        Compare(ZDOExtraData.s_floats, float.NaN, -1f);
        Compare(ZDOExtraData.s_strings, "", "fallback");
        Compare(ZDOExtraData.s_vec3, Vector3.up, Vector3.down);
        Compare(ZDOExtraData.s_quats, Quaternion.identity, new Quaternion(1, 0, 0, 0));
        Compare<byte[]>(ZDOExtraData.s_byteArrays, [1, 2, 3], [1, 2, 3]);

        // The ZDO constructor invokes Unity native quaternion conversion.
        var source = (ZDO)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ZDO));
        var other = (ZDO)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ZDO));
        source.m_uid = id;
        other.m_uid = missing;
        var table = ZDOExtraData.s_ints;
        for (int i = 0; i < 20; ++i) ZDOHelper.InitAndSet(table, id, i, 7 * i);
        EquipmentFields.Cache state = default, nested = default;
        for (int i = -2; i < 22; ++i)
        {
            Assert(EquipmentFields.Read(source, i, -1, ref state) == source.GetInt(i, -1), "Equipment");
            Assert(EquipmentFields.Read(other, i, -1, ref nested) == -1, "Missing equipment");
        }
        Assert(ReferenceEquals(state.Fields, table[id]) && nested.Fields == null, "Equipment cache isolation");
        int original = 0, optimized = 0;
        Checks.Benchmark("500,000 ZDO integer reads (20 fields)", () =>
        {
            original = 0;
            for (int i = 0; i < 500000; ++i) original += ZDOHelper.GetValueOrDefault(table, id, i % 20, -1);
        }, () =>
        {
            optimized = 0;
            for (int i = 0; i < 500000; ++i) optimized += ZdoReads.Read(table, id, i % 20, -1);
        });
        Assert(original == optimized, "Getter sum");
        Checks.Benchmark("25,000 equipment batches of 20 fields", () =>
        {
            original = 0;
            for (int n = 0; n < 25000; ++n)
                for (int i = 0; i < 20; i++) original += source.GetInt(i, -1);
        }, () =>
        {
            optimized = 0;
            for (int n = 0; n < 25000; ++n)
            {
                EquipmentFields.Cache cache = default;
                for (int i = 0; i < 20; i++) optimized += EquipmentFields.Read(source, i, -1, ref cache);
            }
        });
        Assert(original == optimized, "Equipment sum");
        table.Clear();
        ZdoReads.Reset();
        Assert(!ZdoReads.Active && EquipmentFields.Read(source, 7, -1, ref state) == -1, "Session reset");
        Compare(ZDOExtraData.s_ints, 45, 3);
        System.Console.WriteLine($"ZDO reads: {checks} comparisons on seven getter wrappers, nested equipment and reset passed.");
    }

    static void Vegetation()
    {
        Enable(typeof(VegetationSamples));
        var rng = new System.Random(548);
        var items = new List<float>();
        VegetationSamples.Batch batch = default;
        int checks = 0;
        static bool Equal(float a, float b) => BitConverter.SingleToInt32Bits(a) == BitConverter.SingleToInt32Bits(b);
        for (int row = 0; row < 80; row++)
        {
            items.Clear();
            for (int i = 0; i < 150; i++)
            {
                items.Add((row, i) switch
                {
                    (0, _) => -0f,
                    (1, _) => float.NaN,
                    (2, 78) => float.PositiveInfinity,
                    (3, _) => -rng.NextSingle(),
                    (4, 12) => float.NaN,
                    (5, _) => 0,
                    (6, _) => 0.001f,
                    (7, _) => i % 3 == 0 ? 1e8f : i % 3 == 1 ? 1f : -1e8f,
                    _ => rng.NextSingle() * 8 - 1
                });
                if (items.Count < 10) continue;
                float max = VegetationSamples.Maximum(items, ref batch);
                float avg = VegetationSamples.Average(items, ref batch);
                Assert(Equal(items.Max(), max) && Equal(items.Average(), avg), $"Vegetation {row}, {i}");
                checks++;
            }
        }
        Assert(batch.Count == items.Count && !batch.Original, "Missing running statistics");
        var world = (ZoneSystem)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(ZoneSystem));
        var areas = new List<ZoneSystem.ClearArea>();
        areas.Add(new(Vector3.zero, 10));
        Assert(VegetationSamples.Blocked(world, areas, Vector3.zero, ref batch) && batch.Area == null,
            "A patched clear area must bypass the bounds cache without disabling statistics");
        areas.Clear();
        Enable(typeof(VegetationSamples), "fastBounds");
        int bounds = 0;
        for (int step = 0; step < 4; ++step)
        {
            if (step == 1) areas.Add(new(Vector3.zero, 10));
            if (step == 2) areas[0] = new(new Vector3(-10, 100, -10), 10);
            if (step == 3) areas.Add(new(Vector3.zero, 10));
            foreach (float x in new[] { -20f, -10f, -1f, 0f, 10f, MathF.BitDecrement(10f), float.NaN })
            foreach (float z in new[] { -20f, -10f, -5f, 0f, 10f, MathF.BitIncrement(-10f) })
            {
                var p = new Vector3(x, 18f, z);
                Assert(world.InsideClearArea(areas, p) == VegetationSamples.Blocked(world, areas, p, ref batch),
                    "Clear area boundary");
                ++bounds;
            }
        }
        Assert(batch.Area != null, "Unmodified clear areas should still use the bounds cache");
        System.Console.WriteLine($"Vegetation: {checks} bit-identical max/mean pairs, {bounds} clear area checks.");
        var samples = Enumerable.Range(0, 512).Select(_ => rng.NextSingle()).ToArray();
        float Measure(bool fast)
        {
            float result = 0;
            VegetationSamples.Batch state = default;
            for (int row = 0; row < 64; ++row)
            {
                items.Clear();
                foreach (var sample in samples)
                {
                    items.Add(sample);
                    if (items.Count < 10) continue;
                    result += fast ? VegetationSamples.Maximum(items, ref state) + VegetationSamples.Average(items, ref state)
                        : items.Max() + items.Average();
                }
            }
            return result;
        }
        float original = 0, optimized = 0;
        Checks.Benchmark("64 vegetation groups x 512 samples, max and mean",
            () => original = Measure(false), () => optimized = Measure(true));
        Assert(Equal(original, optimized), "Vegetation totals");
        VegetationSamples.Reset();
    }

    sealed record Marker(Vector3 Center, float Radius, float Height);
    static void Mist()
    {
        Enable(typeof(MistQueries));
        var rng = new System.Random(125);
        Vector3 Point() => new(rng.Next(-50, 50), rng.Next(-8, 8), rng.Next(-50, 50));
        var items = Enumerable.Range(0, 64).Select(_ => new Marker(Point(), rng.Next(1, 15), rng.Next(1, 10))).ToList();
        items[0] = new Marker(Vector3.zero, 5f, 3f);
        int original = 0, optimized = 0, checks = 0;
        MistSamples<Marker>.Volume Read(Marker item, Marker exclude)
        {
            if (ReferenceEquals(item, exclude)) return default;
            ++optimized;
            return new(item.Center, item.Radius, item.Center.y + item.Height);
        }
        foreach (bool clearing in new[] { false, true })
        foreach (var ignore in new[] { null, items[0] })
        {
            MistSamples<Marker> batch = default;
            for (int i = 0; i < 256; ++i)
            {
                var p = i switch { 0 => new Vector3(5, 0, 0), 1 => new Vector3(0, 3, 0), _ => Point() };
                float extra = i < 8 ? 0 : rng.Next(0, 5);
                bool match = false;
                foreach (var item in items)
                {
                    if (ReferenceEquals(item, ignore)) continue;
                    ++original;
                    float d = Vector3.Distance(item.Center, p);
                    if (clearing ? d + extra < item.Radius : d < item.Radius + extra && p.y - extra < item.Center.y + item.Height)
                    {
                        match = true;
                        break;
                    }
                }
                Assert(batch.Begin(items, ignore) && batch.Inside(p, extra, clearing, Read) == match, "Mist test");
                ++checks;
            }
        }
        System.Console.WriteLine($"Mist: {checks} results matched, {original} -> {optimized} volume reads.");
        MistSamples<Marker> outer = default, inner = default;
        var one = new List<Marker> { items[0] };
        Assert(outer.Begin(one, null) && outer.Inside(Vector3.zero, 0, false, Read), "Outer mist");
        Assert(inner.Begin(one, one[0]) && !inner.Inside(Vector3.zero, 0, false, Read), "Nested mist");
        Assert(outer.Begin(one, null) && outer.Inside(Vector3.zero, 0, false, Read), "Resume outer mist");
        MistQueries.Reset();
        MistSamples<Marker> next = default;
        Assert(!next.Begin(one, null), "Mist reset");
    }
}
