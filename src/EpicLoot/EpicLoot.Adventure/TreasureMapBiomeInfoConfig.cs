using System;
using EpicLoot.Biomes;

namespace EpicLoot.Adventure;

[Serializable]
public class TreasureMapBiomeInfoConfig
{
	public string Biome;

	public int Cost;

	public int ForestTokens;

	public int GoldTokens;

	public int IronTokens;

	public int Coins;

	public float MinRadius;

	public float MaxRadius;

	public Heightmap.Biome GetBiome()
	{
		return BiomeDataManager.Resolve(Biome);
	}
}
