using System;
using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot_UnityLib;

public static class EnchantingTableUpgrades
{
	public static EnchantingUpgradesConfig Config;

	public static void InitializeConfig(EnchantingUpgradesConfig config)
	{
		EnsureStorageDefaults(config);
		Config = config;
	}

	private static void EnsureStorageDefaults(EnchantingUpgradesConfig config)
	{
		if (config != null)
		{
			if (config.DefaultFeatureLevels != null && !config.DefaultFeatureLevels.ContainsKey(EnchantingFeature.Storage))
			{
				config.DefaultFeatureLevels[EnchantingFeature.Storage] = -1;
			}
			if (config.MaximumFeatureLevels != null && !config.MaximumFeatureLevels.ContainsKey(EnchantingFeature.Storage))
			{
				config.MaximumFeatureLevels[EnchantingFeature.Storage] = 7;
			}
			if (config.UpgradeCosts != null && config.UpgradeCosts.Storage == null)
			{
				config.UpgradeCosts.Storage = new List<List<ItemAmount>>
				{
					Costs(("FineWood", 20), ("Resin", 10), ("Coins", 50)),
					Costs(("Bronze", 4), ("FineWood", 20)),
					Costs(("Iron", 4), ("ElderBark", 20), ("IronBountyToken", 5)),
					Costs(("Silver", 4), ("Crystal", 10), ("IronBountyToken", 10)),
					Costs(("BlackMetal", 30), ("LinenThread", 20)),
					Costs(("BlackCore", 3), ("Eitr", 10), ("YggdrasilWood", 20)),
					Costs(("MoltenCore", 3), ("FlametalNew", 10), ("Blackwood", 20)),
					Costs(("FrostCore", 3), ("Gold", 10), ("Frostwood", 20))
				};
			}
			if (config.UpgradeValues != null && config.UpgradeValues.Storage == null)
			{
				config.UpgradeValues.Storage = new List<float[]>
				{
					new float[1] { 100f },
					new float[1] { 200f },
					new float[1] { 300f },
					new float[1] { 500f },
					new float[1] { 750f },
					new float[1] { 1000f },
					new float[1] { 2000f },
					new float[1]
				};
			}
		}
	}

	private static List<ItemAmount> Costs(params (string item, int amount)[] costs)
	{
		List<ItemAmount> list = new List<ItemAmount>(costs.Length);
		for (int i = 0; i < costs.Length; i++)
		{
			var (item, amount) = costs[i];
			list.Add(new ItemAmount
			{
				Item = item,
				Amount = amount
			});
		}
		return list;
	}

	public static EnchantingUpgradesConfig GetCFG()
	{
		return Config;
	}

	public static string GetFeatureName(EnchantingFeature feature)
	{
		return feature switch
		{
			EnchantingFeature.Sacrifice => "$mod_epicloot_sacrifice",
			EnchantingFeature.ConvertMaterials => "$mod_epicloot_convertmaterials",
			EnchantingFeature.Enchant => "$mod_epicloot_enchant",
			EnchantingFeature.Augment => "$mod_epicloot_augment",
			EnchantingFeature.Disenchant => "$mod_epicloot_disenchant",
			EnchantingFeature.Rune => "$mod_epicloot_runemanagement",
			EnchantingFeature.Storage => "$mod_epicloot_storage",
			_ => "",
		};
	}

	public static string GetFeatureDescription(EnchantingFeature feature)
	{
		return feature switch
		{
			EnchantingFeature.Sacrifice => "$mod_epicloot_featureinfo_sacrifice",
			EnchantingFeature.ConvertMaterials => "$mod_epicloot_featureinfo_convertmaterials",
			EnchantingFeature.Enchant => "$mod_epicloot_featureinfo_enchant",
			EnchantingFeature.Augment => "$mod_epicloot_featureinfo_augment",
			EnchantingFeature.Disenchant => "$mod_epicloot_featureinfo_disenchant",
			EnchantingFeature.Rune => "$mod_epicloot_featureinfo_runes",
			EnchantingFeature.Storage => "$mod_epicloot_featureinfo_storage",
			_ => "",
		};
	}

	public static string GetFeatureUpgradeLevelDescription(EnchantingTable table, EnchantingFeature feature, int level)
	{
		string text = feature switch
		{
			EnchantingFeature.Sacrifice => "$mod_epicloot_featureupgrade_sacrifice",
			EnchantingFeature.ConvertMaterials => "$mod_epicloot_featureupgrade_convertmaterials",
			EnchantingFeature.Enchant => "$mod_epicloot_featureupgrade_enchant",
			EnchantingFeature.Augment => "$mod_epicloot_featureupgrade_augment",
			EnchantingFeature.Disenchant => "$mod_epicloot_featureupgrade_disenchant",
			EnchantingFeature.Rune => "$mod_epicloot_featureupgrade_runes",
			EnchantingFeature.Storage => "$mod_epicloot_featureupgrade_storage",
			_ => "",
		};
		Tuple<float, float> featureValue = table.GetFeatureValue(feature, level);
		if (feature == EnchantingFeature.Storage && !(featureValue.Item1 > 0f))
		{
			return Localization.instance.Localize("$mod_epicloot_featureupgrade_storage_unlimited");
		}
		return Localization.instance.Localize(text, featureValue.Item1.ToString(), featureValue.Item2.ToString());
	}

	public static int GetFeatureMaxLevel(EnchantingFeature feature)
	{
		if (!Config.MaximumFeatureLevels.TryGetValue(feature, out var value))
		{
			return 1;
		}
		return value;
	}

	public static List<InventoryItemListElement> GetUpgradeCost(EnchantingFeature feature, int level)
	{
		List<InventoryItemListElement> list = new List<InventoryItemListElement>();
		List<List<ItemAmount>> list2 = feature switch
		{
			EnchantingFeature.Sacrifice => Config.UpgradeCosts.Sacrifice,
			EnchantingFeature.ConvertMaterials => Config.UpgradeCosts.ConvertMaterials,
			EnchantingFeature.Enchant => Config.UpgradeCosts.Enchant,
			EnchantingFeature.Augment => Config.UpgradeCosts.Augment,
			EnchantingFeature.Disenchant => Config.UpgradeCosts.Disenchant,
			EnchantingFeature.Rune => Config.UpgradeCosts.Rune,
			EnchantingFeature.Storage => Config.UpgradeCosts.Storage,
			_ => throw new ArgumentOutOfRangeException("feature", feature, null),
		};
		if (list2 == null)
		{
			return list;
		}
		if (level < 0 || level >= list2.Count)
		{
			Debug.LogWarning("[EpicLoot] Warning: tried to get enchanting feature upgrade cost for " + $"level that does not exist ({feature}, {level})");
			return list;
		}
		List<ItemAmount> list3 = list2[level];
		if (list3 == null)
		{
			return list;
		}
		foreach (ItemAmount item in list3)
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(item.Item);
			if (itemPrefab == null)
			{
				Debug.LogWarning("[EpicLoot] Tried to add unknown item (" + item.Item + ") " + $"to upgrade cost for feature ({feature}, {level})");
				continue;
			}
			ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
			if (component == null)
			{
				Debug.LogWarning("[EpicLoot] Tried to add item without ItemDrop (" + item.Item + ") " + $"to upgrade cost for feature ({feature}, {level})");
				continue;
			}
			ItemDrop.ItemData itemData = component.m_itemData.Clone();
			itemData.m_dropPrefab = itemPrefab;
			itemData.m_stack = item.Amount;
			list.Add(new InventoryItemListElement
			{
				Item = itemData
			});
		}
		return list;
	}
}
