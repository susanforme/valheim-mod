using System;
using System.Collections.Generic;

namespace EpicLoot.Crafting;

[Serializable]
public class IdentifyTypeConfig
{
	public string Localization;

	public Dictionary<string, List<string>> BiomeLootLists = new Dictionary<string, List<string>>();

	public List<ItemAmountConfig> Costs = new List<ItemAmountConfig>();
}
