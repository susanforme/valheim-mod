using System;
using System.Collections.Generic;
using System.Diagnostics;
using AllInOne.CommunityPatch;
using AllInOne.Terrain.Caves.Digging;
using AllInOne.Terrain.Caves.Util;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

internal static partial class VoxelWorld
{
	public static long ZoneKey(Vector3 position)
	{
		Vector2s zone = ZoneSystem.GetZone(position);
		return ((long)zone.x << 32) ^ (uint)zone.y;
	}

	private static ZoneOps Cache(long zoneKey)
	{
		if (OpCache.TryGetValue(zoneKey, out ZoneOps value))
		{
			return value;
		}
		ZoneOps zoneOps = new();
		OpCache[zoneKey] = zoneOps;
		return zoneOps;
	}

	private static ZoneOps Cache(TerrainComp terrainCompiler)
	{
		return Cache(ZoneKey(terrainCompiler.transform.position));
	}

	public static void ForgetZone(Vector3 position)
	{
		long key = ZoneKey(position);
		LastRev.Remove(key);
		FailedAttempts.Remove(key);
		OpCache.Remove(key);
		SectorProbes.Remove(key);
	}

	private static ZNetView? ValidNView(TerrainComp? terrainCompiler)
	{
		ZNetView zNetView = ((terrainCompiler != null) ? terrainCompiler.m_nview : null);
		if (!(zNetView != null) || !zNetView.IsValid())
		{
			return null;
		}
		return zNetView;
	}

	private static ZDO? OwnedZdo(TerrainComp? terrainCompiler)
	{
		ZNetView zNetView = ValidNView(terrainCompiler);
		if (!(zNetView != null) || !zNetView.IsOwner())
		{
			return null;
		}
		return zNetView.GetZDO();
	}

	public static bool HasSavedOpsAt(Vector3 position)
	{
		ZNetView zNetView = ValidNView(TerrainComp.FindTerrainCompiler(position));
		if (zNetView == null)
		{
			return false;
		}
		byte[] byteArray = zNetView.GetZDO().GetByteArray(CarveData.ZdoKey);
		if (byteArray != null)
		{
			return byteArray.Length > 8;
		}
		return false;
	}

	public static bool HasVoxelDataInSector(Vector3 position)
	{
		if (HasSavedOpsAt(position))
		{
			return true;
		}
		if (ZDOMan.instance == null || ZoneSystem.instance == null)
		{
			return false;
		}
		Vector2s zone = ZoneSystem.GetZone(position);
		long key = ZoneKey(position);
		if (SectorProbes.TryGetValue(key, out var value) && Time.time - value.Time < SectorCacheSeconds)
		{
			return value.HasData;
		}
		SectorZdos.Clear();
		ZDOMan.instance.FindSectorObjects(zone, ThisSectorOnly, SectorZdos);
		bool flag = false;
		foreach (ZDO sectorZdo in SectorZdos)
		{
			byte[] byteArray = sectorZdo.GetByteArray(CarveData.ZdoKey);
			if (byteArray != null && byteArray.Length > 8)
			{
				flag = true;
				break;
			}
		}
		SectorZdos.Clear();
		if (SectorProbes.Count >= MaxCachedSectors)
		{
			SectorProbes.Clear();
		}
		SectorProbes[key] = new SectorProbe(Time.time, flag);
		return flag;
	}

	private static RestoreBudget restores;

	internal static void PollComp(TerrainComp compiler)
	{
		if (!Settings.Ready) return;
		var view = ValidNView(compiler);
		if (!view) return;
		var data = view.GetZDO();
		long key = ZoneKey(compiler.transform.position);
		if (LastRev.TryGetValue(key, out var previous) && previous.Uid == data.m_uid &&
			previous.Revision == data.DataRevision) return;

		var bytes = data.GetByteArray(CarveData.ZdoKey);
		var cache = Cache(key);
		// Return before decoding or acknowledging a revision. TerrainComp.Update
		// will read the latest ZDO again, including any intervening removal.
		if (cache.Payload == null && bytes?.Length > 8 && Rules.TerrainJobs.Active() && FrameBudget.Adaptive && ScenePacing.Limited &&
			ZNet.instance && compiler.m_hmap && GetZone(compiler.m_hmap)?.Operations.Count is null or 0 &&
			!restores.Allow(Time.frameCount, TerrainRebuilds.Nearby(compiler.m_hmap),
				FrameBudget.RemainingMs <= 0, ref cache.Waiting)) return;
		cache.Waiting = null;
		SectorProbes.Remove(key);
		if (!TryApplyData(compiler, bytes, cache))
		{
			FailedAttempts.TryGetValue(key, out var attempts);
			if (attempts < MaxApplyAttempts)
			{
				FailedAttempts[key] = attempts + 1;
				return;
			}
			AllInOnePlugin.Log.LogWarning(string.Format("Giving up applying voxel data for zone at {0} (heightmap never became ready)", compiler.transform.position));
		}
		LastRev[key] = new RevisionStamp(data.m_uid, data.DataRevision);
		FailedAttempts.Remove(key);
	}

	private static bool TryApplyData(TerrainComp terrainCompiler, byte[]? byteArray, ZoneOps zoneOps)
	{
		if (SamePayload(zoneOps.Payload, byteArray))
		{
			return true;
		}
		if (!ApplyData(terrainCompiler, byteArray, zoneOps))
		{
			return false;
		}
		zoneOps.Payload = byteArray;
		return true;
	}

	internal static bool SamePayload(byte[]? firstPayload, byte[]? secondPayload)
	{
		if (firstPayload == secondPayload)
		{
			return true;
		}
		if (firstPayload == null || secondPayload == null || firstPayload.Length != secondPayload.Length)
		{
			return false;
		}
		for (int i = 0; i < firstPayload.Length; i++)
		{
			if (firstPayload[i] != secondPayload[i])
			{
				return false;
			}
		}
		return true;
	}

	private static bool ApplyData(TerrainComp terrainCompiler, byte[]? bytes, ZoneOps cache)
	{
		using var restore = new FrameTrace.Budgeted(Phase.CaveRestore);
		Heightmap hmap = terrainCompiler.m_hmap;
		if (hmap == null)
		{
			return false;
		}
		long decode = FrameTrace.Begin();
		CarveDataState carveDataState = CarveData.Read(bytes, out List<CarveOp> operations);
		FrameTrace.Record(Phase.CaveDecode, decode);
		VoxelZone voxelZone = GetZone(hmap);
		bool firstLoad = cache.Payload == null;
		if (carveDataState == CarveDataState.Unreadable)
		{
			cache.Unreadable = true;
			return true;
		}
		cache.Take(operations);
		operations.RemoveAll((CarveOp operation) => !IsPlausible(terrainCompiler, operation));
		if (operations.Count == 0)
		{
			if (voxelZone == null || voxelZone.Operations.Count == 0)
			{
				return true;
			}
			using (FrameTrace.Measure(Phase.CaveReplay)) voxelZone.ResetOps(operations);
			using var neighbors = FrameTrace.Measure(Phase.CaveNeighbors);
			DirtyNeighborRims(hmap);
			RescanNeighborCarves(hmap);
			return true;
		}
		if (voxelZone != null && HasOpsMissingFrom(voxelZone, cache.Keys))
		{
			using (FrameTrace.Measure(Phase.CaveReplay)) voxelZone.ResetOps(operations);
			using var neighbors = FrameTrace.Measure(Phase.CaveNeighbors);
			EnsureRimZones(hmap, voxelZone, rush: false);
			DirtyNeighborRims(hmap);
			RescanNeighborCarves(hmap);
			return true;
		}
		// A newly restored zone already knows its deepest carve. Size it once
		// instead of first sampling a pristine grid and immediately discarding it.
		var replay = PerformanceMetrics.Start();
		bool bulk = firstLoad && operations.Count > BulkReplay && (voxelZone == null || voxelZone.Operations.Count == 0);
		bool seed = bulk && voxelZone == null;
		voxelZone ??= EnsureZone(hmap, seed ? operations : null);
		if (voxelZone == null) return false;
		int applied = 0;
		ReplayedOps.Clear();
		if (bulk)
		{
			if (seed) Rescue.EjectBuried(hmap.transform.position, hmap.m_width * hmap.m_scale);
			else voxelZone.ResetOps(operations, stage: Rules.TerrainJobs.Active() && FrameBudget.Adaptive &&
				ScenePacing.Limited && ZNet.instance && !TerrainRebuilds.Nearby(hmap));
			ReplayedOps.AddRange(voxelZone.Operations);
			applied = ReplayedOps.Count;
		}
		else
		{
			foreach (CarveOp item in operations)
			{
				if (voxelZone.ApplyOp(item))
				{
					applied++;
					ReplayedOps.Add(item);
				}
			}
		}
		if (FrameTrace.Record(Phase.CaveReplay, replay.Start))
		{
			var zone = ZoneSystem.GetZone(hmap.transform.position);
			FrameTrace.Peak(Phase.CaveReplay, null, zone.x, zone.y, bulk ? "bulk" : "delta");
		}
		if (!firstLoad || applied <= BulkReplay)
		{
			foreach (CarveOp replayedOp in ReplayedOps)
			{
				OnOpApplied(replayedOp);
			}
		}
		else if (voxelZone.IsActive)
		{
			float width = (float)hmap.m_width * hmap.m_scale;
			ClutterSystem.instance?.ResetGrass(hmap.transform.position, width * 0.5f);
			Rescue.EjectBuried(hmap.transform.position, width);
		}
		if (applied > 0)
		{
			using var neighbors = FrameTrace.Measure(Phase.CaveNeighbors);
			EnsureRimZones(hmap, voxelZone, rush: false);
			DirtyNeighborsForOps(hmap, ReplayedOps);
		}
		ReplayedOps.Clear();
		if (applied > 1 && firstLoad)
		{
			voxelZone.HoldDirtyChunks();
		}
		if (applied > 1 && replay.Active)
			AllInOnePlugin.Log.Debug?.Write(string.Format("Frame {0} replayed {1}/{2} saved digs at {3} in {4:F1} ms.", Time.frameCount, applied, operations.Count,
				terrainCompiler.transform.position, replay.ElapsedMilliseconds));
		return true;
	}

	private static void DirtyNeighborsForOps(Heightmap heightmap, List<CarveOp> operations)
	{
		ForEachNeighborZone(heightmap, (VoxelZone zone) =>
		{
			zone.MarkReplayDirty(operations);
		});
	}

	private static void RescanNeighborCarves(Heightmap heightmap)
	{
		ForEachNeighborZone(heightmap, (VoxelZone zone) =>
		{
			zone.MarkNeighborCarves();
		});
	}

	private static bool HasOpsMissingFrom(VoxelZone zone, HashSet<CarveOp.Key> incoming)
	{
		foreach (CarveOp.Key appliedKey in zone.AppliedKeys)
		{
			if (!incoming.Contains(appliedKey))
			{
				return true;
			}
		}
		return false;
	}

	private static bool AppendAndSave(TerrainComp terrainCompiler, CarveOp operation, out byte[]? savedPayload)
	{
		ZDO zDO = terrainCompiler.m_nview.GetZDO();
		byte[] byteArray = zDO.GetByteArray(CarveData.ZdoKey);
		ZoneOps zoneOps = Cache(terrainCompiler);
		savedPayload = byteArray;
		if (!SamePayload(zoneOps.Payload, byteArray))
		{
			CarveDataState carveDataState = CarveData.Read(byteArray, out List<CarveOp> operations);
			zoneOps.Payload = byteArray;
			if (carveDataState == CarveDataState.Unreadable)
			{
				zoneOps.Unreadable = true;
				return false;
			}
			zoneOps.Take(operations);
		}
		if (zoneOps.Unreadable)
		{
			return false;
		}
		if (zoneOps.Keys.Contains(operation.DedupKey))
		{
			return true;
		}
		if (zoneOps.Operations.Count >= CaveSettings.MaxOpsPerZone.Value)
		{
			AllInOnePlugin.Log.LogWarning("Carve limit reached for this zone");
			return false;
		}
		zoneOps.Keys.Add(operation.DedupKey);
		zoneOps.Operations.Add(operation);
		savedPayload = CarveData.Serialize(zoneOps.Operations);
		zDO.Set(CarveData.ZdoKey, savedPayload);
		return true;
	}

	private static void MarkSynced(TerrainComp terrainCompiler, byte[]? savedPayload)
	{
		Cache(terrainCompiler).Payload = savedPayload;
	}

	private static bool IsPlausible(TerrainComp terrainCompiler, CarveOp operation)
	{
		Vector3 point = operation.Point;
		Vector3 direction = operation.Direction;
		float f = point.x + point.y + point.z + direction.x + direction.y + direction.z + operation.Radius + operation.Depth + operation.Power;
		if (!WorldRange.Finite(f) || (!WorldRange.Finite(operation.FloorHeight) && !float.IsNegativeInfinity(operation.FloorHeight)))
		{
			return false;
		}
		Heightmap hmap = terrainCompiler.m_hmap;
		if (hmap == null)
		{
			return true;
		}
		if (!hmap.IsPointInside(point, 20f))
		{
			return false;
		}
		Vector3 position = hmap.transform.position;
		float num = (float)hmap.m_width * hmap.m_scale * 0.5f;
		Vector3 worldPos = new Vector3(Mathf.Clamp(point.x, position.x - num, position.x + num), 0f, Mathf.Clamp(point.z, position.z - num, position.z + num));
		if (hmap.GetWorldHeight(worldPos, out var height))
		{
			return point.y > height - 260f - 64f;
		}
		return true;
	}

	private static bool ApplyOwned(TerrainComp compiler, CarveOp op)
	{
		if (!IsPlausible(compiler, op) || OwnedZdo(compiler) == null) return false;
		var map = compiler.m_hmap;
		if (map && EnsureZone(map) is { } zone && !zone.WouldChange(op)) return false;
		if (!AppendAndSave(compiler, op, out var saved)) return false;
		if (map && ApplyLocal(map, op))
		{
			MarkSynced(compiler, saved);
			if (op.IsCarve && !op.IsBox) PruneAround(op, playerChecks: false);
		}
		return true;
	}
}
