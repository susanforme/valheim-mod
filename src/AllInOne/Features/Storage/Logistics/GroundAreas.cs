using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Logistics;

internal static partial class LogisticsWorld
{
	// Single synchronous poll. The first query retains the original sector
	// order. Subsequent drops only visit potential storage records. Never
	// cache a lease, permission, exact distance or inventory result.
	internal sealed class PollAreas
	{
		private sealed class Area
		{
			internal readonly List<ZDO> Records = new(), Storage = new();
			internal bool Indexed;
			internal void Clear()
			{
				Records.Clear();
				Storage.Clear();
				Indexed = false;
			}
		}

		private readonly HashSet<ZoneSystem.SectorIndex> seen = new();
		private readonly Dictionary<(Vector2s, int), Area> areas = new();
		private readonly Stack<Area> spare = new();
		private readonly Dictionary<int, bool> containers = new();
		private Area overflow = new();
		private int revision;

		internal List<ZDO> Read(Vector3 position, float radius, bool storageOnly = false)
		{
			int version = CommunityPatch.SectorChanges.Version;
			// WorldSectors.Fill uses FindObjects directly. The supported trader
			// postfix appends rooms only to FindSectorObjects, outside this scan.
			if (revision != version || !CommunityPatch.SectorChanges.CanQuery) { Clear(); revision = version; }
			var sector = ZoneSystem.GetZone(position);
			int extent = WorldSectors.Extent(radius);
			if (!areas.TryGetValue((sector, extent), out var area))
			{
				if (areas.Count < 8)
				{
					area = spare.Count > 0 ? spare.Pop() : new Area();
					areas.Add((sector, extent), area);
				}
				else
				{
					area = overflow;
					area.Clear();
				}
				seen.Clear();
				WorldSectors.Fill(sector, extent, area.Records, seen);
				if (PerformanceMetrics.Enabled) PerformanceMetrics.Count(WorkKind.Ground, area.Records.Count);
			}
			else PerformanceMetrics.Count(WorkKind.Ground, 0, 1);
			if (!storageOnly) return area.Records;
			if (!area.Indexed)
			{
				foreach (var record in area.Records)
				{
					if (!record.IsValid()) continue;
					int hash = record.GetPrefab();
					if (!containers.TryGetValue(hash, out bool include))
						containers.Add(hash, include = HasContainer(hash));
					if (include) area.Storage.Add(record);
				}
				area.Indexed = true;
			}
			return area.Storage;
		}

		internal void Clear()
		{
			foreach (var area in areas.Values)
			{
				area.Clear();
				if (area.Records.Capacity <= 65536) spare.Push(area);
			}
			areas.Clear();
			containers.Clear();
			overflow.Clear();
			if (overflow.Records.Capacity > 65536) overflow = new Area();
			seen.Clear();
		}
	}
}
