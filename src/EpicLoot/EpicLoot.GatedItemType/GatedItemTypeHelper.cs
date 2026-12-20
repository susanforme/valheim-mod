using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using EpicLoot.Adventure.Feature;
using EpicLoot.Biomes;
using EpicLoot.General;
using Jotunn.Managers;
using Newtonsoft.Json;
using UnityEngine;

namespace EpicLoot.GatedItemType;

public static class GatedItemTypeHelper
{
	public static ItemInfoConfig GatedConfig;

	public static Dictionary<string, Dictionary<string, List<string>>> ItemsByTypeAndBoss = new Dictionary<string, Dictionary<string, List<string>>>();

	public static Dictionary<string, GatedItemDetails> AllItemsWithDetails = new Dictionary<string, GatedItemDetails>();

	public static Dictionary<string, Fallback> FallbackByType = new Dictionary<string, Fallback>();

	public static List<Heightmap.Biome> BiomesInOrder = new List<Heightmap.Biome>();

	public static Dictionary<Heightmap.Biome, List<string>> BiomesToBossKeys = new Dictionary<Heightmap.Biome, List<string>>();

	public static string RollingDefeatKey;

	private static Dictionary<string, string> _shippedTypeFallbacks;

	public static bool IsSocketable(ItemDrop.ItemData item)
	{
		if (item != null)
		{
			if (!(item.m_dropPrefab == null) && AllItemsWithDetails.TryGetValue(item.m_dropPrefab.name, out var value))
			{
				return value.Socketable;
			}
			return true;
		}
		return false;
	}

	private static void RestoreMissingTypeFallbacks(ItemInfoConfig config)
	{
		if (_shippedTypeFallbacks == null)
		{
			_shippedTypeFallbacks = new Dictionary<string, string>();
			try
			{
				foreach (ItemTypeInfo item in JsonConvert.DeserializeObject<ItemInfoConfig>(EpicLoot.ReadEmbeddedResourceFile("EpicLoot.config.iteminfo.json"))?.ItemInfo ?? new List<ItemTypeInfo>())
				{
					if (item != null && item.Type != null && !string.IsNullOrEmpty(item.Fallback))
					{
						_shippedTypeFallbacks[item.Type] = item.Fallback;
					}
				}
			}
			catch (Exception ex)
			{
				EpicLoot.LogWarning("Could not read the shipped iteminfo.json to restore type fallbacks: " + ex.Message);
			}
		}
		int num = 0;
		foreach (ItemTypeInfo item2 in config.ItemInfo)
		{
			if (item2 != null && item2.Type != null && item2.Fallback == null && _shippedTypeFallbacks.TryGetValue(item2.Type, out var value))
			{
				item2.Fallback = value;
				num++;
			}
		}
		if (num > 0)
		{
			EpicLoot.LogWarningForce($"iteminfo.json had no \"Fallback\" for {num} categories; using the shipped ones.");
		}
	}

	public static void Initialize(ItemInfoConfig config)
	{
		if (config == null)
		{
			EpicLoot.LogWarning("GatedItemTypeHelper.Initialize called with a null config; keeping the currently loaded item info.");
			return;
		}
		GatedConfig = config;
		ItemsByTypeAndBoss.Clear();
		AllItemsWithDetails.Clear();
		FallbackByType.Clear();
		BiomesInOrder.Clear();
		BiomesToBossKeys.Clear();
		int num = 0;
		RestoreMissingTypeFallbacks(config);
		foreach (ItemTypeInfo item in config.ItemInfo)
		{
			if (!FallbackByType.ContainsKey(item.Type))
			{
				FallbackByType.Add(item.Type, new Fallback
				{
					Type = item.Fallback,
					Item = (LootDenyList.IsDenied(item.ItemFallback) ? null : item.ItemFallback)
				});
			}
			Dictionary<string, List<string>> dictionary = new Dictionary<string, List<string>>();
			foreach (KeyValuePair<string, List<string>> item2 in item.ItemsByBoss)
			{
				List<string> list = new List<string>(item2.Value.Count);
				foreach (string item3 in item2.Value)
				{
					if (LootDenyList.IsDenied(item3))
					{
						num++;
					}
					else
					{
						list.Add(item3);
					}
				}
				if (dictionary.ContainsKey(item2.Key))
				{
					EpicLoot.Log("Merging [" + item2.Key + "] entries, duplicates will be removed.");
					dictionary[item2.Key] = dictionary[item2.Key].Union(list).ToList();
				}
				else
				{
					dictionary.Add(item2.Key, list);
				}
				foreach (string item4 in list)
				{
					if (AllItemsWithDetails.ContainsKey(item4))
					{
						List<string> requiredBosses = AllItemsWithDetails[item4].RequiredBosses;
						if (!requiredBosses.Contains(item2.Key))
						{
							EpicLoot.Log(item4 + " already registered, merging boss keys.");
							requiredBosses.Add(item2.Key);
						}
						AllItemsWithDetails[item4].RequiredBosses = requiredBosses;
					}
					else
					{
						AllItemsWithDetails.Add(item4, new GatedItemDetails
						{
							Type = item.Type,
							Enchantable = item.Enchantable,
							Socketable = item.Socketable,
							RequiredBosses = new List<string> { item2.Key }
						});
					}
				}
			}
			if (!ItemsByTypeAndBoss.ContainsKey(item.Type))
			{
				ItemsByTypeAndBoss.Add(item.Type, dictionary);
			}
		}
		RebuildBiomeOrder();
		if (num > 0)
		{
			EpicLoot.LogWarning($"iteminfo.json lists {num} denied prop item entries (see LootDenyList). " + "They were left out of the gated item pools and will never be picked.");
		}
		EpicLoot.Log($"Gated items configured, total registered: {AllItemsWithDetails.Keys.Count}");
	}

	public static void RebuildBiomeOrder()
	{
		BiomesInOrder.Clear();
		BiomesToBossKeys.Clear();
		BiomesInOrder.Add(Heightmap.Biome.None);
		BiomesToBossKeys.Add(Heightmap.Biome.None, new List<string>());
		foreach (BiomeDefinition item in BiomeDataManager.BiomesInOrder)
		{
			if (!BiomesToBossKeys.ContainsKey(item.Biome))
			{
				BiomesInOrder.Add(item.Biome);
				BiomesToBossKeys.Add(item.Biome, new List<string>(item.BossDefeatedKeys));
			}
		}
	}

	public static void OnBiomeDataChanged()
	{
		if (GatedConfig != null)
		{
			RebuildBiomeOrder();
		}
	}

	public static ItemInfoConfig GetCFG()
	{
		return GatedConfig;
	}

	public static string GetGatedItemFromType(string itemType, GatedItemTypeMode mode, HashSet<string> currentSelected, List<string> validBosses, bool allowDuplicate = false, bool allowTypeFallback = false, bool allowItemFallback = false)
	{
		return GetGatedItemFromType(itemType, mode, currentSelected, validBosses, allowDuplicate, allowTypeFallback, allowItemFallback, null);
	}

	public static string GetGatedItemFromType(string itemType, GatedItemTypeMode mode, HashSet<string> currentSelected, List<string> validBosses, bool allowDuplicate, bool allowTypeFallback, bool allowItemFallback, System.Random random)
	{
		if (LootDenyList.IsToolCategory(itemType)) return null;
		if (validBosses.Count == 0)
		{
			if (!FallbackByType.TryGetValue(itemType, out var value))
			{
				return null;
			}
			return LootDenyList.ManualOnly(value.Item) ? null : value.Item;
		}
		if (!ItemsByTypeAndBoss.ContainsKey(itemType))
		{
			return null;
		}
		string text = null;
		foreach (string validBoss in validBosses)
		{
			text = GetGatedItemFromBossTier(itemType, validBoss, currentSelected, mode, new HashSet<string>(), random, allowTypeFallback, allowDuplicate);
			if (text != null)
			{
				return text;
			}
		}
		if (allowItemFallback)
		{
			if (!FallbackByType.TryGetValue(itemType, out var value2))
			{
				return null;
			}
			return LootDenyList.ManualOnly(value2.Item) ? null : value2.Item;
		}
		return null;
	}

	private static string GetGatedItemFromBossTier(string itemType, string boss, HashSet<string> currentSelected, GatedItemTypeMode mode, HashSet<string> typesSearched, System.Random random, bool allowFallback = true, bool allowDuplicate = false)
	{
		if (ItemsByTypeAndBoss[itemType].ContainsKey(boss))
		{
			foreach (string item in ItemsByTypeAndBoss[itemType][boss].shuffleList(random))
			{
				if (!LootDenyList.ManualOnly(item) && !CheckIfItemNeedsGate(mode, item) && (allowDuplicate || !currentSelected.Contains(item)))
				{
					return item;
				}
			}
		}
		if (allowFallback && FallbackByType.ContainsKey(itemType))
		{
			typesSearched.Add(itemType);
			Fallback fallback = FallbackByType[itemType];
			if (!fallback.Type.IsNullOrWhiteSpace() && !typesSearched.Contains(fallback.Type))
			{
				return GetGatedItemFromBossTier(fallback.Type, boss, currentSelected, mode, typesSearched, random, allowFallback: false, allowDuplicate: true);
			}
		}
		return null;
	}

	public static string GetGatedItemNameFromItemOrType(string itemOrType, GatedItemTypeMode gatedMode)
	{
		using (GradualUnlock.RollFor(gatedMode))
		{
			return ResolveGatedItemName(itemOrType, gatedMode);
		}
	}

	private static string ResolveGatedItemName(string itemOrType, GatedItemTypeMode gatedMode)
	{
		if (string.IsNullOrEmpty(itemOrType))
		{
			return null;
		}
		if (LootDenyList.IsDenied(itemOrType) || LootDenyList.ManualOnly(itemOrType))
		{
			return null;
		}
		string itemType = itemOrType;
		List<string> requiredBosses = null;
		if (LootRoller.LootSetContainsEntry(itemOrType))
		{
			List<LootTable> fullyResolvedLootTable = LootRoller.GetFullyResolvedLootTable(itemOrType);
			List<string> list = new List<string>();
			foreach (LootTable item in fullyResolvedLootTable)
			{
				list.AddRange(from x in LootRoller.GetLevelOneLoot(item)
					select x.Item into x
					where !LootDenyList.IsDenied(x) && !LootDenyList.ManualOnly(x)
					select x);
			}
			if (list.Count == 0)
			{
				return null;
			}
			string text = list[UnityEngine.Random.Range(0, list.Count)];
			if (!CheckIfItemNeedsGate(gatedMode, text, out var itemGatingDetails))
			{
				return text;
			}
			if (itemGatingDetails == null)
			{
				return null;
			}
			itemType = itemGatingDetails.Type;
			requiredBosses = itemGatingDetails.RequiredBosses;
		}
		if (!ItemsByTypeAndBoss.ContainsKey(itemOrType))
		{
			if (gatedMode == GatedItemTypeMode.Unlimited)
			{
				return itemOrType;
			}
			if (!CheckIfItemNeedsGate(gatedMode, itemOrType, out var itemGatingDetails2))
			{
				return itemOrType;
			}
			if (itemGatingDetails2 == null)
			{
				return null;
			}
			itemType = itemGatingDetails2.Type;
			requiredBosses = itemGatingDetails2.RequiredBosses;
		}
		List<string> validBosses = DetermineValidBosses(gatedMode, lowestFirst: false, requiredBosses);
		return GetGatedItemFromType(itemType, gatedMode, new HashSet<string>(), validBosses, allowDuplicate: true, allowTypeFallback: true, allowItemFallback: true);
	}

	public static List<string> DetermineValidBosses(GatedItemTypeMode mode, bool lowestFirst = true, List<string> requiredBosses = null)
	{
		List<string> list = new List<string>();
		if (BiomesInOrder == null || BiomesInOrder.Count == 0)
		{
			return list;
		}
		int num = 0;
		if (requiredBosses != null && requiredBosses.Count > 0)
		{
			for (int num2 = BiomesInOrder.Count - 1; num2 >= 0; num2--)
			{
				Heightmap.Biome key = BiomesInOrder[num2];
				if (BiomesToBossKeys.ContainsKey(key))
				{
					List<string> list2 = BiomesToBossKeys[key];
					foreach (string requiredBoss in requiredBosses)
					{
						if (!requiredBoss.IsNullOrWhiteSpace() && list2.Contains(requiredBoss))
						{
							num = num2;
							num2 = -1;
						}
					}
				}
			}
		}
		else
		{
			num = BiomesInOrder.Count - 1;
		}
		if (mode == GatedItemTypeMode.Unlimited || mode == GatedItemTypeMode.PlayerMustKnowRecipe || mode == GatedItemTypeMode.PlayerMustHaveCraftedItem)
		{
			foreach (Heightmap.Biome item in BiomesInOrder.GetRange(0, num + 1))
			{
				if (BiomesToBossKeys.ContainsKey(item))
				{
					list.AddRange(BiomesToBossKeys[item]);
				}
			}
		}
		else
		{
			bool flag = mode == GatedItemTypeMode.BossKillUnlocksNextBiomeItems;
			for (int i = 0; i <= num; i++)
			{
				bool flag2 = false;
				Heightmap.Biome key2 = BiomesInOrder[i];
				if (!BiomesToBossKeys.ContainsKey(key2))
				{
					continue;
				}
				List<string> list3 = BiomesToBossKeys[key2];
				if (flag && mode == GatedItemTypeMode.BossKillUnlocksNextBiomeItems)
				{
					flag2 = true;
				}
				bool flag3 = true;
				foreach (string item2 in list3)
				{
					bool flag4 = HasBossKey(item2);
					if (flag4 | flag2)
					{
						list.Add(item2);
					}
					if (!flag4)
					{
						flag3 = false;
					}
				}
				flag = flag3;
			}
		}
		if (list.Count > 0)
		{
			list = list.Distinct().ToList();
			if (!lowestFirst)
			{
				list.Reverse();
			}
		}
		return list;
	}

	private static bool CheckIfItemNeedsGate(GatedItemTypeMode mode, string itemName, out GatedItemDetails itemGatingDetails)
	{
		AllItemsWithDetails.TryGetValue(itemName, out itemGatingDetails);
		if (itemGatingDetails == null)
		{
			EpicLoot.Log("Item " + itemName + " was not found in the iteminfo configuration, gating not evaluated. Item will be allowed to drop.");
			return false;
		}
		return CheckIfItemNeedsGate(mode, itemName);
	}

	private static bool CheckIfItemNeedsGate(GatedItemTypeMode mode, string itemName)
	{
		switch (mode)
		{
		case GatedItemTypeMode.Unlimited:
			return false;
		case GatedItemTypeMode.PlayerMustKnowRecipe:
		{
			string itemName2 = GetItemName(itemName);
			return Player.m_localPlayer == null || !Player.m_localPlayer.IsRecipeKnown(itemName2);
		}
		case GatedItemTypeMode.PlayerMustHaveCraftedItem:
		{
			string itemName2 = GetItemName(itemName);
			return Player.m_localPlayer == null || !Player.m_localPlayer.m_knownMaterial.Contains(itemName2);
		}
		case GatedItemTypeMode.BossKillUnlocksCurrentBiomeItems:
		case GatedItemTypeMode.BossKillUnlocksNextBiomeItems:
			return CheckGateBossKill(itemName, mode);
		case GatedItemTypeMode.CurrentBiomeGradualUnlock:
		{
			AllItemsWithDetails.TryGetValue(itemName, out var value);
			if (!CheckGateBossKill(itemName, mode))
			{
				return !GradualUnlock.IsItemTierOpen(value);
			}
			return true;
		}
		default:
			return true;
		}
	}

	private static bool CheckGateBossKill(string itemName, GatedItemTypeMode mode)
	{
		AllItemsWithDetails.TryGetValue(itemName, out var value);
		if (value == null || value.RequiredBosses == null)
		{
			return false;
		}
		foreach (string requiredBoss in value.RequiredBosses)
		{
			string bossKeyForMode = GetBossKeyForMode(requiredBoss, mode);
			if (!string.IsNullOrEmpty(bossKeyForMode) && !HasBossKey(bossKeyForMode))
			{
				return true;
			}
		}
		return false;
	}

	private static bool HasBossKey(string key)
	{
		if (key == "none") return true;
		if (!ZoneSystem.instance || !ZoneSystem.instance.GetGlobalKey(key))
		{
			if (!string.IsNullOrEmpty(RollingDefeatKey))
			{
				return string.Equals(key, RollingDefeatKey, StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}
		return true;
	}

	private static bool HasAllBossKeysForBiome(Heightmap.Biome biome)
	{
		if (!BiomesToBossKeys.ContainsKey(biome))
		{
			return true;
		}
		foreach (string item in BiomesToBossKeys[biome])
		{
			if (!HasBossKey(item))
			{
				return false;
			}
		}
		return true;
	}

	private static string GetBossKeyForMode(string bossKey, GatedItemTypeMode mode)
	{
		if (bossKey != null && mode == GatedItemTypeMode.BossKillUnlocksNextBiomeItems)
		{
			string prevBossKey = Bosses.GetPrevBossKey(bossKey);
			if (prevBossKey != null)
			{
				return prevBossKey;
			}
		}
		return bossKey;
	}

	public static bool UsesBossBiomeCap(GatedItemTypeMode mode)
	{
		if (mode != GatedItemTypeMode.Unlimited && mode != GatedItemTypeMode.PlayerMustKnowRecipe)
		{
			return mode != GatedItemTypeMode.PlayerMustHaveCraftedItem;
		}
		return false;
	}

	public static bool IsItemAvailableUngated(string itemName, GatedItemTypeMode mode)
	{
		if (string.IsNullOrEmpty(itemName) || LootDenyList.IsDenied(itemName))
		{
			return false;
		}
		using (GradualUnlock.PossibleFor(mode))
		{
			GatedItemDetails itemGatingDetails;
			return mode == GatedItemTypeMode.Unlimited || !CheckIfItemNeedsGate(mode, itemName, out itemGatingDetails);
		}
	}

	public static Heightmap.Biome GetCurrentOrLowerBiomeByDefeatedBossSettings(Heightmap.Biome biome, GatedItemTypeMode mode)
	{
		if (!BiomesInOrder.Contains(biome))
		{
			return biome;
		}
		if (!UsesBossBiomeCap(mode))
		{
			return biome;
		}
		Heightmap.Biome biome2 = GetHighestDefeatedBiome(biome);
		if (mode == GatedItemTypeMode.BossKillUnlocksNextBiomeItems)
		{
			int index = Math.Min(BiomesInOrder.IndexOf(biome2) + 1, BiomesInOrder.IndexOf(biome));
			biome2 = BiomesInOrder[index];
		}
		return biome2;
	}

	private static Heightmap.Biome GetHighestDefeatedBiome(Heightmap.Biome startBiome)
	{
		for (int num = BiomesInOrder.IndexOf(startBiome); num >= 0; num--)
		{
			Heightmap.Biome biome = BiomesInOrder[num];
			if (HasAllBossKeysForBiome(biome))
			{
				return biome;
			}
		}
		return Heightmap.Biome.None;
	}

	private static string GetItemName(string item)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab(item);
		if (prefab == null)
		{
			EpicLoot.LogError("Tried to get gated itemID (" + item + ") but there is no prefab with that ID!");
			return null;
		}
		ItemDrop component = prefab.GetComponent<ItemDrop>();
		if (component == null)
		{
			EpicLoot.LogError("Tried to get gated itemID (" + item + ") but its prefab has no ItemDrop component!");
			return null;
		}
		return component.m_itemData.m_shared.m_name;
	}
}
