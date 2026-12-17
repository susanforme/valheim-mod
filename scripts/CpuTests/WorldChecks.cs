using System.Reflection;
using System.Reflection.Emit;
using AllInOne.CommunityPatch;
using UnityEngine;

static class WorldChecks
{
    internal static readonly Dictionary<Type, DynamicMethod> Setters = new();

    static void Assert(bool ok, string what)
    {
        if (!ok) throw new Exception(what);
    }

    internal static void Run()
    {
        PerformanceMetrics.Session = 0;
        var marker = new Marker(new Vector3(0, 0, 0), true);
        var occupied = new OccupiedZones<int, Marker>(m => ZoneSystem.GetZone(m.Point));
        var locations = new LocationIndex<Marker, Marker>(m => m, m => ZoneSystem.GetZone(m.Point), m => m.Fixed);
        var zone = ZoneSystem.GetZone(marker.Point);
        Assert(occupied.Contains(new() { [1] = marker }, zone) && occupied.Inspected == 0, "disabled occupancy counter");
        Assert(locations.Find(new() { marker }, zone, 1, out int reads) == marker && reads == 0, "disabled location counter");
        Assert(SupportPairs.Best(new() { new(-1, 0, 0), new(1, 0, 0) }, new() { 2, 2 }, new(), 0, out int angles) == 2 &&
            angles == 0, "disabled support counter");
        PerformanceMetrics.Session = 1;
        Expiry();
        Locations();
        Writes();
        DungeonChecks.Run();
    }

    sealed class Marker(Vector3 position, bool fixedPoint)
    {
        internal Vector3 Point = position;
        internal readonly bool Fixed = fixedPoint;
        internal bool Distant;
    }

    static void Expiry()
    {
        static Vector2s? Zone(Marker view) =>
            view == null || view.Distant ? null : ZoneSystem.GetZone(view.Point);
        var index = new OccupiedZones<int, Marker>(Zone);
        var items = new Dictionary<int, Marker>();
        for (int i = 0; i < 20000; i++)
            items.Add(i, new Marker(new Vector3((i / 1000 - 10) * 64, i, -64), false));
        items.Add(20000, null);
        items.Add(20001, new Marker(new Vector3(0, 0, 64), false) { Distant = true });
        var requests = Enumerable.Range(0, 16).Select(i => new Vector2s(9 - i, -1))
            .Append(new Vector2s(0, 1)).ToArray();
        int reads = 0;
        bool Linear(Vector2s key)
        {
            foreach (var kv in items)
            {
                reads++;
                if (Zone(kv.Value) == key) return true;
            }
            return false;
        }
        Assert(Linear(requests[0]), "First query must find a resident");
        int firstReads = reads;
        for (int i = 1; i < requests.Length; i++)
            Assert(Linear(requests[i]) == index.Contains(items, requests[i]), "Occupancy, including last empty zone");
        Assert(index.Inspected == items.Count, "Revisited scene object");
        System.Console.WriteLine($"Zone expiry: {requests.Length} candidates, {reads} -> {firstReads + index.Inspected} scene entries.");
        Checks.Benchmark("17 expiry checks, 20,002 scene entries", () =>
        {
            foreach (var key in requests) Linear(key);
        }, () =>
        {
            index.Clear();
            Linear(requests[0]);
            for (int i = 1; i < requests.Length; i++) index.Contains(items, requests[i]);
        });
        items[20001].Distant = false;
        items[20001].Point = new Vector3(-32.01f, 0, 32);
        index.Clear();
        Assert(index.Contains(items, ZoneSystem.GetZone(items[20001].Point)), "Vanilla negative boundary rounding");
        items[20001].Point = new Vector3(-33, 0, 32);
        index.Clear();
        Assert(index.Contains(items, new Vector2s(-1, 1)), "Moved instance");
        items.Remove(20001);
        Assert(!index.Contains(items, new Vector2s(-1, 1)), "Removed instance");
        Assert(!index.Contains(new(), new Vector2s(0, -1)), "Old world leaked");
        index.Clear();
    }

    static void Locations()
    {
        var index = new LocationIndex<Marker, Marker>(m => m, m => ZoneSystem.GetZone(m.Point), m => m.Fixed);
        var markers = new List<Marker>();
        for (int i = 0; i < 128; i++)
            markers.Add(new Marker(new Vector3((i % 100 - 48) * 64, i, 32), i % 16 != 0));
        int reads = 0, cached = 0;
        Marker Linear(Vector2s zone)
        {
            foreach (var marker in markers)
            {
                ++reads;
                if (ZoneSystem.GetZone(marker.Point) == zone) return marker;
            }
            return null;
        }
        void Compare(Vector2s zone, int frame)
        {
            Assert(Linear(zone) == index.Find(markers, zone, frame, out int n), "Location order " + zone);
            cached += n;
        }
        Linear(new(-48, 1));
        cached = reads;
        for (int i = 1; i < 256; i++) Compare(new Vector2s(i % 128 - 48, 1), 1);
        System.Console.WriteLine($"Locations: 128 markers, 256 requests, {reads} -> {cached} position reads.");
        int frame = 2;
        Checks.Benchmark("128 locations, 256 requests", () =>
        {
            for (int i = 0; i < 256; i++) Linear(new Vector2s(i % 128 - 48, 1));
        }, () =>
        {
            frame++;
            Linear(new(-48, 1));
            for (int i = 1; i < 256; i++) index.Find(markers, new Vector2s(i % 128 - 48, 1), frame, out _);
        });
        Compare(new(-47, 1), frame);
        markers[0].Point = markers[1].Point;
        Compare(new(-47, 1), frame);
        markers[0].Point = new Vector3(-32, 5000, -32);
        Compare(new(0, 0), frame);
        markers[1].Point = new Vector3(32, 0, 32);
        Compare(new(-47, 1), frame);
        Compare(new(1, 1), frame + 1);
        markers.RemoveAt(1);
        Compare(new(-47, 1), frame + 1);
        markers.Reverse();
        index.Clear();
        Compare(new(-47, 1), frame + 1);
        Assert(index.Find(new(), new(-47, 1), frame + 1, out _) == null, "Location from previous session");
        markers.Clear();
        for (int i = 0; i < 128; i++) markers.Add(new Marker(new Vector3(i * 64, 0, 0), false));
        int mobileFrame = ++frame;
        Assert(!index.PreferLinear(markers, mobileFrame), "Old frame used for mobile detection");
        Compare(new(99, 0), mobileFrame);
        Assert(index.PreferLinear(markers, mobileFrame), "Mobile scan should fall back");
        Assert(!index.PreferLinear(markers, mobileFrame + 1), "Mobile decision crossed a frame");
        Checks.Benchmark("128 mobile markers, 10000 queries", () =>
        {
            for (int i = 0; i < 10000; i++) Linear(new Vector2s(99, 0));
        }, () =>
        {
            frame++;
            for (int i = 0; i < 10000; i++)
            {
                if (index.PreferLinear(markers, frame)) Linear(new Vector2s(99, 0));
                else index.Find(markers, new Vector2s(99, 0), frame, out _);
            }
        });
    }

    static bool PrepareWrites()
    {
        var prepare = typeof(ZdoWrites).GetMethod("Prepare", BindingFlags.Static | BindingFlags.NonPublic);
        Assert(prepare.IsDefined(typeof(HarmonyLib.HarmonyPrepare)), "Setter guard must run before patching");
        return (bool)prepare.Invoke(null, null);
    }

    public static void ChangedSetter(bool supported)
    {
        Assert(PrepareWrites() == supported, "Unexpected compatibility verdict");
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var resolve = typeof(ZdoWrites).GetMethod("Resolve", flags);
        var report = typeof(ZdoWrites).GetMethod("Report", flags);
        object[] args = [typeof(int), null, null];
        var method = resolve.Invoke(null, args);
        for (int i = 0; i < 2; i++) report.Invoke(null, [method, args[1], args[2]]);
        var message = AllInOnePlugin.Log.Messages.Single();
        Assert(message.StartsWith(supported ? "Matched the game" : "Unrecognized ZDO setter") &&
            message.Contains("InitAndSet") && message.Contains("ChangedSetter") && message.Contains("Boolean"),
            "Runtime method diagnostic missing or repeated");
        ZDOID.Reset();
        var id = new ZDOID(123, 42);
        if (supported)
        {
            // Execute the rewritten wrapper, including an existing field and a no-op update.
            var setter = typeof(ZDOExtraData).GetMethod("Set", [typeof(ZDOID), typeof(int), typeof(long)]);
            var dyn = new DynamicMethod("changed", typeof(bool), [typeof(ZDOID), typeof(int), typeof(long)], typeof(WorldChecks), true);
            var il = dyn.GetILGenerator();
            var input = new List<HarmonyLib.CodeInstruction>
            {
                new(OpCodes.Ldsfld, typeof(ZDOExtraData).GetField("s_longs")), new(OpCodes.Ldarg_0),
                new(OpCodes.Ldarg_1), new(OpCodes.Ldarg_2),
                new(OpCodes.Call, typeof(ZDOHelper).GetMethod("InitAndSet").MakeGenericMethod(typeof(long))), new(OpCodes.Ret)
            };
            var output = (IEnumerable<HarmonyLib.CodeInstruction>)typeof(ZdoWrites)
                .GetMethod("Transpiler", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, [input, setter, il]);
            Assert(output.Any(op => op.operand is MethodInfo { Name: "ChangedSetter" }), "New setter was not matched");
            Bindings.Emit(il, output.ToList());
            typeof(ZdoWrites).GetField("compatible", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
            ZdoWrites.Poll();
            var run = dyn.CreateDelegate<Func<ZDOID, int, long, bool>>();
            Assert(run(id, 10, 41) && run(id, 10, 42) && !run(id, 10, 42), "Adapted setter change flags");
        }
        else
        {
            Assert(ZDOExtraData.Set(id, 10, 42L) && !ZDOExtraData.Set(id, 10, 42L), "Original setter after update");
        }
        Assert(ZDOExtraData.GetLong(id, 10, -1) == 42L, "Changed setter readback");
        System.Console.WriteLine($"ZDO: changed API, matched={supported}, original dirty flags and readback passed.");
    }

    static void Writes()
    {
        Assert(PrepareWrites(), "Compatible game lost ZDO write optimization");
        ZDOID.Reset();
        typeof(ZdoWrites).GetField("compatible", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, true);
        ZdoWrites.Poll();
        var id = new ZDOID(123, 42);
        int checkedWrites = 0;
        void Compare<T>(Dictionary<ZDOID, BinarySearchDictionary<int, T>> actual, T[] values)
        {
            var run = Setters[typeof(T)].CreateDelegate<Func<ZDOID, int, T, bool>>();
            var expected = new Dictionary<ZDOID, BinarySearchDictionary<int, T>>();
            foreach (var key in new[] { 10, -20, int.MaxValue, 0, int.MinValue, 10 })
            foreach (var value in values)
            {
                bool changed = ZDOHelper.InitAndSet(expected, id, key, value);
                Assert(run(id, key, value) == changed, "Dirty flag " + typeof(T));
                var a = actual[id];
                var b = expected[id];
                Assert(a.Count == b.Count && a.Capacity == b.Capacity &&
                    a.m_keys.SequenceEqual(b.m_keys) && a.m_values.SequenceEqual(b.m_values), "Field order " + typeof(T));
                checkedWrites++;
            }
            actual.Clear();
        }
        Compare(ZDOExtraData.s_ints, [1, 1, 0, int.MaxValue]);
        Compare(ZDOExtraData.s_longs, [1L, 1L, long.MinValue, 0L]);
        Compare(ZDOExtraData.s_floats, [float.NaN, float.NaN, -0f, 0f, 0.1f]);
        Compare(ZDOExtraData.s_vec3, [Vector3.zero, Vector3.zero, Vector3.up]);
        Compare(ZDOExtraData.s_quats, [Quaternion.identity, Quaternion.identity, new Quaternion(0, 1, 0, 0)]);
        Compare(ZDOExtraData.s_strings, ["wood", "wood", "", "stone"]);
        byte[] bytes = [4, 5];
        Compare(ZDOExtraData.s_byteArrays, [bytes, bytes, new byte[] { 4, 5 }, Array.Empty<byte>()]);
        var old = new Dictionary<ZDOID, BinarySearchDictionary<int, int>>();
        var runSet = Setters[typeof(int)].CreateDelegate<Func<ZDOID, int, int, bool>>();
        ZDOHelper.InitAndSet(old, id, 17, 0);
        runSet(id, 17, 0);
        Checks.Benchmark("500,000 updates to an existing field", () =>
        {
            for (int i = 0; i < 500000; i++) ZDOHelper.InitAndSet(old, id, 17, i);
        }, () =>
        {
            for (int i = 0; i < 500000; i++) runSet(id, 17, i);
        });
        ZDOExtraData.s_ints.Clear();        ZdoWrites.Reset();
        Compare(ZDOExtraData.s_ints, [1, 1, 3]);
        System.Console.WriteLine($"ZDO: {checkedWrites} writes to seven reference wrappers including reset. Field order, capacity and change flags matched.");
    }
}
