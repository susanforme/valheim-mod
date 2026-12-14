using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class BankPlants
{
	private const float Spacing = 5f;

	private const float EdgeRadius = 1.2f;

	private const float BankRadius = 1.5f;

	private const int MaxPatches = 300;

	internal static void Plant(RiverShape shape, long riverId)
	{
		if (!LandscapeSettings.bankPlants.Value || WorldGenerator.instance == null || ZoneSystem.instance == null)
		{
			return;
		}
		float waterLevel = ZoneSystem.instance.m_waterLevel;
		int num = 0;
		int num2 = 0;
		float num3 = 5f;
		foreach (RiverShape.Reach reach in shape.Reaches)
		{
			RoadShape channel = reach.Channel;
			int num4 = (channel.Closed ? (channel.Points.Count - 1) : channel.Points.Count);
			for (int i = 0; i < num4; i++)
			{
				if (num >= 300)
				{
					break;
				}
				if (i > 0)
				{
					num3 += RoadShape.Flat(channel.Points[i - 1], channel.Points[i]);
				}
				if (num3 < 5f)
				{
					continue;
				}
				num3 = 0f;
				num2++;
				Vector3 vector = channel.Points[i];
				if (vector.y + shape.Depth <= waterLevel + 0.5f)
				{
					continue;
				}
				Plants(WorldGenerator.instance.GetBiome(vector), out var edge, out var bank, out var lilies);
				Vector3 vector2 = channel.LeftNormal(i);
				for (int j = -1; j <= 1; j += 2)
				{
					if (edge != null && ClutterPatch.Spawn(edge, vector + vector2 * ((float)j * (shape.StripHalfWidth + 0.3f)), 1.2f, riverId))
					{
						num++;
					}
					if (bank != null && (num2 + ((j > 0) ? 1 : 0)) % 2 == 0 && ClutterPatch.Spawn(bank, vector + vector2 * ((float)j * (shape.HalfWidth + shape.Bank + 1.5f)), 1.5f, riverId))
					{
						num++;
					}
				}
				if (lilies && shape.Level && num2 % 3 == 0 && ClutterPatch.Spawn("instanced_waterlilies", vector + Vector3.up * shape.Depth, Mathf.Min(shape.HalfWidth * 0.6f, 2.5f), riverId))
				{
					num++;
				}
			}
		}
	}

	private static void Plants(Heightmap.Biome biome, out string edge, out string bank, out bool lilies)
	{
		edge = (bank = null);
		lilies = false;
		switch (biome)
		{
		case Heightmap.Biome.Meadows:
		case Heightmap.Biome.BlackForest:
			edge = "instanced_vass";
			bank = "instanced_ormbunke";
			lilies = true;
			break;
		case Heightmap.Biome.Swamp:
			edge = "instanced_swamp_grass";
			bank = "instanced_swamp_ormbunke";
			lilies = true;
			break;
		case Heightmap.Biome.Plains:
			edge = "instanced_vass";
			bank = "instanced_heathgrass";
			lilies = true;
			break;
		case Heightmap.Biome.Mistlands:
			edge = "instanced_vass";
			bank = "instanced_forest_groundcover";
			break;
		}
	}
}
