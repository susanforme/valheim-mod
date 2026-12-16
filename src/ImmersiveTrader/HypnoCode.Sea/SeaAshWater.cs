using System;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaAshWater
{
	private const float Edge = 10000f;

	internal static bool Open(Vector3 p, float radius, float minDepth)
	{
		if (WorldGenerator.instance == null || new Vector2(p.x, p.z).magnitude > 10000f)
		{
			return false;
		}
		if (!WorldGenerator.IsAshlands(p.x, p.z) || SeaWater.Depth(p.x, p.z) < minDepth)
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
				float num2 = p.z + Mathf.Sin(f) * num;
				if (!WorldGenerator.IsAshlands(x, num2) || SeaWater.Depth(x, num2) < Mathf.Min(minDepth, 6f))
				{
					return false;
				}
			}
		}
		return true;
	}
}
