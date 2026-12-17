using AllInOne.Terrain.Caves.Util;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

internal static partial class VoxelWorld
{
	internal static bool DirectHeight;

	public static bool IsGroundPendingAt(Vector3 position) => new GroundProbe(position).Pending;

	private static bool IsGroundPending(Vector3 position, Heightmap heightmap, VoxelZone zone)
	{
		if (heightmap == null)
		{
			return HasVoxelDataInSector(position);
		}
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

	public static bool TryRelocateOutOfSolid(Vector3 position, float probeUp, float headroom, out Vector3 target)
	{
		target = position;
		return Zones.Count != 0 && new GroundProbe(position).Lift(probeUp, headroom, out target);
	}

	public static bool SuppressTerrainCheck(Vector3 position)
	{
		var probe = new GroundProbe(position);
		return probe.SuppressClamp || probe.Pending;
	}

	private static bool CarvedSurface(Vector3 position, out float height)
	{
		height = 0f;
		if (Zones.Count == 0) return false;
		var probe = new GroundProbe(position);
		return probe.Carved && probe.Surface(out height);
	}

	public static bool IsUndergroundAt(Vector3 position) =>
		CarvedSurface(position, out var height) && position.y < height - 1f;

	public static bool IsCarvedGroundAt(Vector3 position) =>
		CarvedSurface(position, out var height) && position.y < height - 0.35f;

	public static bool IsInCaveAt(Vector3 position, float minDepth = 1f)
	{
		if (!CarvedSurface(position, out var height) || position.y > height - Mathf.Max(1f, minDepth))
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
