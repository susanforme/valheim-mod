namespace EpicLoot.QuickConfig;

internal sealed class BiomeCostEntry
{
	internal string Biome = "";

	internal int Cost;

	internal int ForestTokens;

	internal BiomeCostEntry Clone()
	{
		return new BiomeCostEntry
		{
			Biome = Biome,
			Cost = Cost,
			ForestTokens = ForestTokens
		};
	}
}
