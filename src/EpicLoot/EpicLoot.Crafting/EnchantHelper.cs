using System.Collections.Generic;
using EpicLoot.Biomes;
using EpicLoot.CraftingV2;
using UnityEngine;

namespace EpicLoot.Crafting;

public class EnchantHelper
{
	public static List<KeyValuePair<ItemDrop, int>> GetEnchantCosts(ItemDrop.ItemData item, ItemRarity rarity)
	{
		List<KeyValuePair<ItemDrop, int>> list = new List<KeyValuePair<ItemDrop, int>>();
		List<ItemAmountConfig> enchantCost = EnchantCostsHelper.GetEnchantCost(item, rarity);
		if (enchantCost == null)
		{
			return list;
		}
		foreach (ItemAmountConfig item2 in enchantCost)
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(item2.Item);
			ItemDrop itemDrop = ((itemPrefab != null) ? itemPrefab.GetComponent<ItemDrop>() : null);
			if (itemDrop == null)
			{
				EpicLoot.LogWarning("Tried to add unknown item (" + item2.Item + ") to enchant cost for item (" + item.m_shared.m_name + ")");
			}
			else
			{
				list.Add(new KeyValuePair<ItemDrop, int>(itemDrop, item2.Amount));
			}
		}
		return list;
	}

	public static List<KeyValuePair<ItemDrop, int>> GetRuneCost(ItemDrop.ItemData item, ItemRarity rarity, RuneActions operation)
	{
		List<KeyValuePair<ItemDrop, int>> list = new List<KeyValuePair<ItemDrop, int>>();
		List<ItemAmountConfig> runeCost = EnchantCostsHelper.GetRuneCost(item, rarity, operation);
		if (runeCost == null)
		{
			return list;
		}
		foreach (ItemAmountConfig item2 in runeCost)
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(item2.Item);
			ItemDrop itemDrop = ((itemPrefab != null) ? itemPrefab.GetComponent<ItemDrop>() : null);
			if (itemDrop == null)
			{
				EpicLoot.LogWarning("Tried to add unknown item (" + item2.Item + ") to rune cost for item (" + item.m_shared.m_name + ")");
			}
			else
			{
				list.Add(new KeyValuePair<ItemDrop, int>(itemDrop, item2.Amount));
			}
		}
		return list;
	}

	public static Heightmap.Biome GetBiomeFromUnidentifiedItem(ItemDrop.ItemData item)
	{
		if (!BiomeDataManager.TryResolve(item.m_dropPrefab.name.Split(new char[1] { '_' })[0], out var biome))
		{
			return Heightmap.Biome.None;
		}
		return biome;
	}
}
