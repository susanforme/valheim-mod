using System.Collections.Generic;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Diagnostics;

internal static class SeamDiagnostics
{
	public readonly struct Hole(Vector3 start, Vector3 end, int uses, int zoneMask)
	{
		public readonly Vector3 Start = start;

		public readonly Vector3 End = end;

		public readonly int Uses = uses;

		public readonly int ZoneMask = zoneMask;

		public Vector3 Midpoint => (Start + End) * 0.5f;
	}

	private sealed class Welder
	{
		private readonly Dictionary<Vector3Int, List<int>> _cells = new Dictionary<Vector3Int, List<int>>();

		private readonly List<Vector3> _points = new List<Vector3>();

		public int Weld(Vector3 point)
		{
			Vector3Int key = Cell(point);
			for (int i = -1; i <= 1; i++)
			{
				for (int j = -1; j <= 1; j++)
				{
					for (int k = -1; k <= 1; k++)
					{
						if (!_cells.TryGetValue(new Vector3Int(key.x + k, key.y + j, key.z + i), out List<int> value))
						{
							continue;
						}
						foreach (int item in value)
						{
							if ((_points[item] - point).sqrMagnitude <= WeldTolerance * WeldTolerance)
							{
								return item;
							}
						}
					}
				}
			}
			int count = _points.Count;
			_points.Add(point);
			if (!_cells.TryGetValue(key, out List<int> value2))
			{
				value2 = new List<int>();
				_cells[key] = value2;
			}
			value2.Add(count);
			return count;
		}

		public Vector3 Position(int pointId)
		{
			return _points[pointId];
		}

		private static Vector3Int Cell(Vector3 point)
		{
			return new Vector3Int(Mathf.FloorToInt(point.x / WeldTolerance), Mathf.FloorToInt(point.y / WeldTolerance), Mathf.FloorToInt(point.z / WeldTolerance));
		}
	}

	public static float WeldTolerance = 0.001f;

	public static readonly List<Vector3> Zones = new List<Vector3>();

	private const float IncludeMargin = 8f;

	public static List<Hole> Analyze(Vector3 center, float radius, out int zoneCount, out int edgeCount)
	{
		zoneCount = 0;
		edgeCount = 0;
		List<Hole> list = new List<Hole>();
		Welder welder = new Welder();
		Dictionary<long, int> dictionary = new Dictionary<long, int>();
		Dictionary<long, int> dictionary2 = new Dictionary<long, int>();
		List<Vector3> list2 = new List<Vector3>();
		List<int> list3 = new List<int>();
		Dictionary<int, int> dictionary3 = new Dictionary<int, int>();
		Zones.Clear();
		float num = radius + 8f;
		float num2 = num * num;
		Bounds bounds = new Bounds(center, new Vector3(num * 2f, 20000f, num * 2f));
		float num3 = num + 64f;
		foreach (KeyValuePair<Heightmap, VoxelZone> zone in VoxelWorld.Zones)
		{
			Heightmap key = zone.Key;
			if (key == null || Utils.DistanceXZ(key.transform.position, center) > num3)
			{
				continue;
			}
			zoneCount++;
			int zoneBit = ((Zones.Count < 31) ? (1 << Zones.Count) : 0);
			Zones.Add(key.transform.position);
			Transform transform = key.transform;
			foreach (Mesh item in zone.Value.DebugChunkMeshes())
			{
				Bounds bounds2 = item.bounds;
				bounds2.center += transform.position;
				if (!bounds2.Intersects(bounds))
				{
					continue;
				}
				list2.Clear();
				list3.Clear();
				dictionary3.Clear();
				item.GetVertices(list2);
				item.GetTriangles(list3, 0);
				for (int i = 0; i + 2 < list3.Count; i += 3)
				{
					int num4 = list3[i];
					int num5 = list3[i + 1];
					int num6 = list3[i + 2];
					Vector3 vector = transform.TransformPoint(list2[num4]);
					Vector3 vector2 = transform.TransformPoint(list2[num5]);
					Vector3 vector3 = transform.TransformPoint(list2[num6]);
					Vector3 vector4 = (vector + vector2 + vector3) * (1f / 3f);
					float num7 = vector4.x - center.x;
					float num8 = vector4.z - center.z;
					if (!(num7 * num7 + num8 * num8 > num2))
					{
						int num9 = WeldCached(welder, dictionary3, num4, vector);
						int num10 = WeldCached(welder, dictionary3, num5, vector2);
						int num11 = WeldCached(welder, dictionary3, num6, vector3);
						Bump(dictionary, dictionary2, num9, num10, zoneBit);
						Bump(dictionary, dictionary2, num10, num11, zoneBit);
						Bump(dictionary, dictionary2, num11, num9, zoneBit);
					}
				}
			}
		}
		edgeCount = dictionary.Count;
		float num12 = radius * radius;
		foreach (KeyValuePair<long, int> item2 in dictionary)
		{
			if (item2.Value != 2)
			{
				int pointId = (int)(item2.Key >> 32);
				int pointId2 = (int)(item2.Key & 0xFFFFFFFFu);
				Vector3 vector5 = welder.Position(pointId);
				Vector3 vector6 = welder.Position(pointId2);
				if (!(((vector5 + vector6) * 0.5f - center).sqrMagnitude > num12))
				{
					list.Add(new Hole(vector5, vector6, item2.Value, dictionary2.TryGetValue(item2.Key, out var value) ? value : 0));
				}
			}
		}
		list.Sort((Hole firstHole, Hole secondHole) => (firstHole.Midpoint - center).sqrMagnitude.CompareTo((secondHole.Midpoint - center).sqrMagnitude));
		return list;
	}

	private static int WeldCached(Welder welder, Dictionary<int, int> cache, int localIndex, Vector3 world)
	{
		if (cache.TryGetValue(localIndex, out var value))
		{
			return value;
		}
		return cache[localIndex] = welder.Weld(world);
	}

	private static void Bump(Dictionary<long, int> edges, Dictionary<long, int> zones, int firstEndpoint, int secondEndpoint, int zoneBit)
	{
		long key = ((firstEndpoint < secondEndpoint) ? (((long)firstEndpoint << 32) | (uint)secondEndpoint) : (((long)secondEndpoint << 32) | (uint)firstEndpoint));
		edges[key] = ((!edges.TryGetValue(key, out var value)) ? 1 : (value + 1));
		zones[key] = (zones.TryGetValue(key, out var value2) ? (value2 | zoneBit) : zoneBit);
	}
}
