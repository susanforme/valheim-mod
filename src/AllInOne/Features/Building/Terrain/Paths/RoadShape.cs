using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal sealed class RoadShape : ITerrainPath
{
	private const float Step = 1f;

	private const float CellSize = 8f;

	public readonly List<Vector3> Points = new List<Vector3>();

	public readonly float HalfWidth;

	public readonly float Shoulder;

	public readonly bool Closed;

	private readonly Dictionary<long, List<int>> cells = new Dictionary<long, List<int>>();

	private readonly float minX;

	private readonly float maxX;

	private readonly float minZ;

	private readonly float maxZ;

	public float Length { get; }

	public float SlopeDegrees { get; }

	public float Width => HalfWidth * 2f;

	private float Reach => HalfWidth + Mathf.Max(Shoulder, 1f);

	public float EstimatedArea => (Length + 2f * Reach) * (2f * Reach);

	public Vector3 Centre
	{
		get
		{
			Vector3 vector = ((Points.Count > 0) ? Points[Points.Count / 2] : Vector3.zero);
			return new Vector3((minX + maxX) * 0.5f, vector.y, (minZ + maxZ) * 0.5f);
		}
	}

	public float Radius => Mathf.Sqrt((maxX - minX) * (maxX - minX) + (maxZ - minZ) * (maxZ - minZ)) * 0.5f;

	public RoadShape(IList<Vector3> waypoints, float halfWidth, float shoulder, bool closed = false)
	{
		HalfWidth = Mathf.Max(0f, halfWidth);
		Shoulder = Mathf.Max(0f, shoulder);
		Closed = closed && waypoints.Count >= 3;
		float a = 0f;
		int num = (Closed ? waypoints.Count : (waypoints.Count - 1));
		for (int i = 0; i < num; i++)
		{
			float num2 = AddSpan(waypoints, i);
			float y = Mathf.Abs(waypoints[(i + 1) % waypoints.Count].y - waypoints[i].y);
			if (num2 > 0.0001f)
			{
				a = Mathf.Max(a, Mathf.Atan2(y, num2) * 57.29578f);
			}
			Length += num2;
		}
		if (waypoints.Count == 1)
		{
			Points.Add(waypoints[0]);
		}
		SlopeDegrees = a;
		minX = (minZ = float.MaxValue);
		maxX = (maxZ = float.MinValue);
		foreach (Vector3 point in Points)
		{
			minX = Mathf.Min(minX, point.x - Reach);
			maxX = Mathf.Max(maxX, point.x + Reach);
			minZ = Mathf.Min(minZ, point.z - Reach);
			maxZ = Mathf.Max(maxZ, point.z + Reach);
		}
		IndexSegments();
	}

	public void GetBounds(out float boundsMinX, out float boundsMaxX, out float boundsMinZ, out float boundsMaxZ)
	{
		boundsMinX = minX;
		boundsMaxX = maxX;
		boundsMinZ = minZ;
		boundsMaxZ = maxZ;
	}

	public bool Sample(float worldX, float worldZ, out float weight, out float surface)
	{
		weight = 0f;
		if (!Nearest(worldX, worldZ, out var distance, out surface))
		{
			return false;
		}
		weight = TerrainPath.Falloff(distance - HalfWidth, Shoulder);
		return weight > 0f;
	}

	public float PaintWeight(float worldX, float worldZ)
	{
		if (!Nearest(worldX, worldZ, out var distance, out var _))
		{
			return 0f;
		}
		return TerrainPath.Falloff(distance - HalfWidth, 1f);
	}

	public IEnumerable<Vector3> AccessPoints()
	{
		float travelled = 4f;
		for (int i = 0; i < Points.Count; i++)
		{
			if (i > 0)
			{
				travelled += Flat(Points[i - 1], Points[i]);
			}
			if (!(travelled < 4f) || i == Points.Count - 1)
			{
				travelled = 0f;
				Vector3 left = LeftNormal(i) * Reach;
				yield return Points[i];
				yield return Points[i] + left;
				yield return Points[i] - left;
			}
		}
	}

	public Vector3 LeftNormal(int index)
	{
		if (Points.Count < 2)
		{
			return Vector3.left;
		}
		int num = Points.Count - 1;
		int num2 = index - 1;
		int num3 = index + 1;
		if (Closed)
		{
			if (num2 < 0)
			{
				num2 = num - 1;
			}
			if (num3 > num)
			{
				num3 = 1;
			}
		}
		Vector3 vector = Points[Mathf.Clamp(num2, 0, num)];
		Vector3 vector2 = Points[Mathf.Clamp(num3, 0, num)];
		Vector2 vector3 = new Vector2(vector2.x - vector.x, vector2.z - vector.z);
		if (vector3.sqrMagnitude < 1E-06f)
		{
			return Vector3.left;
		}
		vector3.Normalize();
		return new Vector3(0f - vector3.y, 0f, vector3.x);
	}

	private float AddSpan(IList<Vector3> w, int span)
	{
		int count = w.Count;
		Vector3 point = w[span];
		Vector3 point2 = w[(span + 1) % count];
		Vector2 vector = Flat2(point);
		Vector2 vector2 = Flat2(point2);
		Vector2 p = ((span > 0) ? Flat2(w[span - 1]) : (Closed ? Flat2(w[count - 1]) : (2f * vector - vector2)));
		Vector2 p2 = ((span + 2 < count) ? Flat2(w[span + 2]) : (Closed ? Flat2(w[(span + 2) % count]) : (2f * vector2 - vector)));
		int num = Mathf.Max(1, Mathf.CeilToInt((vector2 - vector).magnitude * 1.25f / 1f));
		List<Vector2> list = new List<Vector2>(num + 1);
		for (int i = 0; i <= num; i++)
		{
			list.Add(CurvePoint(p, vector, vector2, p2, (float)i / (float)num));
		}
		float num2 = 0f;
		for (int j = 1; j < list.Count; j++)
		{
			num2 += (list[j] - list[j - 1]).magnitude;
		}
		float num3 = 0f;
		for (int k = ((span != 0) ? 1 : 0); k < list.Count; k++)
		{
			if (k > 0)
			{
				num3 += (list[k] - list[k - 1]).magnitude;
			}
			float y = ((num2 > 0.0001f) ? Mathf.Lerp(point.y, point2.y, num3 / num2) : point.y);
			Points.Add(new Vector3(list[k].x, y, list[k].y));
		}
		return num2;
	}

	private static Vector2 CurvePoint(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float u)
	{
		float num = Knot(p0, p1);
		float num2 = num + Knot(p1, p2);
		float tb = num2 + Knot(p2, p3);
		float t = Mathf.Lerp(num, num2, u);
		Vector2 a = Mix(p0, p1, 0f, num, t);
		Vector2 vector = Mix(p1, p2, num, num2, t);
		Vector2 b = Mix(p2, p3, num2, tb, t);
		Vector2 a2 = Mix(a, vector, 0f, num2, t);
		Vector2 b2 = Mix(vector, b, num, tb, t);
		return Mix(a2, b2, num, num2, t);
	}

	private static float Knot(Vector2 a, Vector2 b)
	{
		return Mathf.Max(Mathf.Sqrt((b - a).magnitude), 0.001f);
	}

	private static Vector2 Mix(Vector2 a, Vector2 b, float ta, float tb, float t)
	{
		float num = tb - ta;
		if (!(num < 1E-06f))
		{
			return ((tb - t) * a + (t - ta) * b) / num;
		}
		return a;
	}

	internal bool Nearest(float x, float z, out float distance, out float height)
	{
		height = 0f;
		int segment;
		float along;
		bool result = NearestSegment(x, z, out distance, out segment, out along);
		if (segment >= 0)
		{
			height = Mathf.Lerp(Points[segment].y, Points[Mathf.Min(segment + 1, Points.Count - 1)].y, along);
		}
		return result;
	}

	internal bool NearestSegment(float x, float z, out float distance, out int segment, out float along)
	{
		distance = float.MaxValue;
		segment = -1;
		along = 0f;
		if (Points.Count == 0 || !cells.TryGetValue(CellKey(Cell(x), Cell(z)), out var value))
		{
			return false;
		}
		float num = float.MaxValue;
		foreach (int item in value)
		{
			Vector3 vector = Points[item];
			Vector3 vector2 = Points[Mathf.Min(item + 1, Points.Count - 1)];
			float num2 = vector2.x - vector.x;
			float num3 = vector2.z - vector.z;
			float num4 = num2 * num2 + num3 * num3;
			float num5 = ((num4 > 1E-08f) ? Mathf.Clamp01(((x - vector.x) * num2 + (z - vector.z) * num3) / num4) : 0f);
			float num6 = x - (vector.x + num2 * num5);
			float num7 = z - (vector.z + num3 * num5);
			float num8 = num6 * num6 + num7 * num7;
			if (num8 < num)
			{
				num = num8;
				segment = item;
				along = num5;
			}
		}
		distance = Mathf.Sqrt(num);
		return distance < Reach;
	}

	private void IndexSegments()
	{
		int num = Mathf.Max(Points.Count - 1, (Points.Count > 0) ? 1 : 0);
		for (int i = 0; i < num; i++)
		{
			Vector3 vector = Points[i];
			Vector3 vector2 = Points[Mathf.Min(i + 1, Points.Count - 1)];
			int num2 = Cell(Mathf.Min(vector.x, vector2.x) - Reach);
			int num3 = Cell(Mathf.Max(vector.x, vector2.x) + Reach);
			int num4 = Cell(Mathf.Min(vector.z, vector2.z) - Reach);
			int num5 = Cell(Mathf.Max(vector.z, vector2.z) + Reach);
			for (int j = num4; j <= num5; j++)
			{
				for (int k = num2; k <= num3; k++)
				{
					long key = CellKey(k, j);
					if (!cells.TryGetValue(key, out var value))
					{
						value = new List<int>();
						cells[key] = value;
					}
					value.Add(i);
				}
			}
		}
	}

	private static int Cell(float value)
	{
		return Mathf.FloorToInt(value / 8f);
	}

	private static long CellKey(int x, int z)
	{
		return ((long)x << 32) ^ (uint)z;
	}

	private static Vector2 Flat2(Vector3 point)
	{
		return new Vector2(point.x, point.z);
	}

	internal static float Flat(Vector3 a, Vector3 b)
	{
		float num = b.x - a.x;
		float num2 = b.z - a.z;
		return Mathf.Sqrt(num * num + num2 * num2);
	}
}
