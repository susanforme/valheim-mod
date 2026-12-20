using System;
using System.Collections.Generic;

namespace EpicLoot.Crafting;

[Serializable]
public class DisenchantCostsConfig
{
	public List<ItemAmountConfig> Magic = new List<ItemAmountConfig>();

	public List<ItemAmountConfig> Rare = new List<ItemAmountConfig>();

	public List<ItemAmountConfig> Epic = new List<ItemAmountConfig>();

	public List<ItemAmountConfig> Legendary = new List<ItemAmountConfig>();

	public List<ItemAmountConfig> Mythic = new List<ItemAmountConfig>();

	public List<ItemAmountConfig> Ancient = new List<ItemAmountConfig>();

	public List<ItemAmountConfig> GetForRarity(ItemRarity rarity)
	{
		return rarity switch
		{
			ItemRarity.Magic => Magic,
			ItemRarity.Rare => Rare,
			ItemRarity.Epic => Epic,
			ItemRarity.Legendary => Legendary,
			ItemRarity.Mythic => Mythic,
			ItemRarity.Ancient => Ancient,
			_ => throw new ArgumentOutOfRangeException("rarity", rarity, null),
		};
	}
}
