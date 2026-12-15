using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Logistics;

internal static class WarehouseBase
{
	private static readonly int Workbench = "piece_workbench".GetStableHashCode();
	private static BaseCoverage current;
	private static int frame;
	private static Vector3 origin;

	internal static void Reset() => current = null;

	// Share geometry for a single frame only. Permissions and occupancy are
	// checked separately for every request, including the final lease commit.
	internal static BaseCoverage At(Vector3 position)
	{
		if (current != null && frame == Time.frameCount && origin.Equals(position)) return current;
		var area = new BaseCoverage(position);
		var scene = ZNetScene.instance;
		if (!scene || !ZoneSystem.instance || ZDOMan.instance == null || !ZNet.instance) return area;
		var prefab = scene.GetPrefab(Workbench);
		if (!prefab || !prefab.TryGetComponent<CraftingStation>(out var bench)) return area;
		if (ZNet.instance.IsServer()) FindServerBenches(position, bench, area);
		else
			foreach (var station in CraftingStation.m_allStations)
				if (station && station.m_nview && station.m_nview.IsValid() &&
					station.m_nview.GetZDO().GetPrefab() == Workbench)
					area.Add(station.transform.position, station.GetStationBuildRange());
		frame = Time.frameCount;
		origin = position;
		return current = area;
	}

	// Hosts and dedicated servers need the same result even when the requesting
	// player is in a zone with no live GameObjects on the server.
	private static void FindServerBenches(Vector3 player, CraftingStation bench, BaseCoverage area)
	{
		float range = AllInOnePlugin.StationRangeEnabled.Value ? AllInOnePlugin.StationBuildRange.Value : bench.m_rangeBuild;
		float bonus = bench.m_extraRangePerLevel;
		var records = LogisticsWorld.Nearby(player, range + 10 * bonus + 10);
		var upgrades = new List<(StationExtension Type, Vector3 Position)>();
		var types = new Dictionary<int, StationExtension>();
		var names = new HashSet<string>();
		var unloaded = new List<Vector3>();
		foreach (var record in records)
		{
			if (!record.IsValid() || record.GetFloat(ZDOVars.s_health, 1f) <= 0) continue;
			int id = record.GetPrefab();
			if (id == Workbench)
			{
				var live = ZNetScene.instance.FindInstance(record.m_uid);
				if (live && live.TryGetComponent<CraftingStation>(out var station) && station.m_nview)
					area.Add(record.GetPosition(), station.GetStationBuildRange());
				else unloaded.Add(record.GetPosition());
			}
		}
		if (unloaded.Count == 0) return;
		if (bonus > 0)
			foreach (var record in records)
			{
				if (!record.IsValid() || record.GetFloat(ZDOVars.s_health, 1f) <= 0) continue;
				int id = record.GetPrefab();
				if (!types.TryGetValue(id, out var extension))
				{
					var prefab = ZNetScene.instance.GetPrefab(id);
					types[id] = extension = prefab ? prefab.GetComponent<StationExtension>() : null;
				}
				if (extension && extension.m_craftingStation && extension.m_craftingStation.m_name == bench.m_name)
					upgrades.Add((extension, record.GetPosition()));
			}
		foreach (var center in unloaded)
		{
			names.Clear();
			float actual = range;
			foreach (var upgrade in upgrades)
			{
				if (Vector3.Distance(center, upgrade.Position) >= upgrade.Type.m_maxStationDistance) continue;
				var piece = upgrade.Type.GetComponent<Piece>();
				if (piece && (names.Add(piece.m_name) || upgrade.Type.m_stack)) actual += bonus;
			}
			area.Add(center, actual);
		}
	}
}
