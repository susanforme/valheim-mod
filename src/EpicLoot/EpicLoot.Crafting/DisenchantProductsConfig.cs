using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace EpicLoot.Crafting;

[Serializable]
public class DisenchantProductsConfig
{
	[DefaultValue(false)]
	public bool IsUnidentified;

	[DefaultValue(false)]
	public bool IsMagic;

	public ItemRarity Rarity;

	public List<string> ItemTypes = new List<string>();

	public List<string> ItemNames = new List<string>();

	public List<string> AmmoTypeSuffixes = new List<string>();

	public List<ItemAmountConfig> Products = new List<ItemAmountConfig>();
}
