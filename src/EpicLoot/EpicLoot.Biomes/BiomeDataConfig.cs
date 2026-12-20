using System;
using System.Collections.Generic;

namespace EpicLoot.Biomes;

[Serializable]
public class BiomeDataConfig
{
	public List<BiomeEntryConfig> Biomes = new List<BiomeEntryConfig>();
}
