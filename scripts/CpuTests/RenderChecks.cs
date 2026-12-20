using AllInOne.CommunityPatch;
using AllInOne.CommunityPatch.Client;
using UnityEngine;

static class RenderChecks
{
    static void Assert(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    static void VerifyOffsets()
    {
        var buffer = new BatchOffsets();
        foreach (int count in new[] { 60000, 3, 16384, 32768, 49151, 60000 })
        {
            var original = Enumerable.Range(0, count).Select(i => new Vector2(i * .325f, -i * .15f)).ToList();
            var working = new List<Vector2>(original);
            var segments = new List<(int length, Vector2 delta)>();
            buffer.Clear();
            for (int start = 0; start < count;)
            {
                int length = Math.Min(count - start, (start % 2300) + 1193);
                var delta = new Vector2(start / 13.37f, 1 - start / 285f);
                segments.Add((length, delta));
                buffer.Add(length, delta);
                start += length;
            }
            void Original()
            {
                int at = 0;
                foreach (var (length, delta) in segments)
                {
                    int end = at + length;
                    for (; at < end; ++at) working[at] += delta;
                }
            }
            Original();
            var actual = buffer.Apply(original, out bool parallel);
            Assert(parallel == (count >= 32768 && CpuWork.Limit > 1), "Batch scheduling");
            Assert(working.SequenceEqual(actual.Take(count)), "UV offsets or stripe boundary");
            if (CpuWork.TryEnter())
            {
                try
                {
                    Assert(buffer.Apply(original, out parallel).Take(count).SequenceEqual(working) && !parallel &&
                        !CpuWork.TryEnter(), "Busy UV work must be serial");
                }
                finally { CpuWork.Leave(); }
            }
            if (count < 16384) continue;
            void Batch() { for (int i = 0; i < 50; ++i) buffer.Apply(original, out _); }
            Checks.Benchmark($"50 batch UVs {count}, old list", () =>
            {
                for (int i = 0; i < 50; ++i) Original();
            }, Batch);
            if (count >= 32768) Checks.Benchmark($"50 batch UVs {count}, serial array", () =>
            {
                Assert(CpuWork.TryEnter(), "Busy while benchmarking");
                try { Batch(); }
                finally { CpuWork.Leave(); }
            }, Batch);
        }
    }

    internal static void Run()
    {
        VerifyOffsets();
        var index = new BatchIndex<int>();
        int visits = 0;
        for (int layer = 0; layer < 3; layer++)
            for (int i = 0; i < 32; i++) index.Add(i);
        for (int piece = 0; piece < 32; piece++)
        {
            int expected = piece + 64;
            for (int at = index.Last(piece); at >= 0; at = index.Previous(at))
            {
                Assert(at == expected, "Mixed renderer owner or missing material slice");
                expected -= 32;
                visits++;
            }
            Assert(expected < 0, "Missing linked part");
        }
        Assert(visits == 96 && index.Last(32) == -1, "Extra renderer probes");
        index.Clear();
        index.Add(7);
        Assert(index.Last(1) < 0 && index.Last(7) == 0 && index.Previous(0) < 0, "Stale part after Show");
        System.Console.WriteLine($"Building health: 32 pieces x 3 material groups, 3072 -> {visits} renderer checks.");
        var vertices = new List<Vector3> { new(1, 2, 3) };
        var normals = new List<Vector3> { Vector3.up };
        var tangents = new List<Vector4> { new(1, 0, 0, -1) };
        int channels = 0;
        for (int mask = 0; mask < 8; ++mask)
        {
            float y = vertices[0].y;
            if ((mask & 1) != 0) y = MathF.BitIncrement(y);
            var normal = normals[0];
            if ((mask & 2) != 0) normal.x += 1e-7f;
            var tangent = tangents[0];
            if ((mask & 4) != 0) tangent.w = -tangent.w;
            MeshEdits edits = default;
            edits.Write(vertices, normals, tangents, 0, y, normal, tangent);
            Assert(edits.Positions == ((mask & 1) != 0) && edits.Normals == ((mask & 2) != 0) &&
                edits.Tangents == ((mask & 4) != 0), "Wrong mesh channel mask");
            Assert(vertices[0].Equals(new Vector3(1, y, 3)) && normals[0].Equals(normal) &&
                tangents[0].Equals(tangent), "Lost vertex edit");
            channels += (edits.Positions ? 1 : 0) + (edits.Normals ? 1 : 0) + (edits.Tangents ? 1 : 0);
            edits = default;
            edits.Write(vertices, normals, tangents, 0, y, normal, tangent);
            Assert(!edits.Positions && !edits.Normals && !edits.Tangents, "Repeated mesh edit");
        }
        var ring = new Color32[128];
        var scratch = new Color32[1024];
        scratch[128] = new(1, 2, 3, 4);
        Assert(MeshEdits.Matches(ring, scratch, 128), "Compared unused scratch capacity");
        for (int i = 0; i < ring.Length; ++i)
        {
            scratch[i] = new Color32(0, 0, 0, 1);
            Assert(!MeshEdits.Matches(ring, scratch, 128), "Lost paint alpha");
            scratch[i] = default;
        }

        const int width = 32;
        var colors = new List<Color32>();
        for (int z = 0; z <= width; ++z)
        for (int x = 0; x <= width; ++x)
            colors.Add(new Color32((byte)(255 - 255 * x / width), 0, 0, (byte)(255 * x / width)));
        var raw = colors.ToArray();
        Color32[] original = null;
        bool Tint(bool shore, bool ash) => MeshEdits.Tint(colors, ref original, width, true, shore, 3, 2, ash);
        Assert(Tint(true, false) && original.SequenceEqual(raw), "Missing raw color snapshot");
        var first = colors.ToArray();
        Assert(first[16].b > 0 && first[16].r < 10, "Shore blend");
        var saved = original;
        Assert(Tint(true, true) && colors[16].b == 0 && colors[16].a > 0, "Changed biome");
        Assert(Tint(true, false) && ReferenceEquals(original, saved) && colors.SequenceEqual(first),
            "Tint compounded or backup replaced");
        // Warm the same hot loop before measuring steady-state allocations.
        // Report uploads separately so a runtime allocation cannot mask a dirty mesh.
        for (int i = 0; i < 100; i++)
            Assert(!Tint(true, false), "Repeated tint requested an upload during warm-up");
        int uploads = 0;
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; ++i) if (Tint(true, false)) uploads++;
        long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
        Assert(uploads == 0, $"Repeated tint requested {uploads} uploads");
        Assert(bytes == 0, $"Repeated tint allocated {bytes} bytes");
        Assert(Tint(false, false) && original == null && colors.SequenceEqual(raw), "Restoring original colors");
        colors[0] = new Color32(255, 0, 0, 255);
        var protectedColor = colors[16];
        Tint(true, false);
        Assert(MeshEdits.Same(colors[16], protectedColor), "Protected biome changed");
        System.Console.WriteLine($"Render checks: {channels} channel writes for 8 masks, 128 paint edits, 100 repeat tints: {uploads} uploads requested, {bytes} bytes allocated.");
    }
}
