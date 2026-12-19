using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

// Unlike base membership, building requirements match the requested station
// by name and respect the world's NoWorkbench rule. Only the server approves.
internal static class StationCoverage
{
	internal static float? CustomRange => PlacementRules.Enabled && AllInOnePlugin.StationRangeEnabled?.Value == true
		? AllInOnePlugin.StationBuildRange.Value : null;

	private static bool ServerReady => Settings.Ready && ZNet.instance && !ZNet.instance.HaveStopped &&
		ZNet.instance.IsServer() && ZoneSystem.instance && ZNetScene.instance && ZDOMan.instance != null;

	internal const float ExtensionMargin = 10f;

	// Allow for ten levels and nearby extension pieces in adjacent sectors.
	internal static float SearchRadius(CraftingStation station, float range, StationExtension extension = null) =>
		Mathf.Max(station ? range + 10f * station.m_extraRangePerLevel : 0f,
			extension ? extension.m_maxStationDistance : 0f) + ExtensionMargin;

	internal static bool HasRequiredStation(CraftingStation station, Vector3 position)
	{
		if (!ServerReady) return false;
		if (!station || ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoWorkbench)) return true;
		return CraftingStation.HaveBuildStationInRange(station.m_name, position) ||
			CheckRecords(position, station, null, default, horizontal: true);
	}

	internal static bool CanPlace(Piece piece, Vector3 target, ZDOID moving)
	{
		if (!ServerReady || !piece) return false;
		var station = ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoWorkbench) ? null : piece.m_craftingStation;
		var extension = piece.GetComponent<StationExtension>();
		return (!station && !extension) || CheckRecords(target, station, extension, moving, horizontal: false);
	}

	// A moving piece cannot count as its own station or upgrade. Placement
	// checks 3D distance and must also connect any extension at its new pose.
	private static bool CheckRecords(Vector3 target, CraftingStation station, StationExtension extension,
		ZDOID moving, bool horizontal)
	{
		float range = station ? CustomRange ?? station.m_rangeBuild : 0f;
		var records = WorldSectors.Nearby(target, SearchRadius(station, range, extension));
		var types = new Dictionary<int, CraftingStation>();
		bool covered = !station, connected = !extension;
		Upgrades upgrades = null;
		foreach (var record in records)
		{
			if (!Usable(record, moving)) continue;
			int hash = record.GetPrefab();
			if (!types.TryGetValue(hash, out var bench))
			{
				var prefab = ZNetScene.instance.GetPrefab(hash);
				types[hash] = bench = prefab ? prefab.GetComponent<CraftingStation>() : null;
			}
			if (!bench) continue;
			var center = record.GetPosition();
			if (!connected && extension.m_craftingStation && bench.m_name == extension.m_craftingStation.m_name &&
				Vector3.Distance(center, target) < extension.m_maxStationDistance) connected = true;
			if (!covered && bench.m_name == station.m_name)
			{
				bool Covers(float radius) => horizontal ? BaseCoverage.Covers(center, target, radius) :
					Vector3.Distance(center, target) < radius;
				covered = Covers(range);
				if (!covered && station.m_extraRangePerLevel > 0 &&
					(!horizontal || Covers(range + 10f * station.m_extraRangePerLevel)))
				{
					upgrades ??= new Upgrades(station, records, moving);
					covered = Covers(upgrades.Range(center, range));
				}
			}
			if (covered && connected) return true;
		}
		return false;
	}

	private static bool Usable(ZDO record, ZDOID moving) => record.IsValid() &&
		(moving.IsNone() || record.m_uid != moving) && record.GetFloat(ZDOVars.s_health, 1f) > 0;

	// Remote zones may only exist as ZDOs. Index extensions once per query,
	// then count non-stackable upgrades once by piece name for each station.
	internal sealed class Upgrades
	{
		private readonly List<(StationExtension Type, Vector3 Position)> parts = new();
		private readonly HashSet<string> names = new();
		private readonly float bonus;
		private readonly Dictionary<int, StationExtension> types = new();
		private int indexed;

		internal Upgrades(CraftingStation station, List<ZDO> records, ZDOID moving = default)
		{
			bonus = station.m_extraRangePerLevel;
			Index(station, records, moving);
		}

		internal void Index(CraftingStation station, List<ZDO> records, ZDOID moving = default)
		{
			while (indexed < records.Count)
			{
				var record = records[indexed++];
				if (!Usable(record, moving)) continue;
				int hash = record.GetPrefab();
				if (!types.TryGetValue(hash, out var part))
				{
					var prefab = ZNetScene.instance.GetPrefab(hash);
					types[hash] = part = prefab ? prefab.GetComponent<StationExtension>() : null;
				}
				if (part && part.m_craftingStation && part.m_craftingStation.m_name == station.m_name)
					parts.Add((part, record.GetPosition()));
			}
		}

		internal float Range(Vector3 center, float range)
		{
			names.Clear();
			foreach (var (part, position) in parts)
			{
				if (!(Vector3.Distance(center, position) < part.m_maxStationDistance)) continue;
				var piece = part.GetComponent<Piece>();
				if (piece && (names.Add(piece.m_name) || part.m_stack)) range += bonus;
			}
			return range;
		}
	}
}
