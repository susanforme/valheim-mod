using System;
using System.Collections.Generic;
using System.Linq;

namespace EpicLoot.Adventure;

[Serializable]
public class TreasureMapConfig
{
	public int RefreshInterval;

	public List<TreasureMapBiomeInfoConfig> BiomeInfo = new List<TreasureMapBiomeInfoConfig>();

	public float MinimapAreaRadius = 100f;

	public bool ScaleRadiiToWorldSize = true;

	public List<SecretStashItemConfig> SaleItems = new List<SecretStashItemConfig>();

	[NonSerialized]
	private static Heightmap.Biome[] _biomeList;

	public Heightmap.Biome[] GetBiomeList()
	{
		if (_biomeList == null)
		{
			UpdateBiomeList();
		}
		return _biomeList;
	}

	public void UpdateBiomeList()
	{
		_biomeList = (from item in BiomeInfo
			select item.GetBiome() into biome
			where biome != Heightmap.Biome.None && biome != Heightmap.Biome.All
			select biome).Distinct().ToArray();
	}
}
