using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllInOne.Terrain.Caves.Voxels;

internal partial class VoxelZone
{
	public bool Build(Heightmap heightmap, List<CarveOp>? initial = null)
	{
		if (heightmap == null || heightmap.m_heights == null || heightmap.m_heights.Count == 0)
		{
			return false;
		}
		SourceHeightmap = heightmap;
		if (initial != null) ReplaceOperations(initial);
		if (!BuildData())
		{
			return false;
		}
		CreateHiddenRoot();
		ReplayDensity();
		MarkNeighborCarves(allowGrow: false);
		_meshed.Clear();
		MarkAllDirty();
		BeginSwap();
		FreezeLooseBodies();
		return true;
	}

	public void RefreshNeighborFlags()
	{
		Vector3 position = SourceHeightmap.transform.position;
		for (int i = -1; i <= 1; i++)
		{
			for (int j = -1; j <= 1; j++)
			{
				_neighbors[(i + 1) * 3 + (j + 1)] = ((j == 0 && i == 0) ? null : VoxelWorld.GetZone(Heightmap.FindHeightmap(position + new Vector3((float)j * _zoneSize, 0f, (float)i * _zoneSize))));
			}
		}
	}

	public void OnNeighborChanged()
	{
		bool hasNeighborPX = HasNeighborPX;
		bool hasNeighborNX = HasNeighborNX;
		bool hasNeighborPZ = HasNeighborPZ;
		bool hasNeighborNZ = HasNeighborNZ;
		RefreshNeighborFlags();
		RefreshGhostRing();
		TerrainDomain.SurfaceChanged(SourceHeightmap);
		MarkEdgeChunks(hasNeighborPX != HasNeighborPX, hasNeighborNX != HasNeighborNX, hasNeighborPZ != HasNeighborPZ, hasNeighborNZ != HasNeighborNZ);
	}

	public void MarkNeighborCarves(bool allowGrow = true)
	{
		if (_heights == null)
		{
			return;
		}
		bool flag = false;
		for (int i = 0; i < _neighbors.Length; i++)
		{
			VoxelZone voxelZone = _neighbors[i];
			if (voxelZone == null)
			{
				continue;
			}
			bool flag2 = ((i == 5 || (uint)(i - 7) <= 1u) ? true : false);
			bool flag3 = flag2;
			foreach (CarveOp operation in voxelZone.Operations)
			{
				if (!ReachesGridColumns(operation))
				{
					continue;
				}
				flag |= flag3 && OpFloorY(operation) < Origin.y + 2f;
				if (!ComputeOpBounds(operation, 0, NX - 1, 0, NZ - 1, ownedOnly: false, out var minX, out var minY, out var minZ, out var maxX, out var maxY, out var maxZ))
				{
					continue;
				}
				_opChunks.Clear();
				MarkSampleRange(_opChunks, minX, minY, minZ, maxX, maxY, maxZ);
				foreach (Vector3Int opChunk in _opChunks)
				{
					if (_carvedChunks.Add(opChunk))
					{
						_dirty.Add(opChunk);
					}
				}
			}
		}
		if (flag & allowGrow)
		{
			ForceRebuild();
		}
	}

	private bool IsHighSideCarve(CarveOp operation)
	{
		int[] highSide = HighSide;
		foreach (int num in highSide)
		{
			VoxelZone voxelZone = _neighbors[num];
			if (voxelZone != null && voxelZone.AppliedKeys.Contains(operation.DedupKey))
			{
				return true;
			}
		}
		return false;
	}

	private bool BuildData()
	{
		using var trace = FrameTrace.Measure(Phase.CaveGrid);
		int num = SourceHeightmap.m_width + 1;
		HorizontalSpacing = SourceHeightmap.m_scale;
		NX = (NZ = num + 2);
		_ownedMaximumX = NX - 3;
		_ownedMaximumZ = NZ - 3;
		_zoneStride = SourceHeightmap.m_width;
		_zoneSize = (float)SourceHeightmap.m_width * HorizontalSpacing;
		Vector3 position = SourceHeightmap.transform.position;
		_zoneMinimumX = position.x - _zoneSize * 0.5f;
		_zoneMinimumZ = position.z - _zoneSize * 0.5f;
		RefreshNeighborFlags();
		if (_heights?.Length != NX * NZ) _heights = new float[NX * NZ];
		float num2 = float.MaxValue;
		float num3 = float.MinValue;
		for (int i = 0; i < NZ; i++)
		{
			for (int j = 0; j < NX; j++)
			{
				float num4 = SampleWorldHeight(j, i, num, position);
				_heights[i * NX + j] = num4;
				if (num4 < num2)
				{
					num2 = num4;
				}
				if (num4 > num3)
				{
					num3 = num4;
				}
			}
		}
		float num5 = num2 - 32f;
		foreach (CarveOp operation in Operations)
		{
			float num6 = OpFloorY(operation);
			if (num6 < float.MaxValue)
			{
				num5 = Mathf.Min(num5, num6 - 32f);
			}
		}
		int[] highSide = HighSide;
		foreach (int num7 in highSide)
		{
			VoxelZone voxelZone = _neighbors[num7];
			if (voxelZone == null)
			{
				continue;
			}
			foreach (CarveOp operation2 in voxelZone.Operations)
			{
				float num8 = OpFloorY(operation2);
				if (num8 < float.MaxValue && ReachesGridColumns(operation2))
				{
					num5 = Mathf.Min(num5, num8 - 32f);
				}
			}
		}
		if (Root != null)
		{
			num5 = Mathf.Min(num5, Origin.y);
		}
		float num9 = Mathf.Floor(num5);
		float num10 = Mathf.Ceil(num3) + 6f;
		NY = Mathf.CeilToInt((num10 - num9) / 1f) + 1;
		Origin = new Vector3(_zoneMinimumX - HorizontalSpacing, num9, _zoneMinimumZ - HorizontalSpacing);
		// Replaying a grid at the same dimensions overwrites every sample.
		// Reuse its large allocation, but leave pristine zones sparse.
		var previous = Density;
		Density = null;
		if (Operations.Count > 0 && previous?.Length == NX * NY * NZ) EnsureDensity(previous);
		_surfaceColumns.Clear();
		if (_changes == null || _changes.Length != NX * NZ) _changes = new bool[NX * NZ];
		else Array.Clear(_changes, 0, _changes.Length);
		TerrainDomain.SurfaceChanged(SourceHeightmap);
		_material = SourceHeightmap.m_materialInstance;
		MeshRenderer meshRenderer = SourceHeightmap.m_meshRenderer;
		if (meshRenderer != null)
		{
			_shadowMode = meshRenderer.shadowCastingMode;
			_receiveShadows = meshRenderer.receiveShadows;
			_lightProbes = meshRenderer.lightProbeUsage;
			_reflectionProbes = meshRenderer.reflectionProbeUsage;
		}
		CaptureRendererProperties();
		_needTangents = SourceHeightmap.m_renderMesh != null && SourceHeightmap.m_renderMesh.HasVertexAttribute(VertexAttribute.Tangent);
		int num11 = SourceHeightmap.m_width + 1;
		_vanillaTangents.Clear();
		if (_needTangents && SourceHeightmap.m_renderMesh.vertexCount == num11 * num11)
			SourceHeightmap.m_renderMesh.GetTangents(_vanillaTangents);
		_needTangents = _vanillaTangents.Count == num11 * num11;
		_layer = SourceHeightmap.gameObject.layer;
		_chunksX = Mathf.CeilToInt((float)(NX - 1) / 16f);
		_chunksY = Mathf.CeilToInt((float)(NY - 1) / 16f);
		_chunksZ = Mathf.CeilToInt((float)(NZ - 1) / 16f);
		_heightsChecksum = ComputeHeightsChecksum();
		if (_columnMinHeight?.Length != _chunksX * _chunksZ)
		{
			_columnMinHeight = new float[_chunksX * _chunksZ];
			_columnMaxHeight = new float[_chunksX * _chunksZ];
		}
		UpdateColumnRanges(0, _chunksX - 1, 0, _chunksZ - 1);
		RefreshPaintColors();
		_paintChanged = false;
		SurfaceIsModified = ComputeSurfaceIsModified();
		return true;
	}

	private bool ComputeSurfaceIsModified()
	{
		List<float> heights = SourceHeightmap.m_heights;
		List<float> list = SourceHeightmap.m_buildData?.m_baseHeights;
		if (list == null || list.Count != heights.Count)
		{
			return true;
		}
		for (int i = 0; i < heights.Count; i++)
		{
			if (!Mathf.Approximately(heights[i], list[i]))
			{
				return true;
			}
		}
		return false;
	}

	private void RefreshPaintColors()
	{
		Mesh renderMesh = SourceHeightmap.m_renderMesh;
		int num = SourceHeightmap.m_width + 1;
		_vanillaNormals.Clear();
		if (renderMesh == null || renderMesh.vertexCount != num * num)
		{
			_paintChanged |= _paintColors != null;
			_paintColors = null;
			return;
		}
		renderMesh.GetNormals(_vanillaNormals);
		if (_vanillaNormals.Count != num * num)
		{
			_vanillaNormals.Clear();
		}
		_paintColorsScratch.Clear();
		renderMesh.GetColors(_paintColorsScratch);
		if (_paintColorsScratch.Count != num * num)
		{
			_paintChanged |= _paintColors != null;
			_paintColors = null;
			return;
		}
		if (_paintColors?.Length != _paintColorsScratch.Count)
		{
			_paintChanged = true;
			_paintColors = new Color32[_paintColorsScratch.Count];
		}
		for (int i = 0; i < _paintColorsScratch.Count; ++i)
		{
			var before = _paintColors[i];
			var after = _paintColorsScratch[i];
			if (before.r == after.r && before.g == after.g && before.b == after.b && before.a == after.a) continue;
			_paintChanged = true;
			_paintColors[i] = after;
		}
	}

	public void OnVanillaRenderMeshRebuilt()
	{
		_renderMeshRebuilt = true;
		if (_heights != null)
		{
			bool flag = _paintColors != null;
			RefreshPaintColors();
			if (!((_paintColors == null) | flag) && !(Root == null) && !_swapPending)
			{
				ForceRemeshAll();
			}
		}
	}

	private float SampleWorldHeight(int gridX, int gridZ, int vertexWidth, Vector3 heightmapPosition)
	{
		int num = gridX - 1;
		int num2 = gridZ - 1;
		if (num >= 0 && num < vertexWidth && num2 >= 0 && num2 < vertexWidth)
		{
			return SourceHeightmap.m_heights[num2 * vertexWidth + num] + heightmapPosition.y;
		}
		if (Heightmap.GetHeight(new Vector3(_zoneMinimumX + (float)num * HorizontalSpacing, 0f, _zoneMinimumZ + (float)num2 * HorizontalSpacing), out var height))
		{
			return height;
		}
		return SourceHeightmap.m_heights[Mathf.Clamp(num2, 0, vertexWidth - 1) * vertexWidth + Mathf.Clamp(num, 0, vertexWidth - 1)] + heightmapPosition.y;
	}

	private void UpdateColumnRanges(int minimumChunkX, int maximumChunkX, int minimumChunkZ, int maximumChunkZ)
	{
		for (int i = minimumChunkX; i <= maximumChunkX; i++)
		{
			for (int j = minimumChunkZ; j <= maximumChunkZ; j++)
			{
				int num = Mathf.Max(0, i * 16 - 1);
				int num2 = Mathf.Min(NX - 1, (i + 1) * 16 + 1);
				int num3 = Mathf.Max(0, j * 16 - 1);
				int num4 = Mathf.Min(NZ - 1, (j + 1) * 16 + 1);
				float num5 = float.MaxValue;
				float num6 = float.MinValue;
				for (int k = num3; k <= num4; k++)
				{
					for (int l = num; l <= num2; l++)
					{
						float num7 = _heights[k * NX + l];
						if (num7 < num5)
						{
							num5 = num7;
						}
						if (num7 > num6)
						{
							num6 = num7;
						}
					}
				}
				_columnMinHeight[i * _chunksZ + j] = num5;
				_columnMaxHeight[i * _chunksZ + j] = num6;
			}
		}
	}

	private int ComputeHeightsChecksum()
	{
		int num = 17;
		List<float> heights = SourceHeightmap.m_heights;
		for (int i = 0; i < heights.Count; i++)
		{
			num = num * 31 + heights[i].GetHashCode();
		}
		return num;
	}

	public bool Rebuild()
	{
		if (SourceHeightmap == null || SourceHeightmap.m_heights == null || SourceHeightmap.m_heights.Count == 0)
		{
			return false;
		}
		bool renderMeshRebuilt = _renderMeshRebuilt;
		_renderMeshRebuilt = false;
		int num = ComputeHeightsChecksum();
		if (num == _heightsChecksum)
		{
			if (!renderMeshRebuilt)
			{
				return false;
			}
			RefreshPaintColors();
			bool paintChanged = _paintChanged;
			_paintChanged = false;
			if (paintChanged && !_swapPending && Root != null)
			{
				ForceRemeshAll();
			}
			return false;
		}
		TerrainDomain.SurfaceChanged(SourceHeightmap);
		VoxelWorld.DirtyNeighborRims(SourceHeightmap);
		if (!_swapPending && Root != null && TryIncrementalHeightsUpdate())
		{
			_heightsChecksum = num;
			return true;
		}
		ForceRebuild();
		return true;
	}

	private void ForceRebuild(bool remeshNow = true)
	{
		_dirty.Clear();
		_carvedChunks.Clear();
		bool writesLowX = (WritesLowZ = false);
		WritesLowX = writesLowX;
		if (!BuildData())
		{
			return;
		}
		ReplayDensity();
		MarkNeighborCarves(allowGrow: false);
		DropChunksOutsideGrid();
		MarkAllDirty();
		if (!_swapPending && remeshNow)
		{
			RemeshNow();
			Rescue.EjectBuried(SourceHeightmap.transform.position, _zoneSize);
		}
	}

	private void ReplayDensity()
	{
		if (Operations.Count == 0) return;
		using var trace = FrameTrace.Measure(Phase.CaveCarve);
		bool threaded = ReplayStripes();
		if (!threaded)
			foreach (var op in Operations) CarveDensity(op, markDirty: false);
		if (PerformanceMetrics.Enabled) StreamingStats.Replay(Operations.Count, threaded);
	}

	private void ReplaceOperations(List<CarveOp> operations)
	{
		Operations.Clear();
		AppliedKeys.Clear();
		foreach (CarveOp operation in operations)
		{
			if (AppliedKeys.Add(operation.DedupKey))
			{
				Operations.Add(operation);
			}
		}
	}

	public void ResetOps(List<CarveOp> operations, bool stage = false)
	{
		ReplaceOperations(operations);
		float y = Origin.y;
		ForceRebuild(remeshNow: false);
		if (Origin.y != y && Root != null && !_swapPending)
		{
			// A deeper origin changes every vertical chunk key. Keep the
			// complete old collider set live until its replacement is ready.
			if (stage && _baking.Count == 0 && _chunks.Count != 0)
			{
				StageReplacement();
				return;
			}
			RemeshNow();
		}
		Rescue.EjectBuried(SourceHeightmap.transform.position, _zoneSize);
	}

	private bool TryIncrementalHeightsUpdate()
	{
		int vertexWidth = SourceHeightmap.m_width + 1;
		Vector3 position = SourceHeightmap.transform.position;
		int num = int.MaxValue;
		int num2 = int.MinValue;
		int num3 = int.MaxValue;
		int num4 = int.MinValue;
		float num5 = Origin.y + (float)(NY - 1) * 1f;
		float num6 = Origin.y + 3f;
		float num7 = float.MinValue;
		for (int i = 0; i < NZ; i++)
		{
			for (int j = 0; j < NX; j++)
			{
				float num8 = SampleWorldHeight(j, i, vertexWidth, position);
				int num9 = i * NX + j;
				if (!Mathf.Approximately(num8, _heights[num9]))
				{
					if (num8 + 6f > num5 || num8 < num6)
					{
						return false;
					}
					_heights[num9] = num8;
					if (num8 > num7)
					{
						num7 = num8;
					}
					if (j < num)
					{
						num = j;
					}
					if (j > num2)
					{
						num2 = j;
					}
					if (i < num3)
					{
						num3 = i;
					}
					if (i > num4)
					{
						num4 = i;
					}
				}
			}
		}
		if (num2 < num)
		{
			return true;
		}
		SurfaceIsModified = true;
		if (Density != null)
		{
			for (int k = 0; k < NY; k++)
			{
				float num10 = Origin.y + (float)k * 1f;
				for (int l = num3; l <= num4; l++)
				{
					int num11 = (k * NZ + l) * NX;
					int num12 = l * NX;
					for (int m = num; m <= num2; m++)
					{
						Density[num11 + m] = Mathf.Clamp(_heights[num12 + m] - num10, -8f, 8f);
					}
				}
			}
		}
		foreach (CarveOp operation in Operations)
		{
			ApplyOpDensity(operation, num, num2, num3, num4, dryRun: false);
		}
		UpdateColumnRanges(Mathf.Max(0, (num - 2) / 16), Mathf.Min(_chunksX - 1, (num2 + 2) / 16), Mathf.Max(0, (num3 - 2) / 16), Mathf.Min(_chunksZ - 1, (num4 + 2) / 16));
		MarkSampleRange(_dirty, num, 0, num3, num2, NY - 1, num4);
		Vector3 point = new Vector3(Origin.x + (float)(num + num2) * 0.5f * HorizontalSpacing, num7, Origin.z + (float)(num3 + num4) * 0.5f * HorizontalSpacing);
		float num13 = (float)(num2 - num) * HorizontalSpacing;
		float num14 = (float)(num4 - num3) * HorizontalSpacing;
		Rescue.EjectBuried(point, 0.5f * Mathf.Sqrt(num13 * num13 + num14 * num14) + 1f);
		return true;
	}

	private void RefreshGhostRing()
	{
		if (_heights == null || SourceHeightmap == null || SourceHeightmap.m_heights == null)
		{
			return;
		}
		int vertexWidth = SourceHeightmap.m_width + 1;
		Vector3 position = SourceHeightmap.transform.position;
		bool flag = false;
		for (int i = 0; i < NZ; i++)
		{
			for (int j = 0; j < NX; j++)
			{
				if (j >= 1 && j <= _ownedMaximumX && i >= 1 && i <= _ownedMaximumZ)
				{
					continue;
				}
				float num = SampleWorldHeight(j, i, vertexWidth, position);
				int num2 = i * NX + j;
				if (Mathf.Approximately(num, _heights[num2]))
				{
					continue;
				}
				_heights[num2] = num;
				flag = true;
				if (Density != null)
				{
					for (int k = 0; k < NY; k++)
					{
						Density[(k * NZ + i) * NX + j] = SurfaceDensity(num, k);
					}
				}
			}
		}
		if (flag)
		{
			UpdateColumnRanges(0, _chunksX - 1, 0, _chunksZ - 1);
			MarkRimDirty();
		}
	}
}
