using System;
using System.Collections.Generic;
using System.Diagnostics;
using AllInOne.Terrain.Caves.Digging;
using AllInOne.Terrain.Caves.Util;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

internal static partial class VoxelWorld
{
	public static void RequestClear(Heightmap heightmap)
	{
		if (!Settings.Ready || !heightmap || !ZNet.instance) return;
		if (!replay && !ZNet.instance.IsServer())
		{
			var op = NewOp(VoxelOpType.Fill, 0, heightmap.transform.position, 32f);
			Submit(Intent.Clear, op, () => RequestClear(heightmap));
			return;
		}
		var compiler = TerrainComp.FindTerrainCompiler(heightmap.transform.position);
		var view = ValidNView(compiler);
		if (!view || CarveData.Read(view.GetZDO().GetByteArray(CarveData.ZdoKey), out var saved) != CarveDataState.Ok) return;
		var hashSet = new HashSet<int>();
		foreach (var op in saved) hashSet.Add(op.Id);
		if (hashSet.Count == 0) return;
		RequestRemoveOps(compiler, hashSet);
		foreach (Vector3 item2 in NeighborPositions(heightmap))
		{
			TerrainComp terrainComp = TerrainComp.FindTerrainCompiler(item2);
			if (terrainComp != null)
			{
				RequestRemoveOps(terrainComp, hashSet);
			}
		}
	}

	public static int RestoreAt(Vector3 point, float radius)
	{
		TemporaryHeightmaps.Clear();
		Heightmap.FindHeightmap(point, radius + 8f, TemporaryHeightmaps);
		if (TemporaryHeightmaps.Count == 0)
		{
			return 0;
		}
		List<TerrainComp> list = new();
		HashSet<int> hashSet = new();
		int item = 0;
		bool flag = false;
		float num = float.PositiveInfinity;
		foreach (Heightmap temporaryHeightmap in TemporaryHeightmaps)
		{
			TerrainComp terrainComp = TerrainComp.FindTerrainCompiler(temporaryHeightmap.transform.position);
			ZNetView zNetView = ValidNView(terrainComp);
			if (zNetView == null)
			{
				continue;
			}
			list.Add(terrainComp);
			if (CarveData.Read(zNetView.GetZDO().GetByteArray(CarveData.ZdoKey), out List<CarveOp> operations) != CarveDataState.Ok)
			{
				continue;
			}
			foreach (CarveOp item2 in operations)
			{
				float num2 = Mathf.Max(radius, item2.Reach);
				float magnitude = (item2.Point - point).magnitude;
				if (magnitude <= num2)
				{
					hashSet.Add(item2.Id);
				}
				else if (magnitude - item2.Reach < num)
				{
					num = magnitude - item2.Reach;
					item = item2.Id;
					flag = true;
				}
			}
		}
		if (((hashSet.Count == 0) & flag) && num <= 8f)
		{
			hashSet.Add(item);
		}
		if (hashSet.Count == 0)
		{
			return 0;
		}
		if (!Settings.Ready || !ZNet.instance) return 0;
		void Remove()
		{
			foreach (var compiler in list) RequestRemoveOps(compiler, hashSet);
		}
		if (ZNet.instance.IsServer() || replay) Remove();
		else if (!Submit(_origin == 1 ? Intent.Restore : Intent.Spot, NewOp(VoxelOpType.Fill, 0, point, radius), Remove)) return 0;
		return hashSet.Count;
	}

	private static void RequestRemoveOps(TerrainComp terrainCompiler, HashSet<int> operationIds)
	{
		ZNetView zNetView = ValidNView(terrainCompiler);
		if (zNetView == null)
		{
			return;
		}
		if (zNetView.IsOwner())
		{
			RemoveOps(terrainCompiler, operationIds);
			return;
		}
		Route(zNetView, default, operationIds);
	}

	private static void RemoveOps(TerrainComp terrainCompiler, HashSet<int> operationIds)
	{
		ZDO zDO = terrainCompiler.m_nview.GetZDO();
		if (CarveData.Read(zDO.GetByteArray(CarveData.ZdoKey), out List<CarveOp> operations) == CarveDataState.Ok && operations.RemoveAll((CarveOp operation) => operationIds.Contains(operation.Id)) != 0)
		{
			zDO.Set(CarveData.ZdoKey, (operations.Count == 0) ? Array.Empty<byte>() : CarveData.Serialize(operations));
		}
	}
}
