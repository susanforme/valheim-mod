// Adapted from Chistix Dry Pits 1.0.0 (plugin 0.3.0), with permission.
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Terrain.Water;

internal static class DungeonVolumes
{
	private struct Volume
	{
		internal Vector3 Center;
		internal Vector3 Half;

		internal Vector3 Right;
		internal Vector3 Forward;

		internal bool Contains(Vector3 p, float margin)
		{
			Vector3 vector = p - Center;
			if (Mathf.Abs(vector.y) <= Half.y + margin && Mathf.Abs(vector.x * Right.x + vector.z * Right.z) <= Half.x + margin)
			{
				return Mathf.Abs(vector.x * Forward.x + vector.z * Forward.z) <= Half.z + margin;
			}
			return false;
		}

		internal void Extent(out float minX, out float maxX, out float minZ, out float maxZ)
		{
			float num = Mathf.Abs(Right.x) * Half.x + Mathf.Abs(Forward.x) * Half.z;
			float num2 = Mathf.Abs(Right.z) * Half.x + Mathf.Abs(Forward.z) * Half.z;
			minX = Center.x - num;
			maxX = Center.x + num;
			minZ = Center.z - num2;
			maxZ = Center.z + num2;
		}
	}

	private const float SkyInteriors = 3000f;
	private const float WaterBand = 2f;

	private static readonly Dictionary<GameObject, List<Volume>> owners = new Dictionary<GameObject, List<Volume>>();

	private static readonly List<Volume> all = new();

	private static readonly Dictionary<long, List<int>> buckets = new Dictionary<long, List<int>>();

	internal static readonly HashSet<long> WaterZones = new();
	internal static bool Active;

	internal static int Count => all.Count;

	internal static void Clear()
	{
		pending = false;
		owners.Clear();
		all.Clear();
		buckets.Clear();
		WaterZones.Clear();
	}

	private static int Zone(float v)
	{
		return Mathf.FloorToInt((v + 32f) / 64f);
	}

	internal static bool Contains(Vector3 p, float margin)
	{
		if (all.Count == 0 || !buckets.TryGetValue(FloodGrid.Key(Zone(p.x), Zone(p.z)), out var value))
		{
			return false;
		}
		foreach (int item in value)
		{
			if (all[item].Contains(p, margin))
			{
				return true;
			}
		}
		return false;
	}

	internal static void FromGenerator(DungeonGenerator generator)
	{
		if (generator.transform.position.y > SkyInteriors)
		{
			return;
		}
		List<Volume> list = new();
		Room[] componentsInChildren = generator.GetComponentsInChildren<Room>(includeInactive: true);
		foreach (Room room in componentsInChildren)
		{
			if (room.m_size.x != 0 && room.m_size.z != 0)
			{
				list.Add(Box(room.transform.position, new Vector3(room.m_size.x, room.m_size.y, room.m_size.z) * 0.5f, room.transform.forward));
			}
		}
		Register(generator.gameObject, list);
	}

	internal static void FromLocation(Location location)
	{
		if (!location.m_hasInterior)
		{
			return;
		}
		Transform transform = ((location.m_interiorTransform != null) ? location.m_interiorTransform : location.transform.Find("Interior"));
		if (transform == null || transform.position.y > SkyInteriors || transform.GetComponentInChildren<DungeonGenerator>(includeInactive: true) != null)
		{
			return;
		}
		List<Volume> volumes = new();
		Matrix4x4 worldToLocalMatrix = transform.worldToLocalMatrix;
		foreach (Transform item in transform)
		{
			if (!item.gameObject.activeInHierarchy || item.GetComponent<Teleport>() != null)
			{
				continue;
			}
			bool found = false;
			Vector3 min = Vector3.positiveInfinity;
			Vector3 max = Vector3.negativeInfinity;
			MeshFilter[] componentsInChildren = item.GetComponentsInChildren<MeshFilter>();
			foreach (MeshFilter meshFilter in componentsInChildren)
			{
				Mesh sharedMesh = meshFilter.sharedMesh;
				MeshRenderer component = meshFilter.GetComponent<MeshRenderer>();
				if (!(sharedMesh == null) && !(component == null) && component.enabled)
				{
					Matrix4x4 toInterior = worldToLocalMatrix * meshFilter.transform.localToWorldMatrix;
					Bounds bounds = sharedMesh.bounds;
					for (int j = 0; j < 8; j++)
					{
						Vector3 corner = toInterior.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents, new Vector3(((j & 1) == 0) ? (-1f) : 1f, ((j & 2) == 0) ? (-1f) : 1f, ((j & 4) == 0) ? (-1f) : 1f)));
						min = Vector3.Min(min, corner);
						max = Vector3.Max(max, corner);
					}
					found = true;
				}
			}
			if (found)
			{
				volumes.Add(Box(transform.TransformPoint((min + max) * 0.5f), (max - min) * 0.5f, transform.forward));
			}
		}
		Register(location.gameObject, volumes);
	}

	private static Volume Box(Vector3 center, Vector3 half, Vector3 forward)
	{
		forward.y = 0f;
		forward = ((forward.sqrMagnitude < 1E-06f) ? Vector3.forward : forward.normalized);
		return new Volume
		{
			Center = center,
			Half = half,
			Forward = forward,
			Right = new Vector3(forward.z, 0f, 0f - forward.x)
		};
	}

	private static void Register(GameObject owner, List<Volume> list)
	{
		if (list.Count == 0)
		{
			Remove(owner);
			return;
		}
		owners[owner] = list;
		pending = true;
	}

	internal static void Remove(GameObject owner)
	{
		if (owners.Remove(owner))
		{
			pending = true;
		}
	}

	// Multiple room placements can happen in a single frame. Reindex once before queries.
	private static bool pending;

	internal static void Refresh()
	{
		if (!pending) return;
		pending = false;
		all.Clear();
		buckets.Clear();
		WaterZones.Clear();
		float sea = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_waterLevel : 30f);
		foreach (List<Volume> volumes in owners.Values)
		{
			foreach (Volume item in volumes)
			{
				int count = all.Count;
				all.Add(item);
				item.Extent(out var minX, out var maxX, out var minZ, out var maxZ);
				bool intersectsSea = item.Center.y - item.Half.y < sea + WaterBand && item.Center.y + item.Half.y > sea - WaterBand;
				for (int i = Zone(minX - 0.5f); i <= Zone(maxX + 0.5f); i++)
				{
					for (int j = Zone(minZ - 0.5f); j <= Zone(maxZ + 0.5f); j++)
					{
						long key = FloodGrid.Key(i, j);
						if (!buckets.TryGetValue(key, out var entries))
						{
							buckets.Add(key, entries = new List<int>());
						}
						entries.Add(count);
						if (intersectsSea)
						{
							WaterZones.Add(key);
						}
					}
				}
			}
		}
		WaterSystem.DungeonsChanged();
	}
}
