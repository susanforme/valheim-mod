using System;
using System.Collections.Generic;

namespace EpicLoot.Crafting;

[Serializable]
public class IdentifyCostConfig
{
	public string Biome;

	public Dictionary<ItemRarity, List<ItemAmountConfig>> CostByRarity = new Dictionary<ItemRarity, List<ItemAmountConfig>>();
}
