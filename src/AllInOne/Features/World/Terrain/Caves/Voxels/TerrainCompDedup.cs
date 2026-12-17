using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

internal static class TerrainCompDedup
{
	private static readonly SimulationDistance ThisSectorOnly = new SimulationDistance(0, 0);

	private static readonly List<ZDO> SectorZdos = new();

	private static int _prefabHash;

	public static bool Resolve(TerrainComp arriving)
	{
		if (ZNetScene.instance == null || arriving == null)
		{
			return true;
		}
		TerrainComp terrainComp = TerrainComp.FindTerrainCompiler(arriving.transform.position);
		if (terrainComp == null || terrainComp == arriving)
		{
			return true;
		}
		bool flag = Prefer(arriving, terrainComp);
		TerrainComp winner = (flag ? arriving : terrainComp);
		TerrainComp obj = (flag ? terrainComp : arriving);
		// All peers select the same compiler. Only a legal writer may merge
		// persistent data and delete the duplicate. Unknown formats and conflicts
		// stay intact in the world instead of being truncated by the current cap.
		TerrainComp.s_instances.Remove(obj);
		obj.enabled = false;
		if (!TryMerge(obj, winner)) return flag;
		AllInOnePlugin.Log.Debug?.Write(string.Format("Culled a duplicate terrain compiler at {0}", arriving.transform.position));
		return flag;
	}

	public static TerrainComp? Acquire(Heightmap heightmap)
	{
		TerrainComp terrainComp = TerrainComp.FindTerrainCompiler(heightmap.transform.position);
		if (terrainComp != null)
		{
			return terrainComp;
		}
		if (!HasUnspawnedComp(heightmap))
		{
			return heightmap.GetAndCreateTerrainCompiler();
		}
		return null;
	}

	private static bool HasUnspawnedComp(Heightmap heightmap)
	{
		if (ZDOMan.instance == null || ZoneSystem.instance == null)
		{
			return false;
		}
		int num = PrefabHash(heightmap);
		if (num == 0)
		{
			return false;
		}
		Vector3 position = heightmap.transform.position;
		float num2 = (float)heightmap.m_width * heightmap.m_scale * 0.5f;
		SectorZdos.Clear();
		ZDOMan.instance.FindSectorObjects(ZoneSystem.GetZone(position), ThisSectorOnly, SectorZdos);
		bool result = false;
		foreach (ZDO sectorZdo in SectorZdos)
		{
			if (sectorZdo.GetPrefab() == num)
			{
				Vector3 position2 = sectorZdo.GetPosition();
				if (!(Mathf.Abs(position2.x - position.x) > num2) && !(Mathf.Abs(position2.z - position.z) > num2))
				{
					result = true;
					break;
				}
			}
		}
		SectorZdos.Clear();
		return result;
	}

	private static int PrefabHash(Heightmap heightmap)
	{
		if (_prefabHash != 0)
		{
			return _prefabHash;
		}
		GameObject terrainCompilerPrefab = heightmap.m_terrainCompilerPrefab;
		if (terrainCompilerPrefab != null)
		{
			_prefabHash = terrainCompilerPrefab.name.GetStableHashCode();
		}
		return _prefabHash;
	}

	private static bool Prefer(TerrainComp candidate, TerrainComp against)
	{
		ZDO zDO = ZdoOf(candidate);
		ZDO zDO2 = ZdoOf(against);
		if (zDO2 == null)
		{
			return true;
		}
		if (zDO == null)
		{
			return false;
		}
		int num = ByteCount(zDO, CarveData.ZdoKey);
		int num2 = ByteCount(zDO2, CarveData.ZdoKey);
		if (num != num2)
		{
			return num > num2;
		}
		int num3 = ByteCount(zDO, ZDOVars.s_TCData);
		int num4 = ByteCount(zDO2, ZDOVars.s_TCData);
		if (num3 != num4)
		{
			return num3 > num4;
		}
		ZDOID uid = zDO.m_uid;
		ZDOID uid2 = zDO2.m_uid;
		if (uid.UserID == uid2.UserID)
		{
			return uid.ID < uid2.ID;
		}
		return uid.UserID < uid2.UserID;
	}

	private static bool TryMerge(TerrainComp loser, TerrainComp winner)
	{
		if (!Settings.Ready || !ZNet.instance) return false;
		var discard = ViewOf(loser);
		var keep = ViewOf(winner);
		if (!discard || !keep || (!ZNet.instance.IsServer() && (!discard.IsOwner() || !keep.IsOwner()))) return false;
		var source = discard.GetZDO();
		var target = keep.GetZDO();
		if (source == target) return false;
		var first = CarveData.Read(target.GetByteArray(CarveData.ZdoKey), out var saved);
		var second = CarveData.Read(source.GetByteArray(CarveData.ZdoKey), out var incoming);
		if (first == CarveDataState.Unreadable || second == CarveDataState.Unreadable) return false;
		var keys = new HashSet<CarveOp.Key>();
		foreach (var op in saved) keys.Add(op.DedupKey);
		int originalCount = saved.Count;
		foreach (var op in incoming)
			if (keys.Add(op.DedupKey)) saved.Add(op);
		if (saved.Count > CaveSettings.MaxOpsPerZone.Value) return false;

		var terrain = source.GetByteArray(ZDOVars.s_TCData);
		var current = target.GetByteArray(ZDOVars.s_TCData);
		if (terrain != null && terrain.Length > 0 && current != null && current.Length > 0 &&
			!VoxelWorld.SamePayload(current, terrain)) return false;
		if (!keep.IsOwner()) keep.ClaimOwnership();
		if (!discard.IsOwner()) discard.ClaimOwnership();
		if (!keep.IsOwner() || !discard.IsOwner()) return false;
		if (saved.Count != originalCount) target.Set(CarveData.ZdoKey, CarveData.Serialize(saved));
		if (terrain != null && terrain.Length > 0 && (current == null || current.Length == 0))
			target.Set(ZDOVars.s_TCData, terrain);
		ZNetScene.instance.Destroy(loser.gameObject);
		return true;
	}

	private static int ByteCount(ZDO zoneData, int key)
	{
		return zoneData.GetByteArray(key)?.Length ?? 0;
	}

	private static ZNetView? ViewOf(TerrainComp terrainCompiler)
	{
		ZNetView zNetView = terrainCompiler.m_nview;
		if (zNetView == null)
		{
			zNetView = terrainCompiler.GetComponent<ZNetView>();
		}
		if (!(zNetView != null) || !zNetView.IsValid())
		{
			return null;
		}
		return zNetView;
	}

	private static ZDO? ZdoOf(TerrainComp terrainCompiler)
	{
		return ViewOf(terrainCompiler)?.GetZDO();
	}

	internal static void Reset()
	{
		SectorZdos.Clear(); _prefabHash = 0;
	}
}
