using UnityEngine;

namespace ImmersiveTrader;

internal static class CoastalCampPlacement
{
	internal static bool IsWaterCamp(string id)
	{
		return id == "mokra_dzika";
	}

	internal static float Height(Vector3 point)
	{
		return WorldGenerator.instance.GetHeight(point.x, point.z);
	}

	internal static bool Accept(string group, Vector3 point, float water)
	{
		if (group != "ImmersiveTrader_grimvald" && group != "ImmersiveTrader_mokra_dzika" && group != "ImmersiveTrader_skjold_cinderborn")
		{
			return true;
		}
		if (WorldGenerator.instance == null)
		{
			return false;
		}
		if (group == "ImmersiveTrader_grimvald")
		{
			for (int i = 0; i < 24; i++)
			{
				Vector3 vector = Quaternion.Euler(0f, (float)i * 15f, 0f) * Vector3.forward;
				if (Height(point + vector * 16f) < water - 0.5f && Height(point + vector * 24f) < water - 1f)
				{
					return true;
				}
			}
			return false;
		}
		if (group == "ImmersiveTrader_skjold_cinderborn")
		{
			return Height(point) > water + 2f;
		}
		for (int j = 0; j < 24; j++)
		{
			Vector3 vector2 = Quaternion.Euler(0f, (float)j * 15f, 0f) * Vector3.forward;
			if (Height(point + vector2 * 14f) > water - 1.2f)
			{
				return false;
			}
		}
		bool flag = false;
		for (int k = 0; k < 24; k++)
		{
			if (flag)
			{
				break;
			}
			Vector3 vector3 = Quaternion.Euler(0f, (float)k * 15f, 0f) * Vector3.forward;
			float[] array = new float[4] { 18f, 22f, 26f, 30f };
			foreach (float num in array)
			{
				if (Height(point + vector3 * num) >= water - 0.2f)
				{
					flag = true;
					break;
				}
			}
		}
		if (!flag)
		{
			return false;
		}
		if (WorldGenerator.instance.GetBiome(point) == Heightmap.Biome.Swamp)
		{
			return true;
		}
		for (int m = 0; m < 16; m++)
		{
			Vector3 vector4 = Quaternion.Euler(0f, (float)m * 22.5f, 0f) * Vector3.forward;
			float[] array = new float[3] { 100f, 200f, 300f };
			foreach (float num2 in array)
			{
				if (WorldGenerator.instance.GetBiome(point + vector4 * num2) == Heightmap.Biome.Swamp)
				{
					return true;
				}
			}
		}
		return false;
	}
}
