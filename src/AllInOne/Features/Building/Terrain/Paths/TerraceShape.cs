using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal readonly struct TerraceShape : ITerrainPath
{
	private const float RiserSlope = 60f;

	internal const float MinTread = 1.5f;

	public readonly RampShape Ramp;

	public readonly int Steps;

	private readonly float treadLength;

	private readonly float riserRun;

	public float StepHeight
	{
		get
		{
			if (Steps <= 1)
			{
				return 0f;
			}
			return Ramp.Rise / (float)(Steps - 1);
		}
	}

	public float Tread => treadLength - riserRun;

	public float Length => Ramp.Length;

	public float SlopeDegrees => 0f;

	public float EstimatedArea => Ramp.EstimatedArea;

	public Vector3 Centre => Ramp.Centre;

	public float Radius => Ramp.Radius;

	public TerraceShape(RampShape ramp, float stepHeight)
	{
		Ramp = ramp;
		Steps = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(ramp.Rise) / Mathf.Max(0.1f, stepHeight))) + 1;
		treadLength = ramp.Length / (float)Steps;
		float num = ((Steps > 1) ? (Mathf.Abs(ramp.Rise) / (float)(Steps - 1)) : 0f);
		riserRun = Mathf.Min(num / Mathf.Tan((float)Math.PI / 3f), treadLength * 0.8f);
	}

	public void GetBounds(out float minX, out float maxX, out float minZ, out float maxZ)
	{
		Ramp.GetBounds(out minX, out maxX, out minZ, out maxZ);
	}

	public IEnumerable<Vector3> AccessPoints()
	{
		return Ramp.AccessPoints();
	}

	public float PaintWeight(float worldX, float worldZ)
	{
		return Ramp.PaintWeight(worldX, worldZ);
	}

	public bool Sample(float worldX, float worldZ, out float weight, out float surface)
	{
		bool result = Ramp.Sample(worldX, worldZ, out weight, out surface);
		Ramp.ToLocal(worldX, worldZ, out var along, out var _);
		surface = HeightAt(along);
		return result;
	}

	public float HeightAt(float along)
	{
		if (Steps <= 1 || Ramp.Length <= 0.0001f)
		{
			return Ramp.Start.y;
		}
		along = Mathf.Clamp(along, 0f, Ramp.Length);
		int num = Mathf.Clamp(Mathf.FloorToInt(along / treadLength), 0, Steps - 1);
		float num2 = riserRun * 0.5f;
		if (num2 > 0.0001f)
		{
			float num3 = (float)(num + 1) * treadLength;
			if (num < Steps - 1 && along > num3 - num2)
			{
				return Mathf.Lerp(StepTop(num), StepTop(num + 1), (along - (num3 - num2)) / riserRun);
			}
			float num4 = (float)num * treadLength;
			if (num > 0 && along < num4 + num2)
			{
				return Mathf.Lerp(StepTop(num - 1), StepTop(num), (along - (num4 - num2)) / riserRun);
			}
		}
		return StepTop(num);
	}

	private float StepTop(int step)
	{
		return Mathf.Lerp(Ramp.Start.y, Ramp.End.y, (float)step / (float)(Steps - 1));
	}
}
