using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot.Biomes;
using EpicLoot.CraftingV2;
using EpicLoot.GatedItemType;
using EpicLoot.ShardStones;
using EpicLoot_UnityLib;
using UnityEngine;

namespace EpicLoot.Crafting;

public static class EnchantCostsHelper
{
	public static EnchantingCostsConfig Config = new EnchantingCostsConfig();

	public static HashSet<string> DeprecatedMagicEffects = new HashSet<string>
	{
		MagicEffectType.AddSpiritResistancePercentage,
		MagicEffectType.AddChoppingResistancePercentage
	};

	public static event Action? OnSetupEnchantingCosts;

	public static void Initialize(EnchantingCostsConfig config)
	{
		if (config == null)
		{
			EpicLoot.LogWarning("Enchanting costs config was null, keeping the previous config.");
			return;
		}
		Config = config;
		EnsureShardStoneSacrificeProducts();
		EnsureRuneSetCosts();
		OnSetupEnchantingCosts?.Invoke();
	}

	private static void EnsureRuneSetCosts()
	{
		EnchantingCostsConfig config = Config;
		if (config.RuneSetExtractCosts == null)
		{
			config.RuneSetExtractCosts = new List<RuneCostConfig>();
		}
		config = Config;
		if (config.RuneSetEtchCosts == null)
		{
			config.RuneSetEtchCosts = new List<RuneCostConfig>();
		}
		int[] array = new int[6] { 5, 8, 12, 3, 5, 8 };
		int[] array2 = new int[6] { 8, 12, 16, 5, 8, 12 };
		ItemRarity[] all = Rarities.All;
		foreach (ItemRarity itemRarity in all)
		{
			ItemRarity tier = itemRarity;
			string item = ((itemRarity < ItemRarity.Legendary) ? "IronBountyToken" : "GoldBountyToken");
			if (!Config.RuneSetExtractCosts.Exists((RuneCostConfig x) => x != null && x.Rarity == tier))
			{
				Config.RuneSetExtractCosts.Add(new RuneCostConfig
				{
					Rarity = itemRarity,
					Cost = new List<ItemAmountConfig>
					{
						new ItemAmountConfig
						{
							Item = $"Runestone{itemRarity}",
							Amount = 1
						},
						new ItemAmountConfig
						{
							Item = $"Dust{itemRarity}",
							Amount = 10
						},
						new ItemAmountConfig
						{
							Item = $"Shard{itemRarity}",
							Amount = 5
						},
						new ItemAmountConfig
						{
							Item = item,
							Amount = array[Math.Min((int)itemRarity, array.Length - 1)]
						}
					}
				});
			}
			if (!Config.RuneSetEtchCosts.Exists((RuneCostConfig x) => x != null && x.Rarity == tier))
			{
				Config.RuneSetEtchCosts.Add(new RuneCostConfig
				{
					Rarity = itemRarity,
					Cost = new List<ItemAmountConfig>
					{
						new ItemAmountConfig
						{
							Item = $"Essence{itemRarity}",
							Amount = 10
						},
						new ItemAmountConfig
						{
							Item = $"Reagent{itemRarity}",
							Amount = 10
						},
						new ItemAmountConfig
						{
							Item = item,
							Amount = array2[Math.Min((int)itemRarity, array2.Length - 1)]
						}
					}
				});
			}
		}
	}

	private static void EnsureShardStoneSacrificeProducts()
	{
		foreach (ItemRarity item in Enum.GetValues(typeof(ItemRarity)).Cast<ItemRarity>())
		{
			ItemRarity shardRarity = item;
			if (!Config.DisenchantProducts.Exists((DisenchantProductsConfig x) => x?.AmmoTypeSuffixes != null && x.AmmoTypeSuffixes.Contains(Shards.ShardIndicator) && x.Rarity == shardRarity))
			{
				Config.DisenchantProducts.Add(new DisenchantProductsConfig
				{
					IsMagic = true,
					Rarity = item,
					ItemTypes = new List<string> { ItemDrop.ItemData.ItemType.Material.ToString() },
					AmmoTypeSuffixes = new List<string> { Shards.ShardIndicator },
					Products = new List<ItemAmountConfig>
					{
						new ItemAmountConfig
						{
							Item = $"Dust{item}",
							Amount = 2
						},
						new ItemAmountConfig
						{
							Item = $"Reagent{item}",
							Amount = 2
						},
						new ItemAmountConfig
						{
							Item = $"Essence{item}",
							Amount = 2
						}
					}
				});
			}
		}
	}

	public static EnchantingCostsConfig GetCFG()
	{
		return Config;
	}

	public static List<ItemAmountConfig> GetSacrificeProducts(ItemDrop.ItemData item)
	{
		if (!API.SacrificeAllowed(item))
		{
			return null;
		}
		bool isMagic = item.IsMagic();
		bool isUnidentified = item.IsUnidentified();
		ItemDrop.ItemData.ItemType type = item.m_shared.m_itemType;
		string name = item.m_shared.m_name;
		string ammoType = item.m_shared.m_ammoType;
		DisenchantProductsConfig disenchantProductsConfig = null;
		int num = 0;
		foreach (DisenchantProductsConfig disenchantProduct in Config.DisenchantProducts)
		{
			List<string> ammoTypeSuffixes = disenchantProduct.AmmoTypeSuffixes;
			if (ammoTypeSuffixes == null || ammoTypeSuffixes.Count <= 0 || !Matches(disenchantProduct))
			{
				continue;
			}
			int num2 = 0;
			foreach (string ammoTypeSuffix in disenchantProduct.AmmoTypeSuffixes)
			{
				if (!string.IsNullOrEmpty(ammoTypeSuffix) && ammoType.EndsWith(ammoTypeSuffix) && ammoTypeSuffix.Length > num2)
				{
					num2 = ammoTypeSuffix.Length;
				}
			}
			if (num2 > num)
			{
				num = num2;
				disenchantProductsConfig = disenchantProduct;
			}
		}
		if (disenchantProductsConfig == null)
		{
			disenchantProductsConfig = Config.DisenchantProducts.Find((DisenchantProductsConfig x) =>
			{
				List<string> ammoTypeSuffixes2 = x.AmmoTypeSuffixes;
				return (ammoTypeSuffixes2 == null || ammoTypeSuffixes2.Count <= 0) && Matches(x);
			});
		}
		return disenchantProductsConfig?.Products;
		bool Matches(DisenchantProductsConfig x)
		{
			if (x.IsMagic != isMagic && !isUnidentified)
			{
				return false;
			}
			if (x.IsUnidentified != isUnidentified)
			{
				return false;
			}
			if ((isUnidentified | isMagic) && x.Rarity != item.GetRarity())
			{
				return false;
			}
			List<string> itemTypes = x.ItemTypes;
			if (itemTypes != null && itemTypes.Count > 0 && !x.ItemTypes.Contains(type.ToString()))
			{
				return false;
			}
			List<string> itemNames = x.ItemNames;
			if (itemNames != null && itemNames.Count > 0 && !x.ItemNames.Contains(name))
			{
				return false;
			}
			List<string> ammoTypeSuffixes2 = x.AmmoTypeSuffixes;
			if (ammoTypeSuffixes2 != null && ammoTypeSuffixes2.Count > 0 && (string.IsNullOrEmpty(ammoType) || !x.AmmoTypeSuffixes.Exists(ammoType.EndsWith)))
			{
				return false;
			}
			return true;
		}
	}

	public static List<ItemAmountConfig> GetSacrificeProducts(bool isMagic, ItemDrop.ItemData.ItemType type, ItemRarity rarity)
	{
		return Config.DisenchantProducts.Find((DisenchantProductsConfig x) =>
		{
			List<string> ammoTypeSuffixes = x.AmmoTypeSuffixes;
			if (ammoTypeSuffixes != null && ammoTypeSuffixes.Count > 0)
			{
				return false;
			}
			if (x.IsMagic && !isMagic)
			{
				return false;
			}
			if (isMagic && x.Rarity != rarity)
			{
				return false;
			}
			List<string> itemTypes = x.ItemTypes;
			return (itemTypes == null || itemTypes.Count <= 0 || x.ItemTypes.Contains(type.ToString())) ? true : false;
		})?.Products;
	}

	public static List<ItemAmountConfig> GetEnchantCost(ItemDrop.ItemData item, ItemRarity rarity)
	{
		ItemDrop.ItemData.ItemType type = item.m_shared.m_itemType;
		return Config.EnchantCosts.Find((EnchantCostConfig x) =>
		{
			if (x.Rarity != rarity)
			{
				return false;
			}
			List<string> itemTypes = x.ItemTypes;
			return (itemTypes == null || itemTypes.Count <= 0 || x.ItemTypes.Contains(type.ToString())) ? true : false;
		})?.Cost;
	}

	public static bool TryGetForBiome<T>(Dictionary<string, T> byBiome, Heightmap.Biome biome, out T value)
	{
		value = default;
		if (byBiome == null)
		{
			return false;
		}
		foreach (KeyValuePair<string, T> item in byBiome)
		{
			if (BiomeDataManager.TryResolve(item.Key, out var biome2) && biome2 == biome)
			{
				value = item.Value;
				return true;
			}
		}
		return false;
	}

	public static bool TryGetForBiomeOrLower<T>(Dictionary<string, T> byBiome, Heightmap.Biome biome, out T value, out Heightmap.Biome resolvedBiome)
	{
		resolvedBiome = biome;
		if (TryGetForBiome(byBiome, biome, out value))
		{
			return true;
		}
		List<Heightmap.Biome> biomesInOrder = GatedItemTypeHelper.BiomesInOrder;
		int num = biomesInOrder.IndexOf(biome);
		if (num < 0)
		{
			num = Math.Min(1, biomesInOrder.Count);
		}
		for (int num2 = num - 1; num2 >= 0; num2--)
		{
			if (TryGetForBiome(byBiome, biomesInOrder[num2], out value))
			{
				resolvedBiome = biomesInOrder[num2];
				return true;
			}
		}
		return false;
	}

	public static List<ItemAmountConfig> GetIdentifyCosts(string category, ItemRarity rarity, Heightmap.Biome biome)
	{
		List<ItemAmountConfig> list = new List<ItemAmountConfig>();
		if (TryGetForBiomeOrLower(Config.IdentifyCosts, biome, out var value, out var _) && value.CostByRarity.TryGetValue(rarity, out var value2))
		{
			list.AddRange(value2);
		}
		else
		{
			EpicLoot.LogWarning($"No identify costs configured for biome {BiomeDataManager.GetName(biome)} and rarity {rarity}.");
		}
		if (Config.IdentifyTypes.TryGetValue(category, out var value3))
		{
			list.AddRange(value3.Costs);
		}
		else
		{
			EpicLoot.LogWarning("No identify type configured for category " + category + ".");
		}
		return list;
	}

	public static Dictionary<string, string> GetIdentificationCategories()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		foreach (KeyValuePair<string, IdentifyTypeConfig> identifyType in Config.IdentifyTypes)
		{
			dictionary.Add(identifyType.Key, identifyType.Value.Localization);
		}
		return dictionary;
	}

	public static List<ItemAmountConfig> GetRuneCost(ItemDrop.ItemData item, ItemRarity rarity, RuneActions operation)
	{
		bool typecheck = item != null;
		ItemDrop.ItemData.ItemType itemtype = ItemDrop.ItemData.ItemType.None;
		if (item != null)
		{
			itemtype = item.m_shared.m_itemType;
		}
		List<RuneCostConfig> list = null;
		switch (operation)
		{
		case RuneActions.Extract:
			list = Config.RuneExtractCosts;
			break;
		case RuneActions.Etch:
			list = Config.RuneEtchCosts;
			break;
		case RuneActions.SetExtract:
			list = Config.RuneSetExtractCosts;
			break;
		case RuneActions.SetEtch:
			list = Config.RuneSetEtchCosts;
			break;
		}
		RuneCostConfig runeCostConfig = (list ?? new List<RuneCostConfig>()).Find((RuneCostConfig x) =>
		{
			if (x == null || x.Rarity != rarity)
			{
				return false;
			}
			List<string> itemTypes = x.ItemTypes;
			return (!((itemTypes != null && itemTypes.Count > 0) & typecheck) || x.ItemTypes.Contains(itemtype.ToString())) ? true : false;
		});
		if (runeCostConfig == null)
		{
			EpicLoot.LogWarning($"Could not find rune cost data for {rarity} {operation}");
			return new List<ItemAmountConfig>();
		}
		return runeCostConfig?.Cost;
	}

	public static List<ItemAmountConfig> GetAugmentCost(ItemDrop.ItemData item, ItemRarity rarity, int recipeEffectIndex)
	{
		if (EffectIsDeprecated(item, recipeEffectIndex))
		{
			return new List<ItemAmountConfig>();
		}
		ItemDrop.ItemData.ItemType type = item.m_shared.m_itemType;
		AugmentCostConfig augmentCostConfig = Config.AugmentCosts.Find((AugmentCostConfig x) =>
		{
			if (x.Rarity != rarity)
			{
				return false;
			}
			List<string> itemTypes = x.ItemTypes;
			return (itemTypes == null || itemTypes.Count <= 0 || x.ItemTypes.Contains(type.ToString())) ? true : false;
		});
		if (augmentCostConfig != null && !item.GetMagicItem().IsEffectAugmented(recipeEffectIndex))
		{
			List<ItemAmountConfig> list = augmentCostConfig.Cost.ToList();
			ItemAmountConfig reAugmentCost = GetReAugmentCost(item, recipeEffectIndex);
			if (reAugmentCost != null)
			{
				list.Add(reAugmentCost);
			}
			return list;
		}
		return augmentCostConfig?.Cost;
	}

	public static ItemAmountConfig GetReAugmentCost(ItemDrop.ItemData item, int indexToAugment)
	{
		if (EffectIsDeprecated(item, indexToAugment))
		{
			return null;
		}
		MagicItem magicItem = item.GetMagicItem();
		if (magicItem == null)
		{
			return null;
		}
		int augmentCount = magicItem.GetAugmentCount();
		if (augmentCount == 0)
		{
			return null;
		}
		Tuple<float, float> featureCurrentValue = EnchantingTableUI.instance.SourceTable.GetFeatureCurrentValue(EnchantingFeature.Augment);
		float value = (float.IsNaN(featureCurrentValue.Item2) ? 0f : (featureCurrentValue.Item2 / 100f));
		int index = Mathf.Clamp(augmentCount - 1, 0, Config.ReAugmentCosts.Count - 1);
		ItemAmountConfig itemAmountConfig = Config.ReAugmentCosts[index];
		return new ItemAmountConfig
		{
			Item = itemAmountConfig.Item,
			Amount = Mathf.CeilToInt((float)itemAmountConfig.Amount * (1f - Mathf.Clamp01(value)))
		};
	}

	public static bool EffectIsDeprecated(ItemDrop.ItemData item, int effectIndex)
	{
		List<MagicItemEffect> list = item?.GetMagicItem()?.GetEffects();
		if (list != null && effectIndex >= 0 && effectIndex < list.Count)
		{
			return EffectIsDeprecated(list[effectIndex].EffectType);
		}
		return false;
	}

	public static bool EffectIsDeprecated(string effectType)
	{
		return DeprecatedMagicEffects.Contains(effectType);
	}

	public static bool EffectIsDeprecated(MagicItemEffectDefinition def)
	{
		return DeprecatedMagicEffects.Contains(def.Type);
	}
}
