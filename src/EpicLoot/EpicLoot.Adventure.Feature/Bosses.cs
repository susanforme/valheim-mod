using EpicLoot.Biomes;

namespace EpicLoot.Adventure.Feature;

public static class Bosses
{
	public static string GetPrevBossKey(string bossKey)
	{
		return BiomeDataManager.GetPrevBossKey(bossKey);
	}
}
