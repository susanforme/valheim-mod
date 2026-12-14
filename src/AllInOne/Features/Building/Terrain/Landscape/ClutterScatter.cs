using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class ClutterScatter
{
	private const int NoGroundAttempts = 32;

	private static int _terrainMask = -1;

	internal static List<ClutterInstance> Generate(ClutterDefinition definition, Vector3 center, float radius, int count, int seed, out bool complete)
	{
		List<ClutterInstance> list = new List<ClutterInstance>(count);
		complete = true;
		System.Random random = new System.Random(seed);
		double num = random.NextDouble();
		double num2 = random.NextDouble();
		System.Random random2 = new System.Random((seed * 397) ^ 0x51ED270B);
		for (int i = 0; i < count; i++)
		{
			float y = (float)(random2.NextDouble() * 360.0);
			float scale = Mathf.Lerp(definition.ScaleMin, definition.ScaleMax, (float)random2.NextDouble());
			float num3 = (float)((random2.NextDouble() * 2.0 - 1.0) * (double)definition.RandomOffset);
			double num4 = Math.Sqrt(Frac(num + (double)(i + 1) * 0.7548776662466927)) * (double)radius;
			double num5 = Frac(num2 + (double)(i + 1) * 0.5698402909980532) * Math.PI * 2.0;
			if (!TryGetGround(center + new Vector3((float)(Math.Cos(num5) * num4), 0f, (float)(Math.Sin(num5) * num4)), out var point, out var normal))
			{
				complete = false;
				if (list.Count == 0 && i >= 32)
				{
					break;
				}
				continue;
			}
			if (definition.SnapToWater)
			{
				if (!TryGetWaterSurface(point, out var surface))
				{
					complete = false;
					continue;
				}
				point.y = surface;
			}
			point.y += num3;
			Quaternion quaternion = Quaternion.Euler(0f, y, 0f);
			if (definition.TerrainTilt)
			{
				quaternion = Quaternion.FromToRotation(Vector3.up, normal) * quaternion;
			}
			list.Add(new ClutterInstance
			{
				Position = point,
				Rotation = quaternion,
				Scale = scale
			});
		}
		return list;
	}

	internal static bool TryGetGround(Vector3 input, out Vector3 point, out Vector3 normal)
	{
		point = input;
		normal = Vector3.up;
		if (_terrainMask < 0)
		{
			_terrainMask = LayerMask.GetMask("terrain");
		}
		if (_terrainMask != 0 && Physics.Raycast(new Vector3(input.x, input.y + 2000f, input.z), Vector3.down, out var hitInfo, 5000f, _terrainMask, QueryTriggerInteraction.Ignore))
		{
			point = hitInfo.point;
			normal = hitInfo.normal;
			return true;
		}
		if (ZoneSystem.instance != null && ZoneSystem.instance.GetGroundHeight(input, out var height))
		{
			point = new Vector3(input.x, height, input.z);
			return true;
		}
		return false;
	}

	private static bool TryGetWaterSurface(Vector3 ground, out float surface)
	{
		if (PondWater.TryGetWaterLevel(ground, out surface) && surface > ground.y)
		{
			return true;
		}
		if (RiverWater.TryGetRiverAt(ground + Vector3.up * 0.1f, out var _, out surface) && surface > ground.y)
		{
			return true;
		}
		if (ZoneSystem.instance != null && ground.y < ZoneSystem.instance.m_waterLevel)
		{
			surface = ZoneSystem.instance.m_waterLevel;
			return true;
		}
		return false;
	}

	private static double Frac(double value)
	{
		return value - Math.Floor(value);
	}
}
