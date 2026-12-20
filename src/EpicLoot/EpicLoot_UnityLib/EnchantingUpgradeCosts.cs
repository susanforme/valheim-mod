using System;
using System.Collections.Generic;

namespace EpicLoot_UnityLib;

[Serializable]
public class EnchantingUpgradeCosts
{
	public List<List<ItemAmount>> Sacrifice;

	public List<List<ItemAmount>> ConvertMaterials;

	public List<List<ItemAmount>> Enchant;

	public List<List<ItemAmount>> Augment;

	public List<List<ItemAmount>> Disenchant;

	public List<List<ItemAmount>> Rune;

	public List<List<ItemAmount>> Storage;
}
