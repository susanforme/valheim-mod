using System.Runtime.CompilerServices;
using AllInOne.CommunityPatch;
using UnityEngine;

static class SimulationChecks
{
    static void Assert(bool ok, string what)
    {
        if (!ok) throw new Exception(what);
    }

    internal static void Run()
    {
        AiChecks.Run();
        Paths();
        Heights();
        Supports();
    }

    static Pathfinding NewNav()
    {
        var nav = (Pathfinding)RuntimeHelpers.GetUninitializedObject(typeof(Pathfinding));
        nav.m_tileSize = 32;
        nav.m_cachedTileID = new Vector3Int(-10000, -10000, -10000);
        nav.m_tiles = new();
        return nav;
    }

    static void Paths()
    {
        var original = NewNav();
        var optimized = NewNav();
        int tested = 0;
        foreach (bool stale in new[] { false, true })
        for (int agent = 1; agent <= 3; agent++)
        for (int x = -4; x <= 4; x++)
        for (int y = -4; y <= 4; y++)
        {
            var kind = (Pathfinding.AgentType)agent;
            var start = new Vector3(-16, 8, -48);
            var end = start + new Vector3(x * 32, 17, y * 32);
            var first = optimized.GetTile(start, kind);
            var last = optimized.GetTile(end, kind);
            if (stale)
            {
                foreach (var nav in new[] { original, optimized })
                {
                    nav.GetNavTile(first);
                    nav.m_tiles.Remove(first);
                }
            }
            original.PokeArea(start, kind);
            original.PokeArea(end, kind);
            int skipped = PathTiles.Refresh(optimized, first, last, Time.time);
            Assert(skipped == (stale ? 0 : Math.Max(0, 3 - Math.Abs(x)) * Math.Max(0, 3 - Math.Abs(y))), "Tile intersection");
            Assert(original.m_tiles.Keys.SequenceEqual(optimized.m_tiles.Keys) &&
                original.m_cachedTileID == optimized.m_cachedTileID &&
                original.m_cachedTile.m_tile == optimized.m_cachedTile.m_tile, "Tile insertion order or last tile");
            foreach (var (key, value) in original.m_tiles)
            {
                var actual = optimized.m_tiles[key];
                Assert(value.m_center.Equals(actual.m_center) && value.m_pokeTime == actual.m_pokeTime, "Tile timestamp or center");
                actual.m_pokeTime = value.m_pokeTime = -1;
            }
            tested++;
        }
        System.Console.WriteLine($"Navigation: {tested} endpoint and agent cases, including removed tiles. Same-tile touches 18 -> 9.");
        var point = new Vector3(2, 0, 3);
        var agentType = (Pathfinding.AgentType)1;
        foreach (int offset in new[] { 0, 1, 4 })
        {
            var target = new Vector3(5 + offset * 32, 4, 8);
            Checks.Benchmark($"10,000 navigation refreshes (offset {offset})", () =>
            {
                for (int i = 0; i < 10000; i++)
                {
                    original.PokeArea(point, agentType);
                    original.PokeArea(target, agentType);
                }
            }, () =>
            {
                for (int i = 0; i < 10000; i++)
                    PathTiles.Refresh(optimized, optimized.GetTile(point, agentType), optimized.GetTile(target, agentType), Time.time);
            });
        }
    }

    static void Heights()
    {
        var hits = new RaycastHit[200];
        var random = new System.Random(294);
        var sorted = new List<RaycastHit>(200);
        var heights = new List<float>(200);
        var scratch = new List<float>(200);
        void Sort(int count)
        {
            sorted.Clear();
            heights.Clear();
            for (int i = 0; i < count; i++)
                Utils.InsertSortNoAlloc(sorted, hits[i], heights, hits[i].point.y);
        }
        int tested = 0;
        for (int count = 1; count <= hits.Length; count++)
        {
            for (int i = 0; i < count; i++)
            {
                float h = count % 5 == 0 ? i % 2 == 0 ? -0f : 0f :
                    count % 7 == 0 && i % 4 == 0 ? float.NaN : random.Next(-64, 65) * .5f;
                hits[i].point = new Vector3(i, h, 0);
            }
            Sort(count);
            // A rejected collider changes the selected rank but contributes
            // to the ordered list, so compare every possible accepted rank.
            for (int rank = 0; rank < count; rank++)
            {
                scratch.Clear();
                float actual = SolidHeights.Select(hits, count, rank, scratch);
                Assert(BitConverter.SingleToInt32Bits(actual) == BitConverter.SingleToInt32Bits(heights[rank]), "Height rank");
                tested++;
            }
        }
        System.Console.WriteLine($"Solid height: {tested} ranks matched the game's insertion sort, including signed zeros and NaN.");
        for (int i = 0; i < 64; i++) hits[i].point = new Vector3(0, random.Next(-50, 50), 0);
        Checks.Benchmark("10,000 selections, 64 hits, top rank", () =>
        {
            for (int i = 0; i < 10000; i++) Sort(64);
        }, () =>
        {
            for (int i = 0; i < 10000; i++)
            {
                scratch.Clear();
                SolidHeights.Select(hits, 64, 63, scratch);
            }
        });
    }

    internal static Func<List<Vector3>, List<float>, Vector3, float, float> ReferencePairs;

    static void Supports()
    {
        var rng = new System.Random(239);
        var points = new List<Vector3>();
        var values = new List<float>();
        var center = new Vector3(3, 6, -7);
        float Reference(float best) => ReferencePairs(points, values, center, best);
        int tested = 0;
        void Compare(float current)
        {
            float result = SupportPairs.Best(points, values, center, current, out _);
            Assert(BitConverter.SingleToInt32Bits(result) == BitConverter.SingleToInt32Bits(Reference(current)), "Support value");
            tested++;
        }
        for (int i = -50; i <= 50; i++)
        {
            double angle = (100 + i * 1e-5) * Math.PI / 180;
            points.Clear();
            points.Add(center + Vector3.right);
            points.Add(center + new Vector3((float)Math.Cos(angle), 200, (float)Math.Sin(angle)));
            values.Clear();
            values.AddRange([3, 9]);
            Compare(0);
        }
        for (int n = 0; n < 2000; n++)
        {
            points.Clear();
            values.Clear();
            int size = n % 130;
            for (int i = 0; i < size; i++)
            {
                points.Add(center + new Vector3(rng.Next(-8, 9), rng.Next(-8, 9), rng.Next(-8, 9)));
                values.Add(n % 100 == 0 && i == 3 ? float.NaN : rng.Next(-5, 180));
            }
            Compare(n % 200);
        }
        System.Console.WriteLine($"Support: {tested} layouts and angle boundaries matched the original pair loop.");
        float total = 0;
        Checks.Benchmark("10,000 support passes, 49 contacts", () =>
        {
            for (int i = 0; i < 10000; ++i) total += Reference(i % 200);
        }, () =>
        {
            for (int i = 0; i < 10000; ++i) total += SupportPairs.Best(points, values, center, i % 200, out _);
        });
        points.RemoveRange(2, points.Count - 2);
        values.RemoveRange(2, values.Count - 2);
        Checks.Benchmark("100,000 support passes, 2 contacts", () =>
        {
            for (int i = 0; i < 100000; ++i) total += Reference(i % 200);
        }, () =>
        {
            for (int i = 0; i < 100000; ++i) total += SupportPairs.Best(points, values, center, i % 200, out _);
        });
        GC.KeepAlive(total);
    }
}
