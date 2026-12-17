using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

internal static partial class VoxelWorld
{
	// FindHeightmap scans the loaded maps in order, including both sides of
	// a seam. A vertical probe never changes X/Z. Keep the first match only
	// for this synchronous check, never across a dig, physics tick or unload.
	internal readonly struct GroundProbe
	{
		private readonly Vector3 point;
		private readonly Heightmap map;
		private readonly VoxelZone zone;

		internal GroundProbe(Vector3 position)
		{
			point = position;
			map = Heightmap.FindHeightmap(point);
			zone = Zones.Count == 0 ? null : GetZone(map);
		}

		internal bool Pending => IsGroundPending(point, map, zone);
		internal bool SuppressClamp => zone != null && zone.HasCarvedGeometry && point.y > zone.Origin.y + 1f;
		internal bool Carved => zone != null && zone.IsActive && zone.HasCarvedGeometry;

		internal bool Surface(out float height)
		{
			if (zone != null && zone.TryVanillaSurfaceHeight(point.x, point.z, out height)) return true;
			// Respect other mods that change the static terrain height query.
			if (!DirectHeight) return Heightmap.GetHeight(point, out height);
			height = 0f;
			return map != null && map.GetWorldHeight(point, out height);
		}

		internal bool Solid(float above, out bool solid)
		{
			solid = false;
			return zone != null && zone.TryGetSolid(point + Vector3.up * above, out solid);
		}

		internal bool Lift(float above, float headroom, out Vector3 target, bool anyHeight = false)
		{
			target = point;
			return zone != null && zone.IsActive && !IsAwaitingSavedOps(zone, point) &&
				zone.TryLiftOutOfSolid(point, above, headroom, out target, anyHeight);
		}
	}
}
