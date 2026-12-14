using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal sealed class WallShape : ITerrainPath, ITerrainShaper
{
	private const float CrestSmoothing = 3f;

	public readonly RoadShape Line;

	public readonly float Height;

	private readonly float faceRise;

	private readonly float[] crest;

	public float Length => Line.Length;

	public float SlopeDegrees => 0f;

	public float EstimatedArea => Line.EstimatedArea;

	public Vector3 Centre => Line.Centre;

	public float Radius => Line.Radius;

	public float CrestWidth => Line.HalfWidth * 2f;

	public float Footprint => (Line.HalfWidth + Line.Shoulder) * 2f;

	public WallShape(IList<Vector3> waypoints, bool closed, float crestWidth, float height, float faceSlope, bool levelCrest, Func<float, float, float> groundAt)
	{
		Height = Mathf.Max(0.5f, height);
		faceRise = Mathf.Tan(Mathf.Clamp(faceSlope, 10f, 85f) * ((float)Math.PI / 180f));
		Line = new RoadShape(waypoints, Mathf.Max(0.5f, crestWidth * 0.5f), Height / faceRise, closed);
		crest = CrestHeights(groundAt, levelCrest);
	}

	public void GetBounds(out float minX, out float maxX, out float minZ, out float maxZ)
	{
		Line.GetBounds(out minX, out maxX, out minZ, out maxZ);
	}

	public IEnumerable<Vector3> AccessPoints()
	{
		return Line.AccessPoints();
	}

	public bool Sample(float worldX, float worldZ, out float weight, out float surface)
	{
		weight = 0f;
		if (!Surface(worldX, worldZ, out surface))
		{
			return false;
		}
		weight = 1f;
		return true;
	}

	public bool Target(float worldX, float worldZ, float currentHeight, out float targetHeight)
	{
		targetHeight = currentHeight;
		if (!Surface(worldX, worldZ, out var surface) || surface <= currentHeight)
		{
			return false;
		}
		targetHeight = surface;
		return true;
	}

	public float PaintWeight(float worldX, float worldZ)
	{
		if (!Line.NearestSegment(worldX, worldZ, out var distance, out var _, out var _))
		{
			return 0f;
		}
		float num = Line.HalfWidth + Line.Shoulder;
		return TerrainPath.Falloff(distance - (num - 1f), 1f);
	}

	private bool Surface(float x, float z, out float surface)
	{
		surface = 0f;
		if (!Line.NearestSegment(x, z, out var distance, out var segment, out var along) || segment < 0)
		{
			return false;
		}
		float num = Mathf.Lerp(crest[segment], crest[Mathf.Min(segment + 1, crest.Length - 1)], along);
		surface = num - Mathf.Max(0f, distance - Line.HalfWidth) * faceRise;
		return true;
	}

	private float[] CrestHeights(Func<float, float, float> groundAt, bool levelCrest)
	{
		List<Vector3> points = Line.Points;
		int count = points.Count;
		float[] array = new float[count];
		float num = float.MinValue;
		for (int i = 0; i < count; i++)
		{
			float num2 = groundAt?.Invoke(points[i].x, points[i].z) ?? float.MinValue;
			array[i] = ((num2 > -1000f) ? num2 : points[i].y);
			num = Mathf.Max(num, array[i]);
		}
		float[] array2 = new float[count];
		if (levelCrest)
		{
			for (int j = 0; j < count; j++)
			{
				array2[j] = num + Height;
			}
			return array2;
		}
		int num3 = (Line.Closed ? (count - 1) : count);
		for (int k = 0; k < num3; k++)
		{
			float num4 = array[k];
			int num5 = 1;
			for (int l = -1; l <= 1; l += 2)
			{
				int num6 = k;
				float num7 = 0f;
				for (int m = 1; m < num3; m++)
				{
					int num8 = num6 + l;
					if (Line.Closed)
					{
						num8 = (num8 + num3) % num3;
					}
					else if (num8 < 0 || num8 >= num3)
					{
						break;
					}
					num7 += RoadShape.Flat(points[num6], points[num8]);
					if (num7 > 3f)
					{
						break;
					}
					num4 += array[num8];
					num5++;
					num6 = num8;
				}
			}
			array2[k] = num4 / (float)num5 + Height;
		}
		if (Line.Closed)
		{
			array2[count - 1] = array2[0];
		}
		return array2;
	}
}
