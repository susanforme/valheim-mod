using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader;

internal static class AshlandsCampPlacement
{
	private static readonly Dictionary<string, float> Footprints = new Dictionary<string, float>(StringComparer.Ordinal);

	private const float Border = 4f;

	private const float Grid = 2f;

	private const float LavaThreshold = 0.25f;

	internal static void Register(string group, float footprintRadius)
	{
		Footprints[group] = Math.Max(12f, footprintRadius) + 4f;
	}

	internal static bool Accept(string group, Vector3 centre)
	{
		if (!Footprints.TryGetValue(group, out var value))
		{
			return true;
		}
		if (WorldGenerator.instance == null)
		{
			return false;
		}
		if (ZoneSystem.IsLavaPreHeightmap(centre, 0.25f))
		{
			return false;
		}
		float num = (float)Math.Floor((centre.x - value) / 2f) * 2f;
		float num2 = (float)Math.Floor((centre.z - value) / 2f) * 2f;
		float num3 = (float)Math.Ceiling((centre.x + value) / 2f) * 2f;
		float num4 = (float)Math.Ceiling((centre.z + value) / 2f) * 2f;
		float num5 = value + 2f;
		for (float num6 = num; num6 <= num3; num6 += 2f)
		{
			for (float num7 = num2; num7 <= num4; num7 += 2f)
			{
				float num8 = num6 - centre.x;
				float num9 = num7 - centre.z;
				if (!(num8 * num8 + num9 * num9 > num5 * num5) && ZoneSystem.IsLavaPreHeightmap(new Vector3(num6, centre.y, num7), 0.25f))
				{
					return false;
				}
			}
		}
		return true;
	}
}
