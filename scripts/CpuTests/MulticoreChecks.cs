using System.Runtime.InteropServices;
using AllInOne.CommunityPatch;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

static class MulticoreChecks
{
    internal static Func<int, int[]> OriginalIndices;

    sealed class FaultOnce : IEqualityComparer<Vector2Int>
    {
        internal int Armed;
        public bool Equals(Vector2Int a, Vector2Int b) => a.Equals(b);
        public int GetHashCode(Vector2Int key)
        {
            if (Interlocked.Exchange(ref Armed, 0) == 1) throw new InvalidOperationException();
            return key.GetHashCode();
        }
    }

    internal static void Run()
    {
        static void Require(bool value, string path)
        {
            if (!value) throw new Exception(path);
        }

        foreach (int width in new[] { 32, 47, 64, 128, 256, 64 })
        {
            var expected = OriginalIndices(width);
            var near = TerrainMeshJobs.Indices(width, false);
            var far = TerrainMeshJobs.Indices(width, true);
            Require(near.SequenceEqual(expected) && far.SequenceEqual(expected) &&
                near == TerrainMeshJobs.Indices(width, false), "Collision winding or cache mismatch");
        }
        var cached = TerrainMeshJobs.Indices(64, false);
        TerrainMeshJobs.Reset();
        Require(cached != TerrainMeshJobs.Indices(64, false), "Stale session grid");
        Checks.Benchmark("100 collision grids (64), original IL vs warm cache incl. scratch copy", () =>
        {
            for (int i = 0; i < 100; i++) OriginalIndices(64);
        }, () =>
        {
            for (int i = 0; i < 100; i++)
            {
                Heightmap.s_tempIndices.Clear();
                Heightmap.s_tempIndices.AddRange(TerrainMeshJobs.Indices(64, false));
            }
        });

        var heights = Enumerable.Range(0, 67 * 67).Select(i => (i % 123) * .625f - 35f).ToArray();
        const float bottom = -39.125f;
        void Density(int layers, bool parallel, bool bench = false)
        {
            var actual = new float[heights.Length * layers];
            var expected = new float[actual.Length];
            void Original()
            {
                for (int y = 0; y < layers; ++y)
                for (int z = 0; z < 67; ++z)
                for (int x = 0; x < 67; ++x)
                    expected[(y * 67 + z) * 67 + x] = Mathf.Clamp(heights[z * 67 + x] - (bottom + y), -8f, 8f);
            }
            Original();
            Require(CaveWork.Fill(heights, actual, bottom, layers) == parallel, "Density scheduling");
            Require(MemoryMarshal.AsBytes(actual.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())),
                "Density mismatch");
            if (!bench) return;
            void RunBatch()
            {
                for (int i = 0; i < 20; i++) CaveWork.Fill(heights, actual, bottom, layers);
            }
            Checks.Benchmark($"20 density grids (67 x 67 x {layers}), original", () =>
            {
                for (int i = 0; i < 20; i++) Original();
            }, RunBatch);
            Checks.Benchmark($"20 density grids (67 x 67 x {layers}), flat serial", () =>
            {
                Rules.TerrainJobs.Enabled = false;
                try { RunBatch(); }
                finally { Rules.TerrainJobs.Enabled = true; }
            }, RunBatch);
        }

        var zones = new HashSet<Vector2Int> { new(-1, 0), new(0, 1), new(0, 0) };
        var eye = new Vector3(-33f, 0f, 5f);
        var transform = Matrix4x4.identity;
        transform.m03 = -96f;
        transform.m23 = -64f;
        var actual = new List<int>();
        void Clip(int width, bool parallel, bool bench = false, FaultOnce fault = null)
        {
            var positions = Enumerable.Range(0, (width + 1) * (width + 1))
                .Select(i => new Vector3(i % (width + 1) * 2, i % 7, i / (width + 1) * 2)).ToList();
            var source = OriginalIndices(width).ToList();
            if (!bench) source.AddRange([0, 0, 0, 1]);
            var clip = new CaveWork.Clip(source, positions, zones, transform, eye, 10000f, 64f);
            var expected = new List<int>();
            void Original()
            {
                expected.Clear();
                for (int i = 0; i + 2 < source.Count; i += 3)
                {
                    var p = transform.MultiplyPoint3x4((positions[source[i]] + positions[source[i + 1]] +
                        positions[source[i + 2]]) / 3f);
                    float dx = p.x - eye.x, dz = p.z - eye.z;
                    if (dx * dx + dz * dz < 10000f && zones.Contains(new(
                        Mathf.FloorToInt(p.x / 64f + .5f), Mathf.FloorToInt(p.z / 64f + .5f)))) continue;
                    expected.Add(source[i]);
                    expected.Add(source[i + 1]);
                    expected.Add(source[i + 2]);
                }
            }
            Original();
            if (fault != null) fault.Armed = 1;
            Require(clip.Filter(actual) == parallel && actual.SequenceEqual(expected), "LOD order or scheduling");
            if (!bench) return;
            void RunBatch()
            {
                for (int i = 0; i < 20; ++i) clip.Filter(actual);
            }
            Checks.Benchmark($"20 LOD filters ({width * width * 2} triangles), original", () =>
            {
                for (int i = 0; i < 20; ++i) Original();
            }, RunBatch);
            Checks.Benchmark($"20 LOD filters ({width * width * 2} triangles), serial", () =>
            {
                Rules.VertexColors.Enabled = false;
                try { RunBatch(); }
                finally { Rules.VertexColors.Enabled = true; }
            }, RunBatch);
        }

        VoxelZone.CompareReplay();
        bool enabled = CpuWork.Limit > 1;
        Density(7, false);
        Density(31, enabled, true);
        Density(127, enabled, true);
        Clip(32, false);
        Clip(64, enabled, true);
        Clip(128, enabled, true);
        Clip(64, enabled);
        if (enabled)
        {
            var fault = new FaultOnce();
            zones = new HashSet<Vector2Int>(zones, fault);
            var log = AllInOnePlugin.Log.Messages;
            int previous = log.Count;
            Clip(64, false, fault: fault);
            Clip(64, false);
            Require(log.Count == previous + 1 && log[^1].Contains("DistantLod.Refresh"), "Failure latch");
            log.RemoveAt(previous);
            CaveWork.Reset();
            Clip(64, true);
        }
        zones.Clear();
        Clip(64, enabled);
        CaveWork.Reset();
        if (CpuWork.TryEnter())
        {
            try { Density(77, false); Clip(64, false); Require(!CpuWork.TryEnter(), "Busy slot lost"); }
            finally { CpuWork.Leave(); }
        }
        Rules.TerrainJobs.Enabled = Rules.VertexColors.Enabled = false;
        try { Density(77, false); Clip(64, false); }
        finally { Rules.TerrainJobs.Enabled = Rules.VertexColors.Enabled = true; }
        Clip(64, enabled);
        System.Console.WriteLine("Collision indices, voxel density, LOD order and serial fallbacks match.");
    }
}
