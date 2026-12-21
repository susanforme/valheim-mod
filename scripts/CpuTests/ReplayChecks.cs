using AllInOne.CommunityPatch;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

// Exercise the production edit loops with a managed grid, without a Unity scene.
internal partial class VoxelZone
{
    private readonly int NX = 67, NZ = 67, NY = 51, _ownedMaximumX = 64, _ownedMaximumZ = 64;
    private readonly Vector3 Origin = new(-33f, -30f, -33f);
    private readonly float HorizontalSpacing = 1, _zoneMinimumX = -32, _zoneMinimumZ = -32;
    private readonly List<CarveOp> Operations = new();
    private readonly HashSet<CarveOp.Key> AppliedKeys = new();
    private readonly HashSet<Vector3Int> _dirty = new(), _carvedChunks = new();
    private readonly List<int> _surfaceColumns = new();
    private readonly bool[] _changes = new bool[67 * 67];
    [ThreadStatic] private static float[] _smoothTargets, _smoothFloors;
    private float[] Density;
    private bool WritesLowX, WritesLowZ;
    private static object SourceHeightmap => null;
    private static class TerrainDomain { public static void SurfaceChanged(object map) => throw new Exception(); }
    private static void ForceRebuild() => throw new Exception();
    private static void MarkSampleRange(HashSet<Vector3Int> set, int x, int y, int z, int X, int Y, int Z)
    {
        set.Add(new Vector3Int(x,y,z));
        set.Add(new Vector3Int(X,Y,Z));
    }

    private float Owned(int x, int y, int z) => Density == null ? Mathf.Clamp(2 - Origin.y - y, -8, 8) : Density[(y * NZ + z) * NX + x];
    private bool failFloor;
    private float D(int x, int y, int z) => failFloor ? throw new InvalidOperationException("floor lookup") : Owned(x, y, z);
    private void EnsureDensity()
    {
        if (Density != null) return;
        var data = new float[NX * NZ * NY];
        for (int i = 0; i < data.Length; i++) data[i] = Owned(0, i / (NX * NZ), 0);
        Density = data;
    }

    internal static void CompareReplay()
    {
        CheckCaveRaise();
        var random = new System.Random(586);
        var log = new List<CarveOp>();
        for (int i = 0; i < 1200; i++)
            log.Add(new CarveOp
            {
                Id = i, Type = (byte)(i % 6), Shape = (byte)(i % 6 == 0 && i % 5 == 0 ? 2 : random.Next(2)),
                Point = new Vector3(random.Next(-35, 36), random.Next(-5, 6) + .125f, random.Next(-35, 36)),
                Direction = new Vector3(1.25f, 2f, 3f), Radius = random.Next(1, 6) + .2f,
                Depth = i % 12 == 5 ? -2f : 3f, FloorHeight = i % 7 == 0 ? 0 : float.NegativeInfinity,
                Power = 3
            });

        VoxelZone Replay(bool parallel)
        {
            var zone = new VoxelZone();
            zone.Operations.AddRange(log);
            if (parallel)
            {
                if (!zone.ReplayStripes()) throw new Exception("Parallel replay not scheduled");
            }
            else foreach (var op in log) zone.CarveDensity(op, false);
            return zone;
        }
        if (CpuWork.Limit == 1) return;
        var serial = Replay(false);
        void Compare(VoxelZone parallel)
        {
            if (!System.Runtime.InteropServices.MemoryMarshal.AsBytes(serial.Density.AsSpan()).SequenceEqual(
                 System.Runtime.InteropServices.MemoryMarshal.AsBytes(parallel.Density.AsSpan())) ||
                !serial._changes.SequenceEqual(parallel._changes) ||
                !serial._surfaceColumns.Order().SequenceEqual(parallel._surfaceColumns.Order()) ||
                serial.WritesLowX != parallel.WritesLowX || serial.WritesLowZ != parallel.WritesLowZ ||
                !serial._carvedChunks.SetEquals(parallel._carvedChunks)) throw new Exception("Replay altered the terrain");
        }
        for (int i = 0; i < 3; ++i) Compare(Replay(true));
        var retry = new VoxelZone();
        retry.Operations.AddRange(log.Take(127));
        if (retry.ReplayStripes()) throw new Exception("Scheduled a small log");
        retry.Operations.AddRange(log.Skip(127));
        Rules.TerrainJobs.Enabled = false;
        try { if (retry.ReplayStripes()) throw new Exception("Ignored disabled terrain jobs"); }
        finally { Rules.TerrainJobs.Enabled = true; }
        if (!CpuWork.TryEnter()) throw new Exception("Worker slot leaked");
        try { if (retry.ReplayStripes()) throw new Exception("Nested parallel job"); }
        finally { CpuWork.Leave(); }
        retry.failFloor = true;
        if (retry.ReplayStripes() || !CaveWork.ReplayFailed || retry.Density != null ||
            retry._changes.Any(changed => changed) || retry._surfaceColumns.Count != 0)
            throw new Exception("Partial worker results survived a failure");
        retry.failFloor = false;
        if (retry.ReplayStripes()) throw new Exception("Failure latch cleared too soon");
        foreach (var op in retry.Operations) retry.CarveDensity(op, false);
        Compare(retry);
        CaveWork.Reset();
        Compare(Replay(true));
        Checks.Benchmark("1200 mixed cave edits", () => Replay(false), () => Replay(true));
        System.Console.WriteLine("Mixed cave replay: density bytes, changed columns and rim marks match.");
    }

    private static void CheckCaveRaise()
    {
        foreach (byte shape in new byte[] { 0, 1 })
        {
            var zone = new VoxelZone();
            zone.EnsureDensity();
            int Center(int height) => ((height + 30) * zone.NZ + 33) * zone.NX + 33;
            // Two stacked tunnels below an intact surface at y=2. Click the upper floor at y=-3.5.
            foreach (int y in new[] { -8, -7, -6, -3, -2, -1 }) zone.Density[Center(y)] = -1;
            zone.Density[Center(-4)] = 1;
            var raise = new CarveOp
            {
                Type = (byte)VoxelOpType.Raise, Shape = shape, Radius = 3, Depth = 1, Power = .1f,
                Point = new Vector3(0, -3.5f, 0), FloorHeight = float.NegativeInfinity
            };
            raise.FloorHeight = raise.GradeFloor(1f);
            if (raise.FloorHeight != -4.5f) throw new Exception("Raise did not bind the clicked floor");
            if (!zone.WouldChange(raise)) throw new Exception("Underground raise skipped");
            zone.CarveDensity(raise, false);
            if (zone.Density[Center(-3)] <= 0 || zone.Density[Center(-2)] >= 0 ||
                zone.Density[Center(-6)] != -1 || zone.Density[Center(2)] != 0)
                throw new Exception("Raise missed the floor or filled another storey");
        }
    }
}
