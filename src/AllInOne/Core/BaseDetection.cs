using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

// Follow overlapping workbench ranges from the origin. This query never
// grants access to an object or bypasses a ward, even in NoWorkbench worlds.
internal static class BaseDetection
{
	private static readonly int Workbench = "piece_workbench".GetStableHashCode();
	private static BaseCoverage current;
	private static ZNet session;
	private static int frame;
	private static Vector3 origin;
	private static Search spare;

	// Reuse the large sector buffers between queries. Results keep only the
	// workbench coordinates. No ZDO reference survives a scan.
	private sealed class Search
	{
		internal readonly HashSet<Vector2s> Visited = new();
		internal readonly HashSet<ZoneSystem.SectorIndex> Seen = new();
		internal readonly List<ZDO> Records = new(), Candidates = new();
		internal readonly HashSet<ZDOID> Considered = new();

		internal void Clear()
		{
			Visited.Clear();
			Seen.Clear();
			Records.Clear();
			Candidates.Clear();
			Considered.Clear();
		}
	}

	internal static void Reset()
	{
		current = null;
		spare = null;
		session = null;
	}

	internal static void RangeChanged()
	{
		Reset();
		// GetExtensions normally reuses the live station radius for two seconds.
		// Force a refresh on its next read, after the synced settings are applied.
		foreach (var station in CraftingStation.m_allStations)
			if (station) station.m_updateExtensionTimer = 2f;
	}

	// Membership queries in a burst often originate at different stations
	// on the same base. Reach remains relative to the original query.
	internal static BaseCoverage MembershipAt(Vector3 point)
	{
		if (current != null && frame == Time.frameCount && ReferenceEquals(session, ZNet.instance) &&
			Settings.Ready && session && !session.HaveStopped && ZoneSystem.instance && ZNetScene.instance &&
			ZDOMan.instance != null && current.Contains(point)) return current;
		return At(point);
	}

	internal static BaseCoverage At(Vector3 position)
	{
		var net = ZNet.instance;
		var scene = ZNetScene.instance;
		if (!net || net.HaveStopped || !Settings.Ready || !scene || !ZoneSystem.instance || ZDOMan.instance == null)
			return new BaseCoverage(position);

		// Cache geometry only, never permissions, inventory or occupancy.
		if (current != null && frame == Time.frameCount && ReferenceEquals(session, net) && origin.Equals(position)) return current;

		var area = new BaseCoverage(position);
		var prefab = scene.GetPrefab(Workbench);
		if (!prefab || !prefab.TryGetComponent<CraftingStation>(out var bench)) return area;
		if (net.IsServer())
		{
			var buffers = spare ?? new Search();
			spare = null;
			try { FindServerBenches(position, bench, area, buffers); }
			finally { buffers.Clear(); spare = buffers; }
		}
		else
		{
			foreach (var station in CraftingStation.m_allStations)
				if (station && station.m_nview && station.m_nview.IsValid() &&
					station.m_nview.GetZDO().GetPrefab() == Workbench &&
					station.m_nview.GetZDO().GetFloat(ZDOVars.s_health, 1f) > 0)
					area.Add(station.transform.position, station.GetStationBuildRange());

			area.Connect();
		}
		session = net;
		frame = Time.frameCount;
		origin = position;
		return current = area;
	}

	private static void FindServerBenches(Vector3 position, CraftingStation bench, BaseCoverage area, Search buffers)
	{
		float range = StationCoverage.CustomRange ?? bench.m_rangeBuild;
		float search = StationCoverage.SearchRadius(bench, range);
		var records = buffers.Records;
		var candidates = buffers.Candidates;
		float maxRange = search - StationCoverage.ExtensionMargin;
		StationCoverage.Upgrades upgrades = null;

		// Visit a sector once. A connected bench near the edge may lead into
		// sectors outside the original query. Always include the extension halo.
		void Expand(Vector3 point, float radius)
		{
			var sector = ZoneSystem.GetZone(point);
			int extent = WorldSectors.Extent(search + radius);
			int first = records.Count;
			for (int x = -extent; x <= extent; ++x)
			for (int y = -extent; y <= extent; ++y)
			{
				var key = new Vector2s(sector.x + x, sector.y + y);
				if (buffers.Visited.Add(key)) WorldSectors.Fill(key, 0, records, buffers.Seen);
			}
			if (first == records.Count) return;
			for (int i = first; i < records.Count; ++i)
			{
				var z = records[i];
				if (z.IsValid() && z.GetPrefab() == Workbench && z.GetFloat(ZDOVars.s_health, 1f) > 0)
					candidates.Add(z);
			}
		}

		Expand(position, 0);
		int expanded = 0;
		while (true)
		{
			upgrades?.Index(bench, records);
			foreach (var record in candidates)
			{
				if (buffers.Considered.Contains(record.m_uid)) continue;
				var center = record.GetPosition();
				// Defer fringe benches until their extensions are also in the search.
				if (!BaseCoverage.Covers(position, center, maxRange))
				{
					bool near = false;
					for (int i = 0; i < expanded; ++i)
						if (BaseCoverage.Covers(area[i].Center, center, area[i].Range + maxRange)) { near = true; break; }
					if (!near) continue;
				}
				buffers.Considered.Add(record.m_uid);
				var live = ZNetScene.instance.FindInstance(record.m_uid);
				if (live && live.TryGetComponent<CraftingStation>(out var station) && station.m_nview &&
					station.m_nview.IsValid() && station.m_nview.GetZDO() == record)
					area.Add(center, station.GetStationBuildRange());
				else if (bench.m_extraRangePerLevel > 0)
				{
					upgrades ??= new StationCoverage.Upgrades(bench, records);
					area.Add(center, upgrades.Range(center, range));
				}
				else area.Add(center, range);
			}
			area.Connect();
			if (expanded == area.Count) break;
			while (expanded < area.Count)
			{
				var next = area[expanded++];
				Expand(next.Center, next.Range);
			}
		}
	}
}
