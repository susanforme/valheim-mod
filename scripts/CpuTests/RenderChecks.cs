using AllInOne.CommunityPatch.Client;
using UnityEngine;

static class RenderChecks
{
    static void Assert(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    internal static void Run()
    {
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
        Tint(true, false);
        int uploads = 0;
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; ++i) if (Tint(true, false)) uploads++;
        long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
        Assert(uploads == 0 && bytes == 0, "Redundant color update");
        Assert(Tint(false, false) && original == null && colors.SequenceEqual(raw), "Restoring original colors");
        colors[0] = new Color32(255, 0, 0, 255);
        var protectedColor = colors[16];
        Tint(true, false);
        Assert(MeshEdits.Same(colors[16], protectedColor), "Protected biome changed");
        System.Console.WriteLine($"Render checks: {channels} channel writes for 8 masks, 128 paint edits, 100 repeat tints: {uploads} uploads requested, {bytes} bytes allocated.");
    }
}
