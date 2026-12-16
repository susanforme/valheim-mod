using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllInOne.Terrain.Caves.Voxels;

internal partial class VoxelZone
{
	public void MeshOpNow(CarveOp operation)
	{
		if (_heights == null || Root == null || _swapPending || !ComputeOpBounds(operation, 0, NX - 1, 0, NZ - 1, ownedOnly: false, out var minX, out var minY, out var minZ, out var maxX, out var maxY, out var maxZ))
		{
			return;
		}
		_opChunks.Clear();
		MarkSampleRange(_opChunks, minX, minY, minZ, maxX, maxY, maxZ);
		foreach (Vector3Int opChunk in _opChunks)
		{
			BuildChunkMesh(opChunk);
			_dirty.Remove(opChunk);
		}
	}

	internal void MarkReplayDirty(List<CarveOp> operations)
	{
		if (_heights == null || Root == null) return;
		// Reject distant carves before doing any Y bounds or chunk bookkeeping.
		// Growing the grid already accounts for every carve in the neighbor.
		bool notified = false;
		foreach (var op in operations)
		{
			if (!ReachesGridColumns(op)) continue;
			if (!notified)
			{
				TerrainDomain.SurfaceChanged(SourceHeightmap);
				notified = true;
			}
			if (OpFloorY(op) < Origin.y + 2f && IsHighSideCarve(op))
			{
				ForceRebuild();
				return;
			}
			if (!ComputeOpBounds(op, 0, NX - 1, 0, NZ - 1, false, out int x, out int y, out int z, out int X, out int Y, out int Z)) continue;
			MarkSampleRange(_carvedChunks, x, y, z, X, Y, Z);
			MarkSampleRange(_dirty, x, y, z, X, Y, Z);
		}
	}

	public void MarkOpDirty(CarveOp operation)
	{
		if (ReachesGridColumns(operation)) TerrainDomain.SurfaceChanged(SourceHeightmap);
		if (_heights != null && !(Root == null))
		{
			int minX;
			int minY;
			int minZ;
			int maxX;
			int maxY;
			int maxZ;
			if (OpFloorY(operation) < Origin.y + 2f && ReachesGridColumns(operation) && IsHighSideCarve(operation))
			{
				ForceRebuild();
			}
			else if (ComputeOpBounds(operation, 0, NX - 1, 0, NZ - 1, ownedOnly: false, out minX, out minY, out minZ, out maxX, out maxY, out maxZ))
			{
				MarkSampleRange(_carvedChunks, minX, minY, minZ, maxX, maxY, maxZ);
				MarkSampleRange(_dirty, minX, minY, minZ, maxX, maxY, maxZ);
			}
		}
	}
}
