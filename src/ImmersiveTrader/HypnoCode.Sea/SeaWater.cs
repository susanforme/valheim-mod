using System;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaWater
{
	internal static float Level
	{
		get
		{
			ZoneSystem instance = ZoneSystem.instance;
			if (!(instance != null))
			{
				return 30f;
			}
			return instance.m_waterLevel;
		}
	}

	internal static bool Ready => WorldGenerator.instance != null;

	internal static float Surface(Vector3 p)
	{
		float liquidLevel = Floating.GetLiquidLevel(p, 1f, LiquidType.Water);
		if (!(liquidLevel > -5000f))
		{
			return Level;
		}
		return liquidLevel;
	}

	internal static bool IsOcean(float x, float z)
	{
		if (WorldGenerator.instance != null)
		{
			return WorldGenerator.instance.GetBiome(x, z) == Heightmap.Biome.Ocean;
		}
		return false;
	}

	internal static float Depth(float x, float z)
	{
		if (WorldGenerator.instance != null)
		{
			return Level - WorldGenerator.instance.GetHeight(x, z);
		}
		return 0f;
	}

	internal static bool OpenWater(Vector3 p, float radius, float minDepth)
	{
		if (WorldGenerator.instance == null)
		{
			return false;
		}
		if (!IsOcean(p.x, p.z) || Depth(p.x, p.z) < minDepth)
		{
			return false;
		}
		for (int i = 1; i <= 2; i++)
		{
			float num = radius * (float)i * 0.5f;
			for (int j = 0; j < 16; j++)
			{
				float f = (float)j * MathF.PI * 2f / 16f;
				float x = p.x + Mathf.Cos(f) * num;
				float z = p.z + Mathf.Sin(f) * num;
				if (Depth(x, z) < Mathf.Min(minDepth, 6f))
				{
					return false;
				}
			}
		}
		return true;
	}

	internal static bool InTheTemperateSea(float x, float z)
	{
		float num = Mathf.Sqrt(x * x + (z - 4000f) * (z - 4000f));
		float num2 = Mathf.Sqrt(x * x + (z + 4000f) * (z + 4000f));
		if (num < 11000f)
		{
			return num2 < 11000f;
		}
		return false;
	}

	internal static Ship PlayerShip()
	{
		return Ship.GetLocalShip();
	}

	internal static Vector3 Flat(Vector3 v)
	{
		v.y = 0f;
		if (!(v.sqrMagnitude < 1E-06f))
		{
			return v.normalized;
		}
		return Vector3.forward;
	}
}
