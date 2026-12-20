using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot.Adventure;
using EpicLoot.Config;
using EpicLoot.Crafting;
using EpicLoot.GatedItemType;
using Jotunn.Managers;
using Newtonsoft.Json;
using UnityEngine;

namespace EpicLoot.Magic;

public static class AutoAddEnchantableItems
{
	public class AutoSorterConfiguration
	{
		public Dictionary<string, List<string>> UncraftableItemsAlwaysAllowed = new Dictionary<string, List<string>>();

		public Dictionary<string, List<string>> LootSetsToItemCategories = new Dictionary<string, List<string>>();

		public Dictionary<string, SortingData> BiomeSorterData = new Dictionary<string, SortingData>();

		public Dictionary<string, List<float>> TierRarityProbabilities = new Dictionary<string, List<float>>();

		public Dictionary<string, int> VendorCostByBiomeKey = new Dictionary<string, int>();

		[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
		public CreatureSorterConfig CreatureSorter;
	}

	public class SortingData
	{
		public string Tier { get; set; } = "Tier0";

		public string BossKey { get; set; } = NONE;

		public List<string> BiomeMaterials { get; set; } = new List<string>();

		public List<string> BiomeSpecificCraftingStations { get; set; } = new List<string>();

		[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
		public CreatureLadder Creatures { get; set; }
	}

	private sealed class BiomeSorting
	{
		public string BossKey;

		public HashSet<string> Stations;

		public HashSet<string> Materials;
	}

	private sealed class PassLookups
	{
		public readonly PackEquipment Packs = new();

		public readonly Dictionary<string, Recipe> RecipesByItem = new Dictionary<string, Recipe>(StringComparer.Ordinal);

		public readonly List<BiomeSorting> BiomesHighestFirst = BiomesHighestFirstFromConfig();

		public readonly Dictionary<string, string> UncraftableKeys = new Dictionary<string, string>(StringComparer.Ordinal);

		public readonly HashSet<string> RestrictedItems = new HashSet<string>(LootRoller.Config?.RestrictedItems ?? new List<string>(), StringComparer.Ordinal);

		public PassLookups()
		{
			foreach (Recipe item in ObjectDB.instance?.m_recipes ?? new List<Recipe>())
			{
				if (item != null && item.m_enabled && item.m_item != null && !RecipesByItem.ContainsKey(item.m_item.name))
				{
					RecipesByItem.Add(item.m_item.name, item);
				}
			}
			foreach (KeyValuePair<string, List<string>> item2 in Config.UncraftableItemsAlwaysAllowed)
			{
				foreach (string item3 in item2.Value ?? new List<string>())
				{
					if (item3 != null && !UncraftableKeys.ContainsKey(item3))
					{
						UncraftableKeys.Add(item3, item2.Key);
					}
				}
			}
		}

		public static List<BiomeSorting> BiomesHighestFirstFromConfig()
		{
			var ordered = (from entry in Config.BiomeSorterData.Reverse()
				select new BiomeSorting
				{
					BossKey = entry.Value.BossKey,
					Stations = new HashSet<string>(entry.Value.BiomeSpecificCraftingStations ?? new List<string>(), StringComparer.Ordinal),
					Materials = new HashSet<string>(entry.Value.BiomeMaterials ?? new List<string>(), StringComparer.Ordinal)
				}).ToList();
			var configured = new HashSet<string>(ordered.SelectMany(b => b.Materials), StringComparer.Ordinal);
			foreach (var biome in ordered)
				PackEquipment.AddMaterials(biome.BossKey, biome.Materials, configured);
			return ordered;
		}
	}

	public static AutoSorterConfiguration Config;

	private static PassLookups _pass;

	public static readonly string NONE = "none";

	public static readonly Action OnMapDataLoadedHandler = () =>
	{
		CheckAndAddAllEnchantableItems();
	};

	private static bool _ranOnHeadlessServer;

	public static readonly string[] RewrittenConfigFiles = new string[3] { "adventuredata.json", "iteminfo.json", "loottables.json" };

	public static void InitializeConfig(AutoSorterConfiguration config)
	{
		Config = config;
		CreatureSorterRunner.RunIfWorldLoaded("itemsorter.json reload");
	}

	public static AutoSorterConfiguration GetCFG()
	{
		return Config;
	}

	internal static void RunOnHeadlessWorldLoad()
	{
		if (GUIManager.IsHeadless() && !_ranOnHeadlessServer && CreatureSorterRunner.OwnsLootConfig())
		{
			_ranOnHeadlessServer = true;
			CheckAndAddAllEnchantableItems();
		}
	}

	internal static void RunOnNextWorldLoad()
	{
		MinimapManager.OnVanillaMapDataLoaded -= OnMapDataLoadedHandler;
		MinimapManager.OnVanillaMapDataLoaded += OnMapDataLoadedHandler;
	}

	public static void CheckAndAddAllEnchantableItems(bool deregister = true, bool force = false)
	{
		if (!CreatureSorterRunner.OwnsLootConfig())
		{
			EpicLoot.Log("Equipment auto-add skipped: this client is connected to a server, whose configs are in effect.");
			return;
		}
		if (deregister)
		{
			MinimapManager.OnVanillaMapDataLoaded -= OnMapDataLoadedHandler;
		}
		if (!ELConfig.AutoAddEquipment.Value && !ELConfig.AutoRemoveEquipmentNotFound.Value)
		{
			return;
		}
		// A live server may have thousands of dropped items. Only registered
		// prefabs can be spawned as loot or belong in the saved scan fingerprint.
		if (!EpicLoot.IsObjectDBReady()) return;
		var equipment = new List<ItemDrop>();
		var magicMats = new HashSet<string>(StringComparer.Ordinal);
		var selfKilling = new HashSet<string>(StringComparer.Ordinal);
		foreach (var prefab in ObjectDB.instance.m_items)
		{
			if (!prefab || !prefab.TryGetComponent<ItemDrop>(out var item)) continue;
			var data = item.m_itemData;
			if (data?.m_shared == null) continue;
			string name = prefab.name;
			if (data.m_dropPrefab && (data.IsMagicCraftingMaterial() || data.IsRunestone()))
				magicMats.Add(data.m_dropPrefab.name);
			if (AttackKillsWielder(data)) selfKilling.Add(name);
			else if (item.m_autoPickup && string.IsNullOrEmpty(data.m_shared.m_dlc) &&
				!string.IsNullOrEmpty(data.m_shared.m_description) && EpicLoot.IsAllowedMagicItemType(data) &&
				!LootDenyList.IsDenied(name)) equipment.Add(item);
		}
		var lookups = new PassLookups();
		lookups.Packs.Collect(equipment, selfKilling, lookups.RecipesByItem, lookups.UncraftableKeys);
		string gameInputs = AutoAddRunState.DescribeGameInputs(equipment.Select(item => item.name + "|" + ItemTypeFor(item)), magicMats, selfKilling);
		if (!force && AutoAddRunState.Matches(AutoAddRunState.Fingerprint(gameInputs)))
		{
			EpicLoot.Log("Equipment auto-add skipped: the game, mods, settings and configs are as its last run left them.");
			return;
		}
		_pass = lookups;
		try
		{
			RunPass(equipment, magicMats, selfKilling, gameInputs);
		}
		finally
		{
			_pass = null;
		}
	}

	private static void RunPass(List<ItemDrop> allEquipment, HashSet<string> magicMats, HashSet<string> selfKilling, string gameInputs)
	{
		List<ItemTypeInfo> itemInfo = GatedItemTypeHelper.GatedConfig.ItemInfo;
		Dictionary<string, HashSet<string>> previousTypes = TypesByItem(itemInfo);
		Dictionary<string, ItemTypeInfo> dictionary = new Dictionary<string, ItemTypeInfo>();
		Dictionary<string, ItemTypeInfo> dictionary2 = new Dictionary<string, ItemTypeInfo>();
		foreach (ItemTypeInfo item in itemInfo)
		{
			if (!dictionary.ContainsKey(item.Type))
			{
				dictionary.Add(item.Type, item);
			}
			else
			{
				EpicLoot.LogWarning("Duplicate Type keys found for " + item.Type + ". Please check your iteminfo.json file and patches for conflicts.");
			}
			if (!dictionary2.ContainsKey(item.Type))
			{
				dictionary2.Add(item.Type, new ItemTypeInfo
				{
					// Preserve server-defined categories, ignores and extra biome keys
					// (including Deep North) across repeated scans and disabled packs.
					IgnoredItems = item.IgnoredItems.ToList(),
					ItemsByBoss = item.ItemsByBoss.Keys.Concat(_pass.BiomesHighestFirst.Select(b => b.BossKey))
						.Append(NONE).Distinct().ToDictionary(key => key, _ => new List<string>())
				});
			}
		}
		EpicLoot.Log("Checking all equipment in game.");
		dictionary2 = EnsureItemsInConfigMutating(dictionary2, dictionary, allEquipment);
		if (ELConfig.AutoRemoveEquipmentNotFound.Value)
		{
			EpicLoot.Log("Add/Remove not-found equipment processing.");
			dictionary = AddRemoveMissingItemsInConfigMutating(dictionary2, dictionary);
		}
		else
		{
			EpicLoot.Log("Adding found equipment that was not listed.");
			dictionary = AddMissingItemsInConfigMutating(dictionary2, dictionary);
		}
		EpicLoot.Log("Merging datasets and ensuring no duplicate entries.");
		List<ItemTypeInfo> list = MergeItemsByBossConfig(dictionary);
		RemovePropItemsFromConfig(list, selfKilling);
		BaseConfigWriter.Result? result = AddRemoveItemsFromVendor(list);
		BaseConfigWriter.Result? result2 = AddRemoveItemsFromLootLists(magicMats, dictionary2, list, previousTypes);
		string contents;
		try
		{
			contents = JsonConvert.SerializeObject(new ItemInfoConfig
			{
				ItemInfo = list
			}, Formatting.Indented);
		}
		catch (Exception ex)
		{
			EpicLoot.LogError("Failed to auto-add items to iteminfo.json: " + ex.Message);
			return;
		}
		if (BaseConfigWriter.Write("iteminfo", contents, "equipment auto-add") != BaseConfigWriter.Result.Failed)
		{
			List<string> list2 = new List<string>(1) { "iteminfo.json" };
			if (result.HasValue)
			{
				list2.Add("adventuredata.json");
			}
			if (result2 == BaseConfigWriter.Result.Written)
			{
				list2.Add("loottables.json");
			}
			ELConfig.ReloadBaseConfigsFromDisk(list2);
			if (result != BaseConfigWriter.Result.Failed && result2 != BaseConfigWriter.Result.Failed)
			{
				AutoAddRunState.Save(AutoAddRunState.Fingerprint(gameInputs));
			}
		}
	}

	private static string ItemTypeFor(ItemDrop item)
	{
		if (PackEquipment.Category(item) is string category) return category;
		var itemData = item.m_itemData;
		string result = ItemTypeClassifier.ClassifyFromFields(itemData);
		if (!itemData.IsEquipable() && itemData.m_dropPrefab != null && GatedItemTypeHelper.AllItemsWithDetails.TryGetValue(itemData.m_dropPrefab.name, out var value) && value.Enchantable)
		{
			result = value.Type;
		}
		return result;
	}

	private static bool AttackKillsWielder(ItemDrop.ItemData item)
	{
		if (item?.m_shared != null)
		{
			Attack attack = item.m_shared.m_attack;
			if (attack == null || !attack.m_attackKillsSelf)
			{
				return item.m_shared.m_secondaryAttack?.m_attackKillsSelf ?? false;
			}
			return true;
		}
		return false;
	}

	private static void RemovePropItemsFromConfig(List<ItemTypeInfo> config, HashSet<string> selfKilling)
	{
		SortedSet<string> removedNames = new SortedSet<string>(StringComparer.Ordinal);
		int num = 0;
		foreach (ItemTypeInfo item in config)
		{
			num += item.Items.RemoveAll(IsProp);
			foreach (KeyValuePair<string, List<string>> item2 in item.ItemsByBoss)
			{
				num += item2.Value.RemoveAll(IsProp);
			}
		}
		if (num > 0)
		{
			EpicLoot.LogWarningForce($"Removed {num} prop item entries ({removedNames.Count} distinct) " + "from iteminfo.json: " + string.Join(", ", removedNames) + ". These are creature weapons and NPC props -- some invisible when worn, some killing whoever attacks with them -- and must never be loot.");
		}
		bool IsProp(string name)
		{
			if (!LootDenyList.IsDenied(name) && !selfKilling.Contains(name))
			{
				return false;
			}
			removedNames.Add(name);
			return true;
		}
	}

	private static BaseConfigWriter.Result? AddRemoveItemsFromLootLists(HashSet<string> magicMats, Dictionary<string, ItemTypeInfo> foundByCategory, List<ItemTypeInfo> newConfig, Dictionary<string, HashSet<string>> previousTypes)
	{
		if (!ELConfig.AutoAddRemoveEquipmentFromLootLists.Value)
		{
			return null;
		}
		EpicLoot.Log("Adding/Removing entries in the loot drop configuration.");
		_ = LootRoller.Config;
		List<LootTable> list = new List<LootTable>();
		List<LootItemSet> list2 = new List<LootItemSet>();
		Dictionary<string, HashSet<string>> dictionary = TypesByItem(newConfig);
		HashSet<string> metaItemSetNames = new HashSet<string>(LootRoller.Config.ItemSets.Select((LootItemSet x) => x.Name), StringComparer.Ordinal);
		HashSet<string> metaLootTables = new HashSet<string>(from x in LootRoller.Config.LootTables
			where !string.IsNullOrEmpty(x?.Object)
			select x.Object, StringComparer.Ordinal);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (ItemTypeInfo value2 in foundByCategory.Values)
		{
			foreach (KeyValuePair<string, List<string>> item in value2.ItemsByBoss)
			{
				hashSet.UnionWith(item.Value);
			}
		}
		LootItemSet[] itemSets = LootRoller.Config.ItemSets;
		foreach (LootItemSet lootItemSet in itemSets)
		{
			if (LootDenyList.ManualOnly(lootItemSet.Name)) continue;
			List<LootDrop> list3 = new List<LootDrop>();
			HashSet<string> hashSet2 = new HashSet<string>(StringComparer.Ordinal);
			List<string> value = null;
			List<string> configured = null;
			bool flag = DetermineTierAndType(lootItemSet.Name, out var tier, out var type);
			string key = NONE;
			if (flag)
			{
				Config.LootSetsToItemCategories.TryGetValue(type, out configured);
				value = configured;
				// Vanilla has tiered trinket sets but no equivalent for belts,
				// tomes or rings. Keep their real slots and share only the loot pool.
				if (value == null && type == "Trinkets")
					value = new List<string> { "Trinket", "Utility" };
				key = Config.BiomeSorterData.Values.FirstOrDefault(b => b.Tier == tier)?.BossKey ?? NONE;
			}
			EpicLoot.Log("Checking LootSet entry: " + lootItemSet.Name);
			LootDrop[] loot = lootItemSet.Loot;
			foreach (LootDrop lootDrop in loot)
			{
				if (!_pass.Packs.KeepInSet(lootDrop.Item, value, key, foundByCategory, hashSet2)) continue;
				if (WasRefiledOutOf(lootDrop.Item, _pass.Packs.Manages(lootDrop.Item) ? value : configured, previousTypes, dictionary))
				{
					EpicLoot.Log(lootDrop.Item + " is now filed under " + string.Join(", ", dictionary[lootDrop.Item]) + " and is removed from " + lootItemSet.Name + ".");
				}
				else if (IsValidLootEntryName(lootDrop.Item, metaItemSetNames, metaLootTables, hashSet, magicMats))
				{
					PruneRarityItems(lootDrop, lootItemSet.Name, metaItemSetNames, metaLootTables, hashSet, magicMats);
					list3.Add(lootDrop);
					hashSet2.Add(lootDrop.Item);
				}
				else
				{
					EpicLoot.Log(lootDrop.Item + " is not a found item and will be removed from the loot tables.");
				}
			}
			if (flag)
			{
				foreach (ItemTypeInfo item2 in newConfig)
				{
					if (value == null || !value.Contains(item2.Type) || !item2.ItemsByBoss.ContainsKey(key))
					{
						continue;
					}
					foreach (string item3 in item2.ItemsByBoss[key])
					{
						if (LootDenyList.ManualOnly(item3)) continue;
						if (configured?.Contains(item2.Type) != true && !_pass.Packs.Manages(item3))
							continue;
						if (_pass.Packs.KeepInSet(item3, value, key, foundByCategory, hashSet2) && hashSet2.Add(item3))
						{
							list3.Add(new LootDrop
							{
								Item = item3,
								Rarity = DetermineRarityForLoot(tier)
							});
						}
					}
				}
			}
			if (list3.Count == 0)
			{
				EpicLoot.LogWarning("LootSet " + lootItemSet.Name + " has no valid entries left after validation. Keeping it so references to it stay resolvable, but it will drop nothing.");
			}
			list2.Add(new LootItemSet
			{
				Name = lootItemSet.Name,
				Loot = list3.ToArray()
			});
		}
		EpicLoot.Log("Checking loot tables for invalid entries.");
		LootTable[] lootTables = LootRoller.Config.LootTables;
		foreach (LootTable lootTable in lootTables)
		{
			if (lootTable == null)
			{
				continue;
			}
			if (lootTable.LeveledLoot != null)
			{
				foreach (LeveledLootDef item4 in lootTable.LeveledLoot)
				{
					if (item4?.Loot != null && item4.Loot.Length != 0)
					{
						string text = $"{lootTable.Object} level {item4.Level}";
						List<LootDrop> list4 = ValidateLootList(text, item4.Loot, metaLootTables, metaItemSetNames, hashSet, magicMats);
						if (list4.Count == 0)
						{
							EpicLoot.LogWarning("Loot table " + text + ": no entry passed validation. Keeping it as written; it will drop nothing until its entries are fixed.");
						}
						else
						{
							item4.Loot = list4.ToArray();
						}
					}
				}
			}
			list.Add(lootTable);
		}
		EpicLoot.Log("Finished Validating loottable.");
		LootConfig lootConfig = LootRoller.Config.ShallowCopy();
		lootConfig.ItemSets = list2.ToArray();
		lootConfig.LootTables = list.ToArray();
		return LootConfigFile.Write(lootConfig, "equipment auto-add");
	}

	private static Dictionary<string, HashSet<string>> TypesByItem(IEnumerable<ItemTypeInfo> config)
	{
		Dictionary<string, HashSet<string>> dictionary = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
		foreach (ItemTypeInfo item in config)
		{
			if (item?.ItemsByBoss == null)
			{
				continue;
			}
			foreach (List<string> value2 in item.ItemsByBoss.Values)
			{
				if (value2 == null)
				{
					continue;
				}
				foreach (string item2 in value2)
				{
					if (!string.IsNullOrEmpty(item2))
					{
						if (!dictionary.TryGetValue(item2, out var value))
						{
							value = new HashSet<string>(StringComparer.Ordinal);
							dictionary.Add(item2, value);
						}
						value.Add(item.Type);
					}
				}
			}
		}
		return dictionary;
	}

	private static bool WasRefiledOutOf(string item, List<string> setCategories, Dictionary<string, HashSet<string>> previousTypes, Dictionary<string, HashSet<string>> newTypes)
	{
		if (setCategories != null && !string.IsNullOrEmpty(item) && previousTypes.TryGetValue(item, out var value) && value.Overlaps(setCategories) && newTypes.TryGetValue(item, out var value2))
		{
			return !value2.Overlaps(setCategories);
		}
		return false;
	}

	private static BaseConfigWriter.Result? AddRemoveItemsFromVendor(List<ItemTypeInfo> newConfig)
	{
		if (!ELConfig.AutoAddRemoveEquipmentFromVendor.Value)
		{
			return null;
		}
		EpicLoot.Log("Adding/Removing entries for the vendor from detected equipment.");
		Dictionary<string, SecretStashItemConfig> dictionary = new Dictionary<string, SecretStashItemConfig>();
		HashSet<string> foundItemEntry = new HashSet<string>(StringComparer.Ordinal);
		EpicLoot.Log("Adding Entries to the vendor list.");
		foreach (SecretStashItemConfig gambleCost in AdventureDataManager.Config.Gamble.GambleCosts)
		{
			if (!dictionary.ContainsKey(gambleCost.Item))
			{
				dictionary.Add(gambleCost.Item, gambleCost);
			}
		}
		foreach (ItemTypeInfo item in newConfig)
		{
			foreach (KeyValuePair<string, List<string>> item2 in item.ItemsByBoss)
			{
				foreach (string item3 in item2.Value)
				{
					if (LootDenyList.ManualOnly(item3)) continue;
					if (dictionary.ContainsKey(item3))
					{
						EpicLoot.Log($"Found existing vendor entry for {item3} - price {dictionary[item3].CoinsCost}, keeping it in the list.");
						foundItemEntry.Add(item3);
						continue;
					}
					foundItemEntry.Add(item3);
					dictionary.Add(item3, new SecretStashItemConfig
					{
						Item = item3,
						CoinsCost = DetermineCoinsCostForItem(item2.Key)
					});
					EpicLoot.Log($"Adding new vendor entry for {item3} with price {dictionary[item3].CoinsCost}.");
				}
			}
		}
		EpicLoot.Log("Removing invalid entries.");
		List<SecretStashItemConfig> gambleCosts = (from x in dictionary
			where foundItemEntry.Contains(x.Key)
			select x.Value).ToList();
		EpicLoot.Log("Building config.");
		AdventureDataConfig config = AdventureDataManager.Config;
		config.Gamble.GambleCosts = gambleCosts;
		EpicLoot.Log("Writing config.");
		string contents;
		try
		{
			contents = JsonConvert.SerializeObject(config, Formatting.Indented);
		}
		catch (Exception ex)
		{
			EpicLoot.LogError("Failed to auto-add vendor items to adventuredata.json: " + ex.Message);
			return BaseConfigWriter.Result.Failed;
		}
		return BaseConfigWriter.Write("adventuredata", contents, "equipment auto-add");
	}

	private static List<ItemTypeInfo> MergeItemsByBossConfig(Dictionary<string, ItemTypeInfo> itemsByCategory)
	{
		List<ItemTypeInfo> list = new List<ItemTypeInfo>();
		foreach (KeyValuePair<string, ItemTypeInfo> item2 in itemsByCategory)
		{
			if (item2.Value.ItemsByBoss.Count <= 0 && item2.Value.IgnoredItems.Count <= 0)
			{
				continue;
			}
			Dictionary<string, List<string>> dictionary = new Dictionary<string, List<string>>();
			foreach (KeyValuePair<string, List<string>> item3 in item2.Value.ItemsByBoss)
			{
				dictionary.Add(item3.Key, item3.Value.Distinct().ToList());
			}
			ItemTypeInfo item = new ItemTypeInfo
			{
				IgnoredItems = item2.Value.IgnoredItems.Distinct().ToList(),
				Fallback = item2.Value.Fallback,
				ItemFallback = item2.Value.ItemFallback,
				Type = item2.Value.Type,
				Enchantable = item2.Value.Enchantable,
				Socketable = item2.Value.Socketable,
				ItemsByBoss = dictionary
			};
			list.Add(item);
		}
		return list;
	}

	private static Dictionary<string, ItemTypeInfo> EnsureItemsInConfigMutating(Dictionary<string, ItemTypeInfo> foundByCategory, Dictionary<string, ItemTypeInfo> itemsByCategory, List<ItemDrop> allEquipment)
	{
		Dictionary<string, (HashSet<string>, Dictionary<string, string>)> dictionary = new Dictionary<string, (HashSet<string>, Dictionary<string, string>)>();
		foreach (KeyValuePair<string, ItemTypeInfo> item in itemsByCategory)
		{
			Dictionary<string, string> dictionary2 = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (KeyValuePair<string, List<string>> item2 in item.Value.ItemsByBoss)
			{
				foreach (string item3 in item2.Value)
				{
					if (item3 != null && !dictionary2.ContainsKey(item3))
					{
						dictionary2.Add(item3, item2.Key);
					}
				}
			}
			dictionary[item.Key] = (new HashSet<string>(item.Value.IgnoredItems.Where((string text3) => text3 != null), StringComparer.Ordinal), dictionary2);
		}
		bool generated = ELConfig.AutoRemoveEquipmentNotFound.Value && ConfigVersionManager.IsGenerated("iteminfo");
		var progression = _pass.BiomesHighestFirst.Select(b => b.BossKey).Distinct().ToList();
		var ignored = new HashSet<string>(itemsByCategory.Values.SelectMany(category => category.IgnoredItems));
		var existing = generated ? null : TypesByItem(itemsByCategory.Values);
		foreach (ItemDrop item4 in allEquipment)
		{
			string text = ItemTypeFor(item4);
			string name = item4.name;
			if (_pass.Packs.Manages(name))
			{
				if (ignored.Contains(name)) continue;
				if (existing != null && existing.TryGetValue(name, out var assigned) && assigned.Count == 1)
					text = assigned.First();
			}
			if (!foundByCategory.ContainsKey(text)) continue;
			if (dictionary.TryGetValue(text, out var value))
			{
				if (value.Item1.Contains(name))
				{
					continue;
				}
				if (value.Item2.TryGetValue(name, out var value2))
				{
					if (generated && _pass.Packs.Manages(name))
					{
						// Older auto-generated entries may predate the mod's material mappings.
						string current = DetermineBossLevelForItem(item4);
						if (progression.IndexOf(current) >= 0 && progression.IndexOf(current) < progression.IndexOf(value2))
							value2 = current;
						value2 = PackEquipment.ApplyMinimum(name, value2, progression);
					}
					Dictionary<string, List<string>> itemsByBoss = foundByCategory[text].ItemsByBoss;
					if (!itemsByBoss.ContainsKey(value2))
					{
						itemsByBoss.Add(value2, new List<string>());
					}
					itemsByBoss[value2].Add(name);
					continue;
				}
			}
			string text2 = PackEquipment.ApplyMinimum(name, DetermineBossLevelForItem(item4), progression);
			if (_pass.UncraftableKeys.TryGetValue(name, out var value3))
			{
				if (foundByCategory[text].ItemsByBoss.ContainsKey(value3))
				{
					foundByCategory[text].ItemsByBoss[value3].Add(name);
					continue;
				}
				foundByCategory[text].ItemsByBoss.Add(value3, new List<string> { name });
				continue;
			}
			if ((ELConfig.OnlyAddEquipmentWithRecipes.Value && text2 == NONE && !_pass.Packs.Manages(name)) || (text2 == NONE && text == NONE) || text == "Unknown" || _pass.RestrictedItems.Contains(name))
			{
				EpicLoot.Log("skipping name:" + name + " type:" + text + " techlevel:" + text2);
				continue;
			}
			EpicLoot.Log(text + " " + text2 + " add " + name);
			if (!foundByCategory[text].ItemsByBoss.ContainsKey(text2))
			{
				foundByCategory[text].ItemsByBoss.Add(text2, new List<string>());
			}
			foundByCategory[text].ItemsByBoss[text2].Add(name);
		}
		return foundByCategory;
	}

	private static Dictionary<string, ItemTypeInfo> AddMissingItemsInConfigMutating(Dictionary<string, ItemTypeInfo> foundByCategory, Dictionary<string, ItemTypeInfo> itemsByCategory)
	{
		foreach (KeyValuePair<string, ItemTypeInfo> item in foundByCategory)
		{
			if (!ELConfig.AutoAddEquipment.Value || !itemsByCategory.ContainsKey(item.Key))
			{
				continue;
			}
			itemsByCategory[item.Key].IgnoredItems = itemsByCategory[item.Key].IgnoredItems.Union(item.Value.IgnoredItems).ToList();
			foreach (KeyValuePair<string, List<string>> item2 in item.Value.ItemsByBoss)
			{
				if (itemsByCategory[item.Key].ItemsByBoss.ContainsKey(item2.Key))
				{
					itemsByCategory[item.Key].ItemsByBoss[item2.Key] = itemsByCategory[item.Key].ItemsByBoss[item2.Key].Union(item2.Value).ToList();
				}
			}
		}
		return itemsByCategory;
	}

	private static Dictionary<string, ItemTypeInfo> AddRemoveMissingItemsInConfigMutating(Dictionary<string, ItemTypeInfo> foundByCategory, Dictionary<string, ItemTypeInfo> itemsByCategory)
	{
		foreach (KeyValuePair<string, ItemTypeInfo> fbc in foundByCategory)
		{
			if (!itemsByCategory.ContainsKey(fbc.Key) || !foundByCategory.ContainsKey(fbc.Key))
			{
				continue;
			}
			if (ELConfig.AutoAddEquipment.Value)
			{
				itemsByCategory[fbc.Key].IgnoredItems = foundByCategory[fbc.Key].IgnoredItems;
				foreach (string key in itemsByCategory[fbc.Key].ItemsByBoss.Keys)
				{
					if (itemsByCategory[fbc.Key].ItemsByBoss.ContainsKey(key) && foundByCategory[fbc.Key].ItemsByBoss.ContainsKey(key) && itemsByCategory[fbc.Key].ItemsByBoss[key].Count != foundByCategory[fbc.Key].ItemsByBoss[key].Count)
					{
						List<string> list = foundByCategory[fbc.Key].ItemsByBoss[key].Except(itemsByCategory[fbc.Key].ItemsByBoss[key]).ToList();
						List<string> list2 = itemsByCategory[fbc.Key].ItemsByBoss[key].Except(foundByCategory[fbc.Key].ItemsByBoss[key]).ToList();
						if (list.Count > 0)
						{
							EpicLoot.Log("Adding entries in " + key + " that are not found in the config: " + string.Join(", ", list));
						}
						if (list2.Count > 0)
						{
							EpicLoot.Log("Removing entries in " + key + " that are not found in the config: " + string.Join(", ", list2));
						}
					}
				}
				itemsByCategory[fbc.Key].ItemsByBoss = foundByCategory[fbc.Key].ItemsByBoss;
				continue;
			}
			foreach (KeyValuePair<string, List<string>> entry in foundByCategory[fbc.Key].ItemsByBoss)
			{
				if (itemsByCategory[fbc.Key].ItemsByBoss.ContainsKey(entry.Key))
				{
					List<string> list3 = itemsByCategory[fbc.Key].ItemsByBoss[entry.Key].Where((string e) => entry.Value.Contains(e)).ToList();
					if (list3.Count != itemsByCategory[fbc.Key].ItemsByBoss[entry.Key].Count)
					{
						EpicLoot.Log("Removing items from " + fbc.Key + " " + entry.Key + " that are not found in the config: " + string.Join(", ", itemsByCategory[fbc.Key].ItemsByBoss[entry.Key].Except(list3)));
					}
					itemsByCategory[fbc.Key].ItemsByBoss[entry.Key] = list3;
				}
			}
		}
		return itemsByCategory;
	}

	private static List<LootDrop> ValidateLootList(string owner, LootDrop[] lootList, HashSet<string> metaLootTables, HashSet<string> metaItemSetNames, HashSet<string> validItems, HashSet<string> magicMats)
	{
		List<LootDrop> list = new List<LootDrop>();
		foreach (LootDrop lootDrop in lootList)
		{
			if (lootDrop != null)
			{
				if (!IsValidLootEntryName(lootDrop.Item, metaItemSetNames, metaLootTables, validItems, magicMats))
				{
					EpicLoot.Log("REMOVING: Loot table (" + owner + ") Item " + lootDrop.Item + " not found.");
				}
				else
				{
					PruneRarityItems(lootDrop, owner, metaItemSetNames, metaLootTables, validItems, magicMats);
					list.Add(lootDrop);
				}
			}
		}
		return list;
	}

	private static bool IsValidLootEntryName(string name, HashSet<string> metaItemSetNames, HashSet<string> metaLootTables, HashSet<string> validItems, HashSet<string> magicMats)
	{
		if (string.IsNullOrEmpty(name))
		{
			return false;
		}
		if (LootDenyList.ManualOnly(name)) return false;
		if (LootDenyList.IsDenied(name))
		{
			EpicLoot.Log("REMOVING denied prop item " + name + " from the loot configuration.");
			return false;
		}
		if (metaLootTables != null && name.Contains("."))
		{
			string text = name.Split(new char[1] { '.' })[0];
			EpicLoot.Log("Validating meta reference " + name + " " + text);
			if (metaItemSetNames.Contains(text) || metaLootTables.Contains(text))
			{
				return true;
			}
		}
		if (_pass.Packs.Manages(name)) return validItems.Contains(name);
		if (validItems.Contains(name) || metaItemSetNames.Contains(name) || magicMats.Contains(name))
		{
			return true;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(name);
		if (itemPrefab != null && itemPrefab.TryGetComponent<ItemDrop>(out var component))
		{
			return !AttackKillsWielder(component.m_itemData);
		}
		return false;
	}

	private static void PruneRarityItems(LootDrop loot, string owner, HashSet<string> metaItemSetNames, HashSet<string> metaLootTables, HashSet<string> validItems, HashSet<string> magicMats)
	{
		if (loot.RarityItems == null || loot.RarityItems.Count == 0)
		{
			return;
		}
		List<ItemRarity> list = null;
		foreach (KeyValuePair<ItemRarity, string> rarityItem in loot.RarityItems)
		{
			if (!IsValidLootEntryName(rarityItem.Value, metaItemSetNames, metaLootTables, validItems, magicMats))
			{
				EpicLoot.Log($"REMOVING: ({owner}) {loot.Item} rarity {rarityItem.Key} item {rarityItem.Value} not found.");
				(list ?? (list = new List<ItemRarity>())).Add(rarityItem.Key);
			}
		}
		if (list == null)
		{
			return;
		}
		foreach (ItemRarity item in list)
		{
			loot.RarityItems.Remove(item);
		}
		if (loot.RarityItems.Count == 0)
		{
			loot.RarityItems = null;
		}
	}

	private static int DetermineCoinsCostForItem(string bosskey)
	{
		if (Config.VendorCostByBiomeKey.ContainsKey(bosskey))
		{
			return Config.VendorCostByBiomeKey[bosskey];
		}
		return 999;
	}

	private static bool DetermineTierAndType(string name, out string tier, out string type)
	{
		tier = null;
		type = null;
		if (!name.Contains("Tier"))
		{
			EpicLoot.Log("Non Tiered entry");
			return false;
		}
		tier = name.Substring(0, 5);
		type = name.Substring(5);
		if (type == "Tier" || type == "Everything")
		{
			return false;
		}
		return true;
	}

	private static float[] DetermineRarityForLoot(string tier)
	{
		if (Config.TierRarityProbabilities.ContainsKey(tier))
		{
			return Config.TierRarityProbabilities[tier].ToArray();
		}
		return new float[6] { 97f, 2f, 1f, 0f, 0f, 0f };
	}

	public static string DetermineBossLevelForItem(ItemDrop itemDrop)
	{
		Recipe recipe = FindEnabledRecipe(itemDrop);
		if (recipe == null || recipe.m_resources == null)
		{
			return NONE;
		}
		foreach (BiomeSorting item in _pass?.BiomesHighestFirst ?? PassLookups.BiomesHighestFirstFromConfig())
		{
			if (recipe.m_craftingStation != null && item.Stations.Contains(recipe.m_craftingStation.name))
			{
				return item.BossKey;
			}
			Piece.Requirement[] resources = recipe.m_resources;
			foreach (Piece.Requirement requirement in resources)
			{
				if (requirement.m_resItem != null && item.Materials.Contains(requirement.m_resItem.name))
				{
					return item.BossKey;
				}
			}
		}
		return NONE;
	}

	private static Recipe FindEnabledRecipe(ItemDrop itemDrop)
	{
		if (itemDrop == null || ObjectDB.instance == null)
		{
			return null;
		}
		if (_pass != null)
		{
			if (!_pass.RecipesByItem.TryGetValue(itemDrop.name, out var value))
			{
				return null;
			}
			return value;
		}
		foreach (Recipe recipe in ObjectDB.instance.m_recipes)
		{
			if (recipe != null && recipe.m_enabled && recipe.m_item != null && recipe.m_item.name == itemDrop.name)
			{
				return recipe;
			}
		}
		return null;
	}
}
