using System;
using System.Collections.Generic;

namespace EpicLoot.Crafting;

[Serializable]
public class EnchantCostConfig
{
	public ItemRarity Rarity;

	public List<string> ItemTypes = new List<string>();

	public List<ItemAmountConfig> Cost = new List<ItemAmountConfig>();
}
