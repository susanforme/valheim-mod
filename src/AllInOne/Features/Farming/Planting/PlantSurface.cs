using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Planting;

internal static class PlantSurface
{
	private static readonly int TerrainMask = LayerMask.GetMask("terrain");

	internal static bool GroundOnly(Piece piece) => piece.m_groundPiece || piece.m_groundOnly ||
		piece.m_cultivatedGroundOnly || piece.m_vegetationGroundOnly;

	internal static bool Preview(Piece piece, ref Vector3 point, Vector3 native)
	{
		if (GroundOnly(piece) || point.x != native.x || point.z != native.z) return Project(piece, ref point);
		// Keep native wall placement and offsets on supported raised beds.
		point.y = native.y;
		if (piece.TryGetComponent<Plant>(out var plant) && plant.m_attachDistance > 0f) return true;
		return Project(piece, ref native);
	}

	internal static bool TryTerrain(Heightmap map, Vector3 point, out float height) =>
		TryTerrain(map, point, out height, out _);

	private static bool TryTerrain(Heightmap map, Vector3 point, out float height, out bool carved)
	{
		height = 0;
		carved = false;
		if (!map || map.m_doLateUpdate != 0) return false;
		carved = VoxelWorld.GetZone(map) is { IsActive: true, HasCarvedGeometry: true };
		if (carved) return false;
		// Raycast only this terrain tile. A ray through all terrain-layer
		// objects can hit an unrelated collider high above the field.
		var mesh = map.m_collider;
		if (!mesh || !mesh.enabled) return false;
		var bounds = mesh.bounds;
		var origin = new Vector3(point.x, bounds.max.y + 1f, point.z);
		if (!mesh.Raycast(new Ray(origin, Vector3.down), out var surface, bounds.size.y + 2f) ||
			!(surface.normal.y > 0f)) return false;
		height = surface.point.y;
		return true;
	}

	internal static bool Project(Piece piece, ref Vector3 point)
	{
		// Poke(1) and Poke(2) can leave the previous collision mesh visible
		// until LateUpdate or CustomLateUpdate.
		var map = Heightmap.FindHeightmap(point);
		if (!map || map.m_doLateUpdate != 0) return false;
		bool ground = GroundOnly(piece);
		if (ground)
		{
			if (TryTerrain(map, point, out float height, out bool carved))
			{
				point.y = height;
				return true;
			}
			if (!carved) return false;
		}

		// In caves and for plants allowed on other surfaces, a ray from the
		// sky would select a roof or project a raised bed onto the soil below.
		var mask = ground ? TerrainMask : Player.m_localPlayer.m_placeRayMask;
		if (!Physics.Raycast(point + Vector3.up * .5f, Vector3.down, out var hit, 1f, mask,
			QueryTriggerInteraction.Ignore) || hit.collider.attachedRigidbody || hit.normal.y <= 0f) return false;
		point.y = hit.point.y;
		return true;
	}
}
