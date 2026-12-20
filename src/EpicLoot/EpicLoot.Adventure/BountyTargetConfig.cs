using System;
using System.Collections.Generic;
using EpicLoot.Biomes;

namespace EpicLoot.Adventure;

[Serializable]
public class BountyTargetConfig
{
	public string Biome;

	public string TargetID;

	public int RewardGold;

	public int RewardIron;

	public int RewardCoins;

	public List<BountyTargetAddConfig> Adds = new List<BountyTargetAddConfig>();

	public Heightmap.Biome GetBiome()
	{
		return BiomeDataManager.Resolve(Biome);
	}
}
