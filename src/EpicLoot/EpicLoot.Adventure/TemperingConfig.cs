using System;
using System.Collections.Generic;
using EpicLoot.Crafting;

namespace EpicLoot.Adventure;

[Serializable]
public class TemperingConfig
{
	public Dictionary<ItemRarity, List<ItemAmountConfig>> CostsByRarity = new Dictionary<ItemRarity, List<ItemAmountConfig>>();
}
