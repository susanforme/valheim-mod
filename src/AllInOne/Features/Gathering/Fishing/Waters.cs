using UnityEngine;

namespace AllInOne.Angling;

public static class Waters
{
	public static Heightmap.Biome Biome(Vector3 point)
	{
		Heightmap.Biome biome = Heightmap.FindBiome(point);
		if (biome != Heightmap.Biome.None)
		{
			return biome;
		}
		return Heightmap.Biome.Ocean;
	}

	public static float Depth(Vector3 point)
	{
		if (ZoneSystem.instance == null)
		{
			return 0f;
		}
		float num = Floating.GetLiquidLevel(point);
		if (num < -1000f)
		{
			num = ZoneSystem.instance.m_waterLevel;
		}
		return Mathf.Max(0f, num - ZoneSystem.instance.GetGroundHeight(point));
	}
}
