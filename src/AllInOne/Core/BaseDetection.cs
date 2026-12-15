using UnityEngine;

namespace AllInOne;

// A base consists of the workbenches covering the origin. This query never
// grants access to an object or bypasses a ward, even in NoWorkbench worlds.
internal static class BaseDetection
{
	private static readonly int Workbench = "piece_workbench".GetStableHashCode();
	private static BaseCoverage current;
	private static ZNet session;
	private static int frame;
	private static Vector3 origin;

	internal static void Reset()
	{
		current = null;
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
		if (net.IsServer()) FindServerBenches(position, bench, area);
		else
			foreach (var station in CraftingStation.m_allStations)
				if (station && station.m_nview && station.m_nview.IsValid() &&
					station.m_nview.GetZDO().GetPrefab() == Workbench)
					area.Add(station.transform.position, station.GetStationBuildRange());

		session = net;
		frame = Time.frameCount;
		origin = position;
		return current = area;
	}

	private static void FindServerBenches(Vector3 position, CraftingStation bench, BaseCoverage area)
	{
		float range = StationCoverage.CustomRange ?? bench.m_rangeBuild;
		var records = WorldSectors.Nearby(position, StationCoverage.SearchRadius(bench, range));
		StationCoverage.Upgrades upgrades = null;
		foreach (var record in records)
		{
			if (!record.IsValid() || record.GetPrefab() != Workbench || !(record.GetFloat(ZDOVars.s_health, 1f) > 0)) continue;
			var center = record.GetPosition();
			var live = ZNetScene.instance.FindInstance(record.m_uid);
			if (live && live.TryGetComponent<CraftingStation>(out var station) && station.m_nview)
				area.Add(center, station.GetStationBuildRange());
			else if (bench.m_extraRangePerLevel > 0)
			{
				upgrades ??= new StationCoverage.Upgrades(bench, records);
				area.Add(center, upgrades.Range(center, range));
			}
			else area.Add(center, range);
		}
	}
}
