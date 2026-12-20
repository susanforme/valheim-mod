using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

// A base is the connected component of open workbench discs containing
// the origin. Keep the discs, not their bounding circle: gaps are not covered.
internal sealed class BaseCoverage(Vector3 origin)
{
    private readonly List<(Vector3 Center, float Range)> benches = new();
    private readonly List<(Vector3 Center, float Range)> pending = new();
    internal bool Inside => benches.Count != 0;
    internal int Count => benches.Count;
    internal (Vector3 Center, float Range) this[int index] => benches[index];
    internal float Reach { get; private set; }
    private float left, right, bottom, top;

    private static float Squared(Vector3 a, Vector3 b)
    {
        float x = a.x - b.x, z = a.z - b.z;
        return x * x + z * z;
    }

    internal static bool Covers(Vector3 center, Vector3 point, float range) =>
        Squared(center, point) < range * range;

    internal void Add(Vector3 center, float range)
    {
        if (!(range > 0) || float.IsInfinity(range)) return;
        if (!Covers(center, origin, range))
        {
            pending.Add((center, range));
            return;
        }
        Include(center, range);
    }

    private void Include(Vector3 center, float range)
    {
        if (!Inside) { left = right = center.x; bottom = top = center.z; }
        left = Math.Min(left, center.x - range);
        right = Math.Max(right, center.x + range);
        bottom = Math.Min(bottom, center.z - range);
        top = Math.Max(top, center.z + range);
        benches.Add((center, range));
        Reach = Math.Max(Reach, Math.Max(2 * range, (float)Math.Sqrt(Squared(center, origin)) + range));
    }

    // Called after each sector expansion. Revisit disconnected candidates
    // when a new bridge arrives, regardless of prefab enumeration order.
    internal void Connect()
    {
        for (int i = 0; i < benches.Count && pending.Count != 0; i++)
        {
            var a = benches[i];
            for (int j = pending.Count - 1; j >= 0; j--)
            {
                var b = pending[j];
                if (!Covers(a.Center, b.Center, a.Range + b.Range)) continue;
                pending[j] = pending[pending.Count - 1];
                pending.RemoveAt(pending.Count - 1);
                Include(b.Center, b.Range);
            }
        }
    }

    internal bool Contains(Vector3 point)
    {
        if (point.x < left || point.x > right || point.z < bottom || point.z > top) return false;
        foreach (var bench in benches)
            if (Covers(bench.Center, point, bench.Range)) return true;
        return false;
    }
}
