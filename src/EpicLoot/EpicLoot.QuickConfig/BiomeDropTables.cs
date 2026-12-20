using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using EpicLoot.Biomes;
using EpicLoot.Magic;
using Newtonsoft.Json.Linq;

namespace EpicLoot.QuickConfig;

internal static class BiomeDropTables
{
	internal const string Other = "Other";

	private const int LabelCreatureNames = 4;

	private static readonly Regex TierTemplate = new Regex("^Tier(\\d+)(Elite)?Mob$", RegexOptions.Compiled);

	private static readonly (string Needle, string Biome)[] ChestBiomes = new (string, string)[14]
	{
		("forestcrypt", "BlackForest"),
		("fcrypt", "BlackForest"),
		("trollcave", "BlackForest"),
		("shipwreck_karve_chest", "BlackForest"),
		("sunkencrypt", "Swamp"),
		("mountaincave", "Mountain"),
		("heath", "Plains"),
		("plains_stone", "Plains"),
		("dvergr", "Mistlands"),
		("charredfortress", "AshLands"),
		("ashland_stone", "AshLands"),
		("deepnorth_village", "DeepNorth"),
		("memorial_buried", "DeepNorth"),
		("morkhalla_", "DeepNorth")
	};

	internal static List<BiomeDropRow> Read()
	{
		return Read(LootRoller.Config);
	}

	internal static List<BiomeDropRow> Read(LootConfig config)
	{
		LootTable[] array = config?.LootTables;
		if (array == null)
		{
			return null;
		}
		Dictionary<string, List<string>> dictionary = new Dictionary<string, List<string>>(StringComparer.Ordinal);
		LootTable[] array2 = array;
		foreach (LootTable lootTable in array2)
		{
			if (lootTable != null && !string.IsNullOrEmpty(lootTable.Object) && !string.IsNullOrEmpty(lootTable.RefObject))
			{
				if (!dictionary.TryGetValue(lootTable.RefObject, out var value))
				{
					value = new List<string>();
					dictionary[lootTable.RefObject] = value;
				}
				value.Add(lootTable.Object);
			}
		}
		HashSet<string> keyedSets = RarityKeyedSets(config.ItemSets);
		List<BiomeDropRow> list = new List<BiomeDropRow>();
		Dictionary<string, int> dictionary2 = new Dictionary<string, int>(StringComparer.Ordinal);
		array2 = array;
		foreach (LootTable lootTable2 in array2)
		{
			if (lootTable2 == null || string.IsNullOrEmpty(lootTable2.Object) || !string.IsNullOrEmpty(lootTable2.RefObject) || lootTable2.LeveledLoot == null || lootTable2.LeveledLoot.Count == 0)
			{
				continue;
			}
			dictionary2.TryGetValue(lootTable2.Object, out var value2);
			dictionary2[lootTable2.Object] = value2 + 1;
			dictionary.TryGetValue(lootTable2.Object, out var value3);
			string biome = GroupOf(lootTable2.Object, value3);
			string text = OccurrenceSuffix(lootTable2, value2);
			bool flag = Enumerable.Count(lootTable2.LeveledLoot, (LeveledLootDef def) => def != null) == 1;
			foreach (LeveledLootDef item in lootTable2.LeveledLoot)
			{
				if (item != null)
				{
					string label = (flag ? (lootTable2.Object + text + CreatureList(value3)) : $"{lootTable2.Object} · level {item.Level}{text}{CreatureList(value3)}");
					list.Add(MakeRow(biome, lootTable2.Object, value2, item.Level, item.Drops, item.Loot, label, keyedSets));
				}
			}
		}
		List<string> order = GroupOrder();
		return (from pair in list.Select((BiomeDropRow row, int index) => (Row: row, Index: index))
			orderby GroupIndex(order, pair.Row.Biome), pair.Index
			select pair.Row).ToList();
	}

	private static BiomeDropRow MakeRow(string biome, string obj, int occurrence, int? level, float[][] drops, LootDrop[] loot, string label, HashSet<string> keyedSets)
	{
		BiomeDropRow biomeDropRow = new BiomeDropRow
		{
			Biome = biome,
			Object = obj,
			Occurrence = occurrence,
			Level = level,
			Label = label,
			Amount = ((drops != null) ? WeightTable.FromRows(drops) : null)
		};
		float[] array = null;
		if (loot != null)
		{
			foreach (LootDrop item in RarityTargets(loot, (LootDrop entry) => entry.Rarity != null, (LootDrop entry) => IsRarityKeyed(entry.Item, entry.RarityItems != null && entry.RarityItems.Count > 0, keyedSets)))
			{
				if (array == null)
				{
					array = item.Rarity;
					biomeDropRow.RarityLength = item.Rarity.Length;
				}
				else if (!Enumerable.SequenceEqual(Padded(item.Rarity), Padded(array)))
				{
					biomeDropRow.Mixed = true;
				}
			}
		}
		biomeDropRow.Rarity = ((array != null) ? WeightTable.FromWeights(array, Rarities.Count) : null);
		return biomeDropRow;
	}

	private static string OccurrenceSuffix(LootTable table, int occurrence)
	{
		if (occurrence == 0)
		{
			return "";
		}
		IEnumerable<LootDrop> source;
		if (table.LeveledLoot == null)
		{
			IEnumerable<LootDrop> enumerable = Array.Empty<LootDrop>();
			source = enumerable;
		}
		else
		{
			source = table.LeveledLoot.Where((LeveledLootDef def) => def?.Loot != null).SelectMany((LeveledLootDef def) => def.Loot);
		}
		List<LootDrop> list = source.Where((LootDrop entry) => entry != null).ToList();
		if (list.Count <= 0 || !list.All((LootDrop entry) => (entry.Item ?? "").IndexOf("Shard", StringComparison.OrdinalIgnoreCase) >= 0))
		{
			return $" #{occurrence + 1}";
		}
		return " (shards)";
	}

	private static string CreatureList(List<string> creatures)
	{
		if (creatures == null || creatures.Count == 0)
		{
			return "";
		}
		string text = string.Join(", ", creatures.Take(4));
		if (creatures.Count > 4)
		{
			text += $", +{creatures.Count - 4} more";
		}
		return " (" + text + ")";
	}

	internal static List<string> GroupOrder()
	{
		List<string> list = new List<string>();
		try
		{
			foreach (BiomeDefinition item in BiomeDataManager.BiomesInOrder)
			{
				if (!string.IsNullOrEmpty(item?.Name) && !list.Contains(item.Name))
				{
					list.Add(item.Name);
				}
			}
		}
		catch (Exception)
		{
		}
		list.Add("Other");
		return list;
	}

	private static int GroupIndex(List<string> order, string biome)
	{
		int num = order.IndexOf(biome);
		if (num < 0)
		{
			return order.Count;
		}
		return num;
	}

	internal static string GroupDisplayName(string group)
	{
		if (string.IsNullOrEmpty(group))
		{
			return "";
		}
		if (!(group == "Other"))
		{
			return QuickConfigBindings.BiomeDisplayName(group);
		}
		return "Other";
	}

	private static string GroupOf(string obj, List<string> creatures)
	{
		string text = CreatureBiome(creatures) ?? LadderBiome(obj) ?? TemplateBiome(obj) ?? BossBiome(obj) ?? ChestBiome(obj);
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		return "Other";
	}

	private static string CreatureBiome(List<string> creatures)
	{
		List<CreatureDecision> lastDecisions = CreatureSorterRunner.LastDecisions;
		if (lastDecisions == null || creatures == null || creatures.Count == 0)
		{
			return null;
		}
		HashSet<string> names = new HashSet<string>(creatures, StringComparer.Ordinal);
		string text = (from @group in lastDecisions.Where((CreatureDecision decision) => decision.Biome != null && names.Contains(decision.Name)).GroupBy((CreatureDecision decision) => decision.Biome, StringComparer.OrdinalIgnoreCase)
			orderby @group.Count() descending
			select @group.Key).FirstOrDefault();
		if (text == null)
		{
			return null;
		}
		return RegistryName(text) ?? text;
	}

	private static string LadderBiome(string obj)
	{
		Dictionary<string, AutoAddEnchantableItems.SortingData> dictionary = AutoAddEnchantableItems.Config?.BiomeSorterData;
		if (dictionary == null)
		{
			return null;
		}
		List<(string, CreatureLadder)> list = new List<(string, CreatureLadder)>();
		foreach (KeyValuePair<string, AutoAddEnchantableItems.SortingData> item in dictionary)
		{
			string text = ((item.Value?.Creatures != null) ? RegistryName(item.Key) : null);
			if (text != null)
			{
				list.Add((text, item.Value.Creatures));
			}
		}
		List<string> order = GroupOrder();
		list = list.OrderBy(((string Biome, CreatureLadder Ladder) entry) => GroupIndex(order, entry.Biome)).ToList();
		foreach (var item2 in list)
		{
			var (result, _) = item2;
			if (string.Equals(item2.Item2.Normal, obj, StringComparison.Ordinal))
			{
				return result;
			}
		}
		foreach (var (result2, creatureLadder) in list)
		{
			foreach (CreatureClass value in Enum.GetValues(typeof(CreatureClass)))
			{
				if (string.Equals(creatureLadder.Get(value), obj, StringComparison.Ordinal))
				{
					return result2;
				}
			}
		}
		return null;
	}

	private static string TemplateBiome(string obj)
	{
		Match match = TierTemplate.Match(obj);
		if (!match.Success)
		{
			return null;
		}
		string b = "Tier" + match.Groups[1].Value;
		Dictionary<string, AutoAddEnchantableItems.SortingData> dictionary = AutoAddEnchantableItems.Config?.BiomeSorterData;
		if (dictionary == null)
		{
			return null;
		}
		foreach (KeyValuePair<string, AutoAddEnchantableItems.SortingData> item in dictionary)
		{
			if (item.Value != null && string.Equals(item.Value.Tier, b, StringComparison.OrdinalIgnoreCase))
			{
				return RegistryName(item.Key);
			}
		}
		return null;
	}

	private static string BossBiome(string obj)
	{
		string text = NormalizeKey(obj);
		if (text.Length < 4)
		{
			return null;
		}
		try
		{
			foreach (string item in BiomeDataManager.BossKeysInOrder)
			{
				string text2 = NormalizeKey(item);
				if (text2.Length >= 4 && (!(text2 != text) || text2.Contains(text) || text.Contains(text2)))
				{
					Heightmap.Biome firstBiomeForBossKey = BiomeDataManager.GetFirstBiomeForBossKey(item);
					if (firstBiomeForBossKey != Heightmap.Biome.None && BiomeDataManager.IsKnown(firstBiomeForBossKey))
					{
						return BiomeDataManager.GetName(firstBiomeForBossKey);
					}
				}
			}
		}
		catch (Exception)
		{
		}
		return null;
	}

	private static string NormalizeKey(string value)
	{
		string text = (value ?? "").ToLowerInvariant();
		if (text.StartsWith("defeated_", StringComparison.Ordinal))
		{
			text = text.Substring("defeated_".Length);
		}
		return new string(text.Where(char.IsLetterOrDigit).ToArray());
	}

	private static string ChestBiome(string obj)
	{
		string text = obj.ToLowerInvariant();
		(string, string)[] chestBiomes = ChestBiomes;
		for (int i = 0; i < chestBiomes.Length; i++)
		{
			var (value, text2) = chestBiomes[i];
			if (text.Contains(value))
			{
				return RegistryName(text2) ?? text2;
			}
		}
		if (obj.StartsWith("TreasureMapChest_", StringComparison.OrdinalIgnoreCase))
		{
			string text3 = obj.Substring("TreasureMapChest_".Length);
			return RegistryName(text3) ?? text3;
		}
		try
		{
			foreach (BiomeDefinition item in BiomeDataManager.BiomesInOrder)
			{
				if (!string.IsNullOrEmpty(item?.Name) && text.Contains(item.Name.ToLowerInvariant()))
				{
					return item.Name;
				}
			}
		}
		catch (Exception)
		{
		}
		return null;
	}

	private static string RegistryName(string name)
	{
		try
		{
			if (BiomeDataManager.TryResolve(name, out var biome) && biome != Heightmap.Biome.None && BiomeDataManager.IsKnown(biome))
			{
				return BiomeDataManager.GetName(biome);
			}
		}
		catch (Exception)
		{
		}
		return null;
	}

	internal static List<T> RarityTargets<T>(IEnumerable<T> entries, Func<T, bool> hasRarity, Func<T, bool> keyed) where T : class
	{
		List<T> list = entries.Where((T entry) => entry != null && hasRarity(entry)).ToList();
		List<T> list2 = list.Where((T entry) => !keyed(entry)).ToList();
		if (list2.Count <= 0)
		{
			return list;
		}
		return list2;
	}

	internal static bool IsRarityKeyed(string item, bool ownMap, HashSet<string> keyedSets)
	{
		if (!ownMap)
		{
			if (item != null)
			{
				return keyedSets.Contains(item);
			}
			return false;
		}
		return true;
	}

	internal static HashSet<string> RarityKeyedSets(IEnumerable<LootItemSet> sets)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (LootItemSet item in sets ?? Enumerable.Empty<LootItemSet>())
		{
			if (item != null && item.Name != null && item.Loot != null && item.Loot.Any((LootDrop member) => member?.RarityItems != null && member.RarityItems.Count > 0))
			{
				hashSet.Add(item.Name);
			}
		}
		return hashSet;
	}

	internal static HashSet<string> RarityKeyedSets(JArray sets)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (JObject item in ((sets != null) ? sets.OfType<JObject>() : null) ?? Enumerable.Empty<JObject>())
		{
			string text = (string?)item["Name"];
			if (text != null && item["Loot"] is JArray source && source.OfType<JObject>().Any(HasRarityItems))
			{
				hashSet.Add(text);
			}
		}
		return hashSet;
	}

	internal static bool HasRarityItems(JObject entry)
	{
		if (entry["RarityItems"] is JObject jObject)
		{
			return jObject.HasValues;
		}
		return false;
	}

	private static float[] Padded(float[] rarity)
	{
		float[] array = new float[Rarities.Count];
		for (int i = 0; i < array.Length && i < rarity.Length; i++)
		{
			array[i] = rarity[i];
		}
		return array;
	}

	internal static int WriteLength(float[] weights, int fileLength)
	{
		if (fileLength <= 0 || fileLength >= weights.Length)
		{
			return weights.Length;
		}
		for (int i = fileLength; i < weights.Length; i++)
		{
			if (weights[i] != 0f)
			{
				return weights.Length;
			}
		}
		return fileLength;
	}
}
