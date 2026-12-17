using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using AllInOne.CommunityPatch;

namespace AllInOne.Terrain.Caves.Voxels;

internal partial class VoxelZone
{
	public bool IsGroundMissingAt(Vector3 worldPosition)
	{
		if ((_dirty.Count == 0 && _baking.Count == 0) || _heights == null)
		{
			return false;
		}
		int num = Mathf.Clamp(Mathf.RoundToInt((worldPosition.x - Origin.x) / HorizontalSpacing), 0, NX - 1) / 16;
		int num2 = Mathf.Clamp(Mathf.RoundToInt((worldPosition.y - Origin.y) / 1f), 0, NY - 1) / 16;
		int num3 = Mathf.Clamp(Mathf.RoundToInt((worldPosition.z - Origin.z) / HorizontalSpacing), 0, NZ - 1) / 16;
		for (int i = num2 - 1; i <= num2; i++)
		{
			for (int j = num3 - 1; j <= num3; j++)
			{
				for (int k = num - 1; k <= num; k++)
				{
					Vector3Int item = new Vector3Int(k, i, j);
					if (k >= 0 && i >= 0 && j >= 0 && !_meshed.Contains(item) && (_dirty.Contains(item) || _baking.Contains(item)))
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	public void HoldDirtyChunks()
	{
		_meshed.ExceptWith(_dirty);
	}

	private void DropChunksOutsideGrid()
	{
		_staleChunks.Clear();
		foreach (Vector3Int key in _chunks.Keys)
		{
			if (key.x >= _chunksX || key.y >= _chunksY || key.z >= _chunksZ)
			{
				_staleChunks.Add(key);
			}
		}
		foreach (Vector3Int staleChunk in _staleChunks)
		{
			DropChunk(staleChunk, _chunks[staleChunk]);
		}
		_staleChunks.Clear();
	}

	private void MarkSampleRange(HashSet<Vector3Int> target, int minimumX, int minimumY, int minimumZ, int maximumX, int maximumY, int maximumZ)
	{
		int num = Mathf.Max(0, Mathf.CeilToInt((float)(minimumX - 16) / 16f));
		int num2 = Mathf.Min(_chunksX - 1, Mathf.FloorToInt((float)(maximumX + 1) / 16f));
		int num3 = Mathf.Max(0, Mathf.CeilToInt((float)(minimumY - 16) / 16f));
		int num4 = Mathf.Min(_chunksY - 1, Mathf.FloorToInt((float)(maximumY + 1) / 16f));
		int num5 = Mathf.Max(0, Mathf.CeilToInt((float)(minimumZ - 16) / 16f));
		int num6 = Mathf.Min(_chunksZ - 1, Mathf.FloorToInt((float)(maximumZ + 1) / 16f));
		for (int i = num3; i <= num4; i++)
		{
			for (int j = num5; j <= num6; j++)
			{
				for (int k = num; k <= num2; k++)
				{
					target.Add(new Vector3Int(k, i, j));
				}
			}
		}
	}

	private void MarkAllDirty()
	{
		for (int i = 0; i < _chunksY; i++)
		{
			for (int j = 0; j < _chunksZ; j++)
			{
				for (int k = 0; k < _chunksX; k++)
				{
					_dirty.Add(new Vector3Int(k, i, j));
				}
			}
		}
	}

	public void MarkRimDirty()
	{
		TerrainDomain.SurfaceChanged(SourceHeightmap);
		if (_heights != null && !(Root == null))
		{
			MarkEdgeChunks(positiveX: true, negativeX: true, positiveZ: true, negativeZ: true);
		}
	}

	private void MarkEdgeChunks(bool positiveX, bool negativeX, bool positiveZ, bool negativeZ)
	{
		for (int i = 0; i < _chunksY; i++)
		{
			for (int j = 0; j < _chunksX; j++)
			{
				if (positiveX)
				{
					_dirty.Add(new Vector3Int(_chunksX - 1, i, j));
				}
				if (negativeX)
				{
					_dirty.Add(new Vector3Int(0, i, j));
				}
				if (positiveZ)
				{
					_dirty.Add(new Vector3Int(j, i, _chunksZ - 1));
				}
				if (negativeZ)
				{
					_dirty.Add(new Vector3Int(j, i, 0));
				}
			}
		}
	}

	public void ForceRemeshAll()
	{
		MarkAllDirty();
	}

	private GameObject? previousRoot;
	private List<Chunk>? previousChunks;

	private void StageReplacement()
	{
		previousRoot = Root;
		previousChunks = new List<Chunk>(_chunks.Values);
		_chunks.Clear();
		_meshed.Clear();
		CreateHiddenRoot();
		BeginSwap();
		if (_swapTimer.Active) StreamingStats.Staged(_dirty.Count);
	}

	private void CreateHiddenRoot()
	{
		Root = new GameObject("HearthBelow_Voxels");
		Root.transform.SetParent(SourceHeightmap.transform, false);
		Root.layer = _layer;
		Root.SetActive(false);
	}

	private void BeginSwap()
	{
		_swapPending = true;
		_swapTimer = PerformanceMetrics.Start();
		_meshTicks = _meshFrames = 0;
	}

	private void ReleasePrevious()
	{
		if (previousChunks == null) return;
		if (previousRoot) previousRoot.SetActive(false);
		foreach (var chunk in previousChunks)
		{
			// Destroy is queued. Disable explicitly during this handoff.
			if (chunk.Collider) chunk.Collider.enabled = false;
			DestroyChunk(chunk);
		}
		if (previousRoot) UnityEngine.Object.Destroy(previousRoot);
		previousRoot = null;
		previousChunks = null;
	}

	private void RemeshNow()
	{
		using var trace = FrameTrace.Measure(Phase.CaveRemesh);
		if (Root == null)
		{
			return;
		}
		foreach (Vector3Int item in _dirty)
		{
			BuildChunkMesh(item);
		}
		_dirty.Clear();
	}

	public static void DestroyFinishedOrphans()
	{
		for (int num = OrphanedBakes.Count - 1; num >= 0; num--)
		{
			if (OrphanedBakes[num].Bake.IsCompleted)
			{
				UnityEngine.Object.Destroy(OrphanedBakes[num].Mesh);
				OrphanedBakes.RemoveAt(num);
			}
		}
	}

	private void LandBakes()
	{
		if (_baking.Count == 0)
		{
			return;
		}
		_pumpList.Clear();
		_pumpList.AddRange(_baking);
		foreach (Vector3Int pump in _pumpList)
		{
			Chunk chunk = _chunks[pump];
			if (chunk.Bake.IsCompleted)
			{
				Mesh sharedMesh = chunk.Collider.sharedMesh;
				chunk.Collider.sharedMesh = chunk.Baking;
				chunk.Collider.enabled = !_swapPending;
				if (sharedMesh != null && sharedMesh != chunk.Baking)
				{
					UnityEngine.Object.Destroy(sharedMesh);
				}
				chunk.Baking = null;
				chunk.Bake = null;
				_baking.Remove(pump);
				if (!_dirty.Contains(pump))
				{
					_meshed.Add(pump);
				}
			}
		}
	}

	private void AbandonBake(Vector3Int chunkKey, Chunk chunk)
	{
		if (!(chunk.Baking == null))
		{
			OrphanedBakes.Add(new OrphanedBake(chunk.Bake, chunk.Baking));
			chunk.Baking = null;
			chunk.Bake = null;
			_baking.Remove(chunkKey);
		}
	}

	public void Rush()
	{
		_rush = _dirty.Count > 0;
	}

	// The first dirty tile makes progress even when other work exhausted
	// the frame. Promote the oldest deferred tiles ahead of a constantly
	// dirty nearby tile without giving each zone a separate time budget.
	private int skipped;
	internal int Urgency => skipped >= 8 ? skipped : _rush ? 1 : 0;

	public void Pump(ref long started, bool standing)
	{
		if (Root == null)
		{
			return;
		}
		LandBakes();
		// Start after sorting and landing completed bakes. A slow handoff must
		// not prevent the first dirty chunk from making progress.
		bool first = started == 0;
		if (first && _dirty.Count > 0) started = Stopwatch.GetTimestamp();
		long deadline = started + (_rush ? RushTicks : PumpTicks);
		// Never make collision handoffs, a pending ground swap or a
		// teleport wait for optional rendering work on a player host.
		bool urgent = _rush || standing || _frozenBodies.Count != 0 || (_swapPending && HasCarvedGeometry &&
			(previousChunks == null || ZNet.instance && TerrainRebuilds.Nearby(SourceHeightmap)));
		if (_dirty.Count > 0 && (first || FrameBudget.Available(deadline) && (urgent || FrameBudget.RemainingMs > 0)))
		{
			skipped = 0;
			var mesh = _swapPending && _swapTimer.Active ? PerformanceMetrics.Start() : default;
			_pumpList.Clear();
			_pumpList.AddRange(_dirty);
			foreach (Vector3Int pump in _pumpList)
			{
				BuildChunkMesh(pump, bakeOffThread: true);
				_dirty.Remove(pump);
				if (!FrameBudget.Available(deadline) || !urgent && FrameBudget.RemainingMs <= 0)
				{
					break;
				}
			}
			if (mesh.Active)
			{
				_meshTicks += mesh.ElapsedTicks;
				_meshFrames++;
			}
			if (_dirty.Count == 0)
			{
				_rush = false;
			}
		}
		else skipped = _dirty.Count == 0 ? 0 : skipped + 1;
		if (_swapPending && _dirty.Count == 0 && _baking.Count == 0)
		{
			if (!HasCarvedGeometry && previousChunks == null)
			{
				UnfreezeLooseBodies();
			}
			else
			{
				Swap();
			}
		}
	}

	public void SwapNow()
	{
		if (!_swapPending || Root == null)
		{
			return;
		}
		LandBakes();
		if (_dirty.Count + _baking.Count > SwapNowLimit)
		{
			Rush();
			return;
		}
		RemeshNow();
		_pumpList.Clear();
		_pumpList.AddRange(_baking);
		foreach (Vector3Int pump in _pumpList)
		{
			try
			{
				_chunks[pump].Bake.Wait();
			}
			catch (AggregateException)
			{
			}
		}
		LandBakes();
		Swap();
	}

	private void ResetGrassOverDigs()
	{
		ClutterSystem instance = ClutterSystem.instance;
		if (instance == null)
		{
			return;
		}
		int num = Operations.Count;
		VoxelZone[] neighbors = _neighbors;
		for (int i = 0; i < neighbors.Length; i++)
		{
			num += neighbors[i]?.Operations.Count ?? 0;
		}
		if (num > 8)
		{
			instance.ResetGrass(SourceHeightmap.transform.position, _zoneSize * 0.5f);
			return;
		}
		foreach (CarveOp operation in Operations)
		{
			instance.ResetGrass(operation.Point, operation.Reach + 2f);
		}
		neighbors = _neighbors;
		foreach (VoxelZone voxelZone in neighbors)
		{
			if (voxelZone == null)
			{
				continue;
			}
			foreach (CarveOp operation2 in voxelZone.Operations)
			{
				instance.ResetGrass(operation2.Point, operation2.Reach + 2f);
			}
		}
	}

	private void Swap()
	{
		_swapPending = false;
		_rush = false;
		foreach (Chunk value in _chunks.Values)
		{
			value.Collider.enabled = true;
		}
		if (Root != null)
		{
			Root.SetActive(VoxelWorld.OverworldVisible);
		}
		if (SourceHeightmap.m_renderGroupSubscriber != null)
		{
			SourceHeightmap.m_renderGroupSubscriber.enabled = false;
		}
		if (SourceHeightmap.m_meshRenderer != null)
		{
			SourceHeightmap.m_meshRenderer.enabled = VoxelWorld.DebugVanillaVisible;
		}
		if (SourceHeightmap.m_collider != null)
		{
			SourceHeightmap.m_collider.enabled = false;
		}
		ReleasePrevious();
		UnfreezeLooseBodies();
		ResetGrassOverDigs();
		Rescue.EjectBuried(SourceHeightmap.transform.position, _zoneSize);
		VoxelWorld.NotifyNeighbors(SourceHeightmap);
		DistantLod.RefreshAt(SourceHeightmap);
		if (_swapTimer.Active) AllInOnePlugin.Log.Debug?.Write(string.Format("Zone at {0} swapped to voxel: {1} chunk mesh(es), {2} ms meshing spread over {3} frame(s), {4} ms wall time", new object[5]
		{
			SourceHeightmap.transform.position,
			_chunks.Count,
			_meshTicks * 1000 / Stopwatch.Frequency,
			_meshFrames,
			(long)_swapTimer.ElapsedMilliseconds
		}));
	}
}
