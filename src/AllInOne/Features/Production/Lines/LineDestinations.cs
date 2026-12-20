using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

internal static partial class LineDispatch
{
    internal static bool SameBase(ZDO a, ZDO b, BaseCoverage area) => a.m_uid != b.m_uid &&
        area.Contains(a.GetPosition()) && area.Contains(b.GetPosition());

    // Only manually named destinations need discovery. Share sector reads
    // across producers and overlapping benches, including remote server zones.
    private static readonly Dictionary<string, List<ZDOID>> Groups = new(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<Vector2s> Indexed = new();
    private static readonly HashSet<ZoneSystem.SectorIndex> Seen = new();
    private static readonly List<ZDO> Records = new();
    private static BaseCoverage indexedArea;
    private static float nextIndex;

    private static void ClearNames()
    {
        Groups.Clear();
        Indexed.Clear();
        Seen.Clear();
        Records.Clear();
        indexedArea = null;
        nextIndex = 0;
    }

    // The index is a broad phase only. Linked rechecks current coverage and
    // names both before taking ownership and before committing a transfer.
    private static IReadOnlyList<ZDOID> NamedTargets(BaseCoverage area, string name)
    {
        if (!area.Inside) return Array.Empty<ZDOID>();
        if (nextIndex <= Time.unscaledTime)
        {
            ClearNames();
            nextIndex = Time.unscaledTime + .5f;
        }
        if (indexedArea != area)
        {
            for (int i = 0; i < area.Count; ++i)
            {
                var bench = area[i];
                var sector = ZoneSystem.GetZone(bench.Center);
                int extent = WorldSectors.Extent(bench.Range);
                for (int x = -extent; x <= extent; ++x)
                for (int y = -extent; y <= extent; ++y)
                {
                    var key = new Vector2s(sector.x + x, sector.y + y);
                    if (Indexed.Add(key)) WorldSectors.Fill(key, 0, Records, Seen);
                }
            }
            foreach (var z in Records)
            {
                if (!z.IsValid()) continue;
                var label = z.GetString(SaveKeys.StationName);
                if (label.Length == 0) continue;
                if (!Groups.TryGetValue(label, out var ids)) Groups[label] = ids = new();
                ids.Add(z.m_uid);
            }
            Records.Clear();
            indexedArea = area;
        }
        return Groups.TryGetValue(name, out var matches) ? matches : Array.Empty<ZDOID>();
    }
}
