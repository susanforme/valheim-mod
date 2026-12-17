using UnityEngine;

namespace AllInOne.Terrain.Caves.Util { static class Layers { internal const int Terrain = 1; } }

namespace AllInOne.Terrain.Caves.Voxels
{
    static class GroundChecks
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new Exception(message);
        }

        internal static void Run()
        {
            var point = new Vector3(32, 2, -32);
            VoxelWorld.DirectHeight = true;
            VoxelWorld.Saved = true;
            Check(VoxelWorld.IsGroundPendingAt(point), "unloaded map with saved dig");
            var map = Heightmap.Current = new Heightmap();
            Check(!VoxelWorld.IsUndergroundAt(point) && Heightmap.Scans == 1, "empty world still scans maps");
            Check(VoxelWorld.IsGroundPendingAt(point), "saved operations awaiting replay");
            VoxelWorld.Saved = false;
            Check(!VoxelWorld.IsGroundPendingAt(point), "unmodified ground");
            var zone = VoxelWorld.Zones[map] = new VoxelZone();
            var probe = new VoxelWorld.GroundProbe(point);
            Check(probe.Carved && probe.Surface(out float h) && h == 4 && !probe.Pending, "carved seam");
            Check(probe.Solid(1, out bool solid) && solid && zone.LastY == 3, "vertical sample changed");
            Check(!probe.Lift(1, 1.5f, out _) && probe.Lift(1, 1.5f, out _, true) && Heightmap.Scans == 4,
                "one lookup including fallback lift");
            zone.Missing = true;
            Check(VoxelWorld.IsGroundPendingAt(point), "pending collision");
            zone.Missing = false;
            zone.Operations.Clear();
            VoxelWorld.Saved = true;
            Check(probe.Pending && !probe.Lift(1, 1.5f, out _, true), "lift during replay");
            Heightmap.Current = new Heightmap();
            VoxelWorld.Saved = false;
            probe = new VoxelWorld.GroundProbe(point);
            Check(!probe.Carved && probe.Surface(out var after) && after == 5, "map replacement");
            VoxelWorld.DirectHeight = false;
            Check(probe.Surface(out var external) && external == 7, "foreign height patch bypassed");
            VoxelWorld.DirectHeight = true;
            VoxelWorld.Zones.Clear();
            Heightmap.Scans = 0;
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10000; ++i)
            {
                var ground = new VoxelWorld.GroundProbe(point);
                Check(!ground.Pending && !ground.Solid(1f, out _), "ordinary character");
            }
            long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
            Check(Heightmap.Scans == 10000 && bytes == 0, "ground scan count or allocation regression");
            Console.WriteLine($"Ground checks: 10000 character probes, {Heightmap.Scans} lookups, {bytes} bytes allocated.");
        }
    }

    sealed class Heightmap
    {
        internal static Heightmap Current;
        internal static int Scans;
        internal static Heightmap FindHeightmap(Vector3 p) { ++Scans; return Current; }
        internal bool GetWorldHeight(Vector3 p, out float h) { h = 5; return true; }
        internal static bool GetHeight(Vector3 p, out float h) { h = 7; return true; }
    }

    sealed class VoxelZone
    {
        internal Vector3 Origin => default;
        internal bool IsActive => true;
        internal bool HasCarvedGeometry => true;
        internal bool IsSwapPending => false;
        internal int DirtyChunkCount => 0;
        internal int NX => 1;
        internal int NY => 1;
        internal int NZ => 1;
        internal readonly List<int> Operations = [1];
        internal bool Missing;
        internal float LastY;
        internal bool IsGroundMissingAt(Vector3 p) => Missing;
        internal bool TryVanillaSurfaceHeight(float x, float z, out float h) { h = 4; return true; }
        internal bool TryGetSolid(Vector3 p, out bool solid) { LastY = p.y; solid = true; return true; }
        internal bool TryLiftOutOfSolid(Vector3 p, float up, float room, out Vector3 target, bool any)
        { target = p; return any; }
    }

    static partial class VoxelWorld
    {
        internal static readonly Dictionary<Heightmap, VoxelZone> Zones = new();
        internal static bool Saved;
        private static VoxelZone GetZone(Heightmap map) => map == null ? null : Zones.GetValueOrDefault(map);
        private static bool HasVoxelDataInSector(Vector3 p) => Saved;
        private record ZoneOps(bool Unreadable, byte[] Payload);
        private static readonly Dictionary<long, ZoneOps> OpCache = new();
        private static long ZoneKey(Vector3 p) => 0;
    }

    static class Loc { internal static string T(string key, params object[] args) => key; }
    static class Physics { internal static bool Raycast(Vector3 origin, Vector3 dir, float reach, int mask) => true; }
}
