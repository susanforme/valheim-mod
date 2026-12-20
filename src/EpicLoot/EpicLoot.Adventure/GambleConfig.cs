using System;
using System.Collections.Generic;

namespace EpicLoot.Adventure;

[Serializable]
public class GambleConfig
{
	public int RefreshInterval;

	public List<string> Gambles = new List<string>();

	public int GamblesCount;

	public int ForestTokenGamblesCount;

	public int IronBountyGamblesCount;

	public int GoldBountyGamblesCount;

	public float[] GambleRarityChance = new float[Rarities.Count + 1];

	public float[][] GambleRarityChanceByRarity = BuildEmptyGambleRarityChanceByRarity();

	public float ForestTokenGambleCoinsCost = 1f;

	public int ForestTokenGambleCostMin = 5;

	public int ForestTokenGambleCostMax = 10;

	public float IronBountyGambleCoinsCost = 1.5f;

	public int IronBountyGambleCost = 5;

	public float GoldBountyGambleCoinsCost = 1.5f;

	public int GoldBountyGambleCost = 3;

	public List<SecretStashItemConfig> GambleCosts = new List<SecretStashItemConfig>();

	private static float[][] BuildEmptyGambleRarityChanceByRarity()
	{
		float[][] array = new float[Rarities.Count][];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = new float[Rarities.Count + 1];
		}
		return array;
	}
}
