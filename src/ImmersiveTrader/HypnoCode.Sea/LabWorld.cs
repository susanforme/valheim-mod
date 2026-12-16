using System;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class LabWorld
{
	internal const float FlatRadius = 280f;

	internal const float ShoreWidth = 100f;

	internal const float LandY = 36f;

	internal const float FloorY = 5f;

	internal static volatile bool Active;

	internal static bool On
	{
		get
		{
			if (Active)
			{
				return !SeaTerrain.Bypass;
			}
			return false;
		}
	}

	internal static void Detect()
	{
		Active = false;
		WorldGenerator instance = WorldGenerator.instance;
		if (instance != null && instance.m_world != null && !instance.m_world.m_menu && instance.m_world.m_name != null)
		{
			Active = instance.m_world.m_name.StartsWith("SeaLab", StringComparison.OrdinalIgnoreCase);
			if (Active)
			{
				SeaLog.Info("lab world: this is a SeaLab world (flat plateau, ocean, no plants or creatures).");
			}
		}
	}

	private static float Smooth(float u)
	{
		u = ((u < 0f) ? 0f : ((u > 1f) ? 1f : u));
		return u * u * (3f - 2f * u);
	}

	internal static float Land(float wx, float wz)
	{
		float num = Mathf.Sqrt(wx * wx + wz * wz);
		return 1f - Smooth((num - 280f) / 100f);
	}
}
