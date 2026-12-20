using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AllInOne;

static void Assert(bool condition, string what)
{
    if (!condition) throw new InvalidOperationException(what);
}

LockTests.Run();
AllInOne.MultiUser.ChestAuthority.VerifyCleanup(Assert);
var chestRecord = new ZDO { Creator = 42 };
var prefab = new Container { m_privacy = Container.PrivacySetting.Private };
Assert(ContainerAccess.Allows(prefab, chestRecord, 42), "private creator");
Assert(!ContainerAccess.Allows(prefab, chestRecord, 99), "foreign private chest");
chestRecord.Creator = 0;
Assert(!ContainerAccess.Allows(prefab, chestRecord, 0, serverAI: true), "zero creator is not the AI actor");
prefab.m_privacy = Container.PrivacySetting.Public;
Assert(ContainerAccess.Allows(prefab, chestRecord, 0, serverAI: true), "dedicated AI public chest");
Assert(!ContainerAccess.Allows(prefab, chestRecord, 0), "missing player ID must not imply AI");
Assert(ContainerAccess.Allows(prefab, chestRecord, 99), "public chest");
prefab.m_privacy = Container.PrivacySetting.Unknown;
Assert(!ContainerAccess.Allows(prefab, chestRecord, 42), "unknown privacy must fail closed");
var permit = new ContainerPermit(5, 3, 7, 10f);
Assert(!permit.Valid(3, 7, 2f), "Cannot commit before server reply");
Assert(!permit.Approve(1) && !permit.Approve(0), "Ignore stale or empty token");
Assert(permit.Approve(5) && permit.Valid(3, 7, 2f), "Accept valid reply");
Assert(!permit.Approve(5), "No duplicate approval");
Assert(!permit.Valid(3, 7, 10f), "Late permit");
Assert(!permit.Valid(4, 7, 2f) && !permit.Valid(3, 8, 2f), "Ownership changed in flight");
int reads = 0;
(float, float) Read(Box b)
{
    ++reads;
    return (b.X, b.Z);
}

var index = new ContainerIndex<Box>(Read);
var left = new Box(-8, 0);
var right = new Box(8, 0);
var mobile = new Box(500, 0);
index.Add(left);
index.Add(right);
index.Add(mobile);
index.Add(left);
Assert(index.All.Count == 3, "Duplicate Awake");
var first = index.Candidates(0, 0, 8, 1);
Assert(first.SequenceEqual(new[] { left, right }), "Both boundary objects included in registration order");
Assert(index.Candidates(0, 0, 0, 1).Count == 3, "Unbounded query");
Assert(index.Candidates(500, 0, 1, 1).Contains(mobile), "Disjoint query in same frame");
Assert(reads == 3, "Only one position read per object per active frame");
Assert(first.SequenceEqual(new[] { left, right }), "Nested queries cannot overwrite previous results");

mobile.X = 0;
Assert(index.Candidates(0, 0, 8, 2).Contains(mobile), "Moving container on frame change");
right.X = 100;
index.Invalidate();
Assert(!index.Candidates(0, 0, 8, 2).Contains(right), "Explicit movement invalidation");
index.Remove(left);
Assert(!index.Candidates(0, 0, 8, 2).Contains(left), "Destroyed container");
index.Add(left);
Assert(index.Candidates(0, 0, 8, 2).Last() == left, "Reintroduced container has a new registration order");
mobile.Unloaded = true;
index.Prune(b => b.Unloaded);
Assert(!index.Candidates(0, 0, 8, 2).Contains(mobile), "Zone unloaded without OnDestroyed");
index.Reset();
Assert(index.Candidates(0, 0, 8, 2).Count == 0 && index.All.Count == 0, "Session reset");

index.Add(left);
index.Add(right);
right.X = 8;
var visits = new List<Box>();
foreach (var box in index.Candidates(0, 0, 8, 10))
{
    visits.Add(box);
    if (box != left) continue;
    index.Invalidate();
    index.Remove(right);
    Assert(index.Candidates(0, 0, 8, 10).SequenceEqual(new[] { left }), "Nested query after invalidation");
}
Assert(visits.SequenceEqual(new[] { left, right }), "Outstanding traversal invalidated");
foreach (var box in index.Candidates(0, 0, 0, 10))
{
    index.Remove(box);
    Assert(index.Candidates(0, 0, 0, 10).Count == 0, "Unbounded query mutated during traversal");
}
index.Reset();

var rng = new Random(177);
var boxes = Enumerable.Range(0, 512).Select(_ => new Box(rng.Next(-250, 250), rng.Next(-250, 250))).ToList();
foreach (var b in boxes) index.Add(b);
for (int i = 0; i < 1000; ++i)
{
    float x = rng.Next(-220, 220), z = rng.Next(-220, 220), radius = rng.Next(1, 201);
    bool Near(Box b) => (b.X - x) * (b.X - x) + (b.Z - z) * (b.Z - z) <= radius * radius;
    var actual = index.Candidates(x, z, radius, 3 + i / 100).Where(Near);
    Assert(actual.SequenceEqual(boxes.Where(Near)), "Exact query differs from linear scan");
}

index = new ContainerIndex<Box>(Read, box => box != mobile);
foreach (var b in boxes) index.Add(b);
for (int i = 0; i < 1000; ++i)
{
    float x = rng.Next(-220, 220), z = rng.Next(-220, 220), radius = rng.Next(1, 201);
    bool Near(Box b) => (b.X - x) * (b.X - x) + (b.Z - z) * (b.Z - z) <= radius * radius;
    Assert(index.Candidates(x, z, radius, 20 + i / 6).Where(Near).SequenceEqual(boxes.Where(Near)), "Bucket order differs from linear scan");
}
index.Add(mobile);
mobile.X = -700;
Assert(index.Candidates(-700, 0, 4, 101).Contains(mobile), "Cart entered bucket");
mobile.X = 700;
Assert(!index.Candidates(-700, 0, 4, 102).Contains(mobile), "Cart left bucket");
var original = (boxes[0].X, boxes[0].Z);
boxes[0].X = -700;
boxes[0].Z = 0;
index.Invalidate();
Assert(index.Candidates(-700, 0, 4, 102)[0] == boxes[0], "Furniture moved across bins");
index.Remove(boxes[0]);
Assert(!index.Candidates(-700, 0, 4, 102).Contains(boxes[0]), "Deleted stationary box");
Assert(index.Candidates(700, 0, 4, 102).Contains(mobile), "Ordinals after removal");

var oldPoint = (boxes[1].X, boxes[1].Z);
boxes[1].X = -900;
boxes[1].Z = 0;
for (int frame = 103; frame <= 136; ++frame) index.Candidates(-900, 0, 4, frame);
Assert(index.Candidates(-900, 0, 4, 137).Contains(boxes[1]), "Missed external move during audit");
(boxes[1].X, boxes[1].Z) = oldPoint;
(boxes[0].X, boxes[0].Z) = original;
// Exercise the old linear search and the new broad phase under the same workload.
// Compare position reads and exact results. Wall time is informative, not a pass threshold.
foreach (var (size, dense) in new[] { (80, false), (512, false), (2000, false), (80, true) })
{
    index.Reset();
    var sample = dense
        ? Enumerable.Range(0, size).Select(i => new Box(i % 10, i / 10)).ToList()
        : size <= 512 ? boxes.Take(size).ToList() : Enumerable.Range(0, size).Select(i => new Box(rng.Next(-250, 250), rng.Next(-250, 250))).ToList();
    foreach (var b in sample) index.Add(b);
    int Measure(bool shared, int frames)
    {
        int hits = 0;
        reads = 0;
        for (int frame = 0; frame < frames; ++frame)
        for (int station = 0; station < 32; ++station)
        {
            float x = station % 8, z = station / 8;
            var candidates = shared ? index.Candidates(x, z, 25, frame) : sample;
            foreach (var b in candidates)
            {
                var (px, pz) = Read(b);
                if ((px - x) * (px - x) + (pz - z) * (pz - z) <= 625) ++hits;
            }
        }
        return hits;
    }
    Measure(false, 100);
    Measure(true, 100);
    var timer = Stopwatch.StartNew();
    int expected = Measure(false, 1000);
    var baseline = timer.Elapsed;
    int direct = reads;
    timer.Restart();
    long start = GC.GetAllocatedBytesForCurrentThread();
    int actual = Measure(true, 1000);
    long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
    timer.Stop();
    Assert(actual == expected && (dense || direct > reads), "Broad phase must avoid repeated reads without dropping matches");
    Assert(!dense || reads < direct + size * 50, "Skip rebuilding an unselective broad phase every frame");
    Console.WriteLine($"{size} containers (dense={dense}) x 32 stations x 1000 frames: {direct} -> {reads} position reads, {baseline.TotalMilliseconds:F2} -> {timer.Elapsed.TotalMilliseconds:F2} ms, {bytes} allocated bytes after warm-up");
}
Console.WriteLine("Container index tests passed.");

sealed class Box(float x, float z)
{
    internal float X = x, Z = z;
    internal bool Unloaded;
}
