using System;
using System.Collections.Generic;
using System.Diagnostics;
using AllInOne.Terrain.Caves.Digging;
using AllInOne.Terrain.Caves.Util;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

internal static partial class VoxelWorld
{
	public static bool SuppressGroundClamp(Vector3 position)
	{
		VoxelZone zone = GetZone(Heightmap.FindHeightmap(position));
		if (zone != null && zone.HasCarvedGeometry)
		{
			return position.y > zone.Origin.y + 1f;
		}
		return false;
	}

	public static bool IsGroundPendingAt(Vector3 position)
	{
		Heightmap heightmap = Heightmap.FindHeightmap(position);
		if (heightmap == null)
		{
			return HasVoxelDataInSector(position);
		}
		VoxelZone zone = GetZone(heightmap);
		if (zone != null && zone.IsActive)
		{
			if (!zone.IsGroundMissingAt(position))
			{
				return IsAwaitingSavedOps(zone, position);
			}
			return true;
		}
		if (!heightmap.GetWorldHeight(position, out var height) || position.y >= height || position.y <= height - 260f)
		{
			return false;
		}
		if (OpCache.TryGetValue(ZoneKey(position), out ZoneOps value) && value.Unreadable)
		{
			return false;
		}
		return HasVoxelDataInSector(position);
	}

	private static bool IsAwaitingSavedOps(VoxelZone zone, Vector3 position)
	{
		if (zone.Operations.Count > 0)
		{
			return false;
		}
		if (!zone.TryVanillaSurfaceHeight(position.x, position.z, out var height) || position.y > height - 0.5f)
		{
			return false;
		}
		if (OpCache.TryGetValue(ZoneKey(position), out ZoneOps value) && (value.Payload != null || value.Unreadable))
		{
			return false;
		}
		return HasVoxelDataInSector(position);
	}

	public static bool TrySampleSolid(Vector3 position, out bool solid)
	{
		solid = false;
		return GetZone(Heightmap.FindHeightmap(position))?.TryGetSolid(position, out solid) ?? false;
	}

	public static bool TryRelocateOutOfSolid(Vector3 position, float probeUp, float headroom, out Vector3 target, bool anyHeight = false)
	{
		target = position;
		VoxelZone activeZoneAt = GetActiveZoneAt(position);
		if (activeZoneAt == null || IsAwaitingSavedOps(activeZoneAt, position))
		{
			return false;
		}
		return activeZoneAt.TryLiftOutOfSolid(position, probeUp, headroom, out target, anyHeight);
	}

	public static bool SuppressTerrainCheck(Vector3 position)
	{
		if (!SuppressGroundClamp(position))
		{
			return IsGroundPendingAt(position);
		}
		return true;
	}

	public static bool TrySurfaceHeight(Vector3 position, out float height)
	{
		VoxelZone zone = GetZone(Heightmap.FindHeightmap(position));
		if (zone != null && zone.TryVanillaSurfaceHeight(position.x, position.z, out height))
		{
			return true;
		}
		return Heightmap.GetHeight(position, out height);
	}

	public static bool IsUndergroundAt(Vector3 position)
	{
		if (!IsCarvedZoneAt(position))
		{
			return false;
		}
		if (TrySurfaceHeight(position, out var height))
		{
			return position.y < height - 1f;
		}
		return false;
	}

	public static bool IsCarvedGroundAt(Vector3 position)
	{
		if (!IsCarvedZoneAt(position))
		{
			return false;
		}
		if (TrySurfaceHeight(position, out var height))
		{
			return position.y < height - 0.35f;
		}
		return false;
	}

	public static bool IsInCaveAt(Vector3 position, float minDepth = 1f)
	{
		if (!IsCarvedZoneAt(position))
		{
			return false;
		}
		if (!TrySurfaceHeight(position, out var height) || position.y > height - Mathf.Max(1f, minDepth))
		{
			return false;
		}
		return Physics.Raycast(position + Vector3.up * 0.5f, Vector3.up, 200f, Layers.Terrain);
	}

	public static string GetInfo(Vector3 position)
	{
		Heightmap heightmap = Heightmap.FindHeightmap(position);
		if (heightmap == null)
		{
			return Loc.T("cave.command.noMap");
		}
		VoxelZone zone = GetZone(heightmap);
		int num = 0;
		int num2 = 0;
		foreach (VoxelZone value in Zones.Values)
		{
			if (value.IsSwapPending)
			{
				num++;
				num2 += value.DirtyChunkCount;
			}
		}
		string text = Loc.T("cave.report.total", Zones.Count, num, num2);
		if (zone != null)
		{
			return Loc.T("cave.report.loaded", new object[6]
			{
				zone.IsSwapPending ? Loc.T("cave.report.queue", zone.DirtyChunkCount) : "",
				zone.Operations.Count,
				zone.NX,
				zone.NY,
				zone.NZ,
				text
			});
		}
		return Loc.T("cave.command.noZone") + " " + text;
	}
}
