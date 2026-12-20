using AllInOne.Planting;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

internal static class PlantSurfaceChecks
{
	internal static void Run()
	{
		static void Check(bool ok, string reason)
		{
			if (!ok) throw new InvalidOperationException(reason);
		}
		var crop = new Piece { m_cultivatedGroundOnly = true };
		var bed = new Piece();
		var root = new Vector3(.25f, 20, 1);
		var point = root;
		Physics.Support = 20;
		Check(PlantSurface.Preview(bed, ref point, root) && point.y == root.y, "Native support changed.");
		Physics.Support = 200;
		Check(!PlantSurface.Preview(bed, ref point, root), "Unsupported floating raised bed accepted.");
		var high = new Vector3(root.x, 2500, root.z);
		point = high;
		Check(PlantSurface.Preview(crop, ref point, high) && point.y == 11.25f, "Floating root reused native altitude.");
		var mesh = Heightmap.Map.m_collider;
		point.x = .5f;
		Check(PlantSurface.Preview(crop, ref point, root) && point.y == 11.5f, "Snap ignored slope.");
		mesh.Elevation += 5;
		Check(PlantSurface.Project(crop, ref point) && point.y == 16.5f, "Raised terrain reused preview Y.");
		point.z += .25f;
		point.y = 3500;
		mesh.Elevation -= 8;
		Check(PlantSurface.Project(crop, ref point) && point.y == 8.75f, "Scatter or excavation reused preview Y.");
		foreach (int state in new[] { 1, 2 })
		{
			Heightmap.Map.m_doLateUpdate = state;
			Check(!PlantSurface.Project(crop, ref point) && !PlantSurface.Preview(crop, ref root, root), "Used a pending mesh.");
		}
		Heightmap.Map.m_doLateUpdate = 0;
		mesh.enabled = false;
		Check(!PlantSurface.Project(crop, ref point) && point.y == 8.75f, "Missing terrain accepted as sea level.");
		mesh.enabled = true;
		Physics.Support = 9;
		Check(PlantSurface.Project(bed, ref point) && point.y == 9 && Physics.Mask == 3, "Raised bed sank into terrain.");
		VoxelWorld.Carved = true;
		Check(!PlantSurface.TryTerrain(Heightmap.Map, point, out _), "Cave ignored by terrain lookup.");
		Check(PlantSurface.Project(crop, ref point) && point.y == 9 && Physics.Mask == 1, "Cave floor jumped to surface.");
		Physics.Support = 3;
		Check(!PlantSurface.Project(crop, ref point) && !PlantSurface.Project(bed, ref point), "Moved to a different storey.");
		Console.WriteLine("Plant preview, snapped slopes, terrain edits, delayed collision, scatter and local supports passed.");
	}
}

namespace UnityEngine
{
	internal partial record struct Vector3(float x, float y, float z)
	{
		internal static Vector3 up => new(0, 1, 0);
		internal static Vector3 down => new(0, -1, 0);
		public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
		public static Vector3 operator *(Vector3 a, float b) => new(a.x * b, a.y * b, a.z * b);
	}

	internal static class LayerMask { internal static int GetMask(params string[] layers) => 2; internal static int GetMask(string layer) => layer == "terrain" ? 1 : 0; }
	internal enum QueryTriggerInteraction { Ignore }
	internal record struct Hit(Vector3 point, Vector3 normal, Collider collider);
	internal record struct Ray(Vector3 origin, Vector3 direction);
	internal record struct Bounds(Vector3 max, Vector3 size);
	internal class Collider { internal Transform transform = new(); internal bool attachedRigidbody => false; }
	internal static partial class Physics
	{
		internal static int Mask;
		internal static float Support;
		internal static bool Raycast(Vector3 origin, Vector3 direction, out Hit hit, float distance, int mask, QueryTriggerInteraction _)
		{
			Mask = mask;
			hit = new(new(origin.x, Support, origin.z), Vector3.up, new());
			return direction == Vector3.down && Support <= origin.y && Support >= origin.y - distance;
		}
	}
}

internal partial class Player : Character
{
	internal static readonly Player m_localPlayer = new();
	internal int m_placeRayMask => 3;
}
internal class Piece
{
	internal bool TryGetComponent<T>(out T component) { component = default; return false; }
	internal bool m_cultivatedGroundOnly;
	internal bool m_groundOnly => false;
	internal bool m_groundPiece => false;
	internal bool m_vegetationGroundOnly => false;
}
internal class Plant { internal float m_attachDistance => 0; }
internal class Heightmap
{
	internal static readonly Heightmap Map = new();
	internal bool Cultivated = true;
	internal bool IsCultivated(Vector3 point) => Cultivated;
	internal MeshCollider m_collider = new();
	internal int m_doLateUpdate;
	public static implicit operator bool(Heightmap map) => map != null;
	internal static Heightmap FindHeightmap(Vector3 point) => Map;
}
internal class MeshCollider
{
	internal float Elevation = 10;
	internal bool enabled = true;
	internal Bounds bounds => new(new(32, Elevation + 10, 32), new(64, 20, 64));
	public static implicit operator bool(MeshCollider mesh) => mesh != null;
	internal bool Raycast(Ray ray, out Hit hit, float distance)
	{
		Vector3 p = ray.origin;
		float height = Elevation + p.x + p.z;
		hit = new(new(p.x, height, p.z), Vector3.up, new());
		return ray.direction == Vector3.down && height <= p.y && height >= p.y - distance;
	}
}
namespace AllInOne.Terrain.Caves.Voxels
{
	internal static partial class VoxelWorld
	{
		internal static bool Carved;
		internal record Zone(bool IsActive, bool HasCarvedGeometry);
		internal static Zone GetZone(Heightmap map) => Carved ? new(true, true) : null;
	}
}
