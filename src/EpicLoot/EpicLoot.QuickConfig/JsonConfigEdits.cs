using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EpicLoot.Config;
using EpicLoot_UnityLib;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EpicLoot.QuickConfig;

internal static class JsonConfigEdits
{
	internal static bool Edit(string fileName, Action<JObject> mutate, out string message)
	{
		message = "";
		if (!QuickConfigBindings.IsHost())
		{
			message = fileName + " can only be changed by the host.";
			return false;
		}
		try
		{
			string path = Path.Combine(ELConfig.GetOverhaulDirectoryPath(), fileName);
			if (!File.Exists(path))
			{
				message = fileName + " was not found in the baseconfig folder.";
				return false;
			}
			JObject jObject = JObject.Parse(File.ReadAllText(path));
			mutate(jObject);
			File.WriteAllText(path, jObject.ToString(Formatting.Indented));
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarningForce($"Quick Configure could not write {fileName}: {ex}");
			message = fileName + " was not saved: " + ex.Message;
			return false;
		}
		ELConfig.ReloadBaseConfigsFromDisk(new string[1] { fileName });
		message = fileName + " updated.";
		return true;
	}

	internal static void ApplyDirty(StagedConfig staged, StagedConfig baseline, List<string> failures, List<string> notes, HashSet<string> written)
	{
		foreach (string file in staged.DirtyJsonFiles(baseline))
		{
			int changed = 0;
			if (Edit(file, (JObject root) =>
			{
				changed = ApplyStaged(root, file, staged, baseline);
			}, out var message))
			{
				EpicLoot.Log($"Quick Configure wrote {changed} value(s) to {file}.");
				notes.Add(message);
				written.Add(file);
				string text = PatchedNote(file);
				if (text != null)
				{
					EpicLoot.LogWarningForce("Quick Configure: " + text);
					notes.Add(text);
				}
			}
			else
			{
				failures.Add(message);
			}
		}
	}

	internal static int ApplyStaged(JObject root, string file, StagedConfig staged, StagedConfig baseline)
	{
		List<JsonSlot> list = staged.DirtyJsonSlots(file, baseline);
		foreach (JsonSlot item in list)
		{
			item.Apply(root, staged.GetRaw(item.Key), baseline?.GetRaw(item.Key));
		}
		return list.Count;
	}

	internal static string PatchedNote(string file)
	{
		if (!BalancePreset.IsPatched(Path.GetFileNameWithoutExtension(file)))
		{
			return null;
		}
		return file + " is rebuilt from its patch files at every launch, so this change lasts until the game restarts.";
	}

	internal static void SetPath(JObject root, string dottedPath, JToken value)
	{
		string[] array = dottedPath.Split(new char[1] { '.' });
		JObject jObject = root;
		for (int i = 0; i < array.Length - 1; i++)
		{
			JObject jObject2 = jObject[array[i]] as JObject;
			if (jObject2 == null)
			{
				jObject2 = new JObject();
				jObject[array[i]] = jObject2;
			}
			jObject = jObject2;
		}
		jObject[array[array.Length - 1]] = value;
	}

	internal static JArray TableToJArray(float[][] rows)
	{
		JArray jArray = new JArray();
		foreach (float[] array in rows)
		{
			jArray.Add(new JArray(Number(array[0]), Number(array[1])));
		}
		return jArray;
	}

	internal static JObject FindEffect(JObject root, string effectType)
	{
		if (!(root["MagicItemEffects"] is JArray jArray))
		{
			return null;
		}
		foreach (JToken item in jArray)
		{
			if (item is JObject jObject && (string?)jObject["Type"] == effectType)
			{
				return jObject;
			}
		}
		return null;
	}

	internal static void ReplaceEffectConfig(JObject root, string effectType, List<EffectConfigEntry> entries)
	{
		(FindEffect(root, effectType) ?? throw new InvalidDataException("magiceffects.json has no effect of type " + effectType))["Config"] = ConfigObject(entries);
	}

	internal static int SetShardEffectConfigs(JObject root, string effectType, List<EffectConfigEntry> entries)
	{
		int num = 0;
		foreach (JObject item in EffectConfigTables.ShardSlotEntries(root))
		{
			if (!((string?)item["EffectType"] != effectType) && item["Config"] is JObject)
			{
				item["Config"] = ConfigObject(entries);
				num++;
			}
		}
		return num;
	}

	private static JObject ConfigObject(List<EffectConfigEntry> entries)
	{
		JObject jObject = new JObject();
		foreach (EffectConfigEntry entry in entries)
		{
			jObject[entry.Key.Trim()] = Number(entry.Value);
		}
		return jObject;
	}

	internal static void SetBountyTargets(JObject root, BountiesValue value)
	{
		if (!(root["Bounties"] is JObject jObject))
		{
			throw new InvalidDataException("adventuredata.json has no Bounties object");
		}
		JArray jArray = new JArray();
		foreach (string fileBiome in value.FileBiomes)
		{
			AddBountyTargets(jArray, fileBiome, value.Get(fileBiome));
		}
		foreach (string item in value.BiomeOrder)
		{
			if (!value.FileBiomes.Contains(item))
			{
				AddBountyTargets(jArray, item, value.Get(item));
			}
		}
		jObject["Targets"] = jArray;
	}

	private static void AddBountyTargets(JArray targets, string biome, List<BountyEntry> entries)
	{
		if (entries == null)
		{
			return;
		}
		foreach (BountyEntry entry in entries)
		{
			JObject jObject = new JObject
			{
				["Biome"] = biome,
				["TargetID"] = entry.TargetID.Trim(),
				["RewardGold"] = entry.RewardGold,
				["RewardIron"] = entry.RewardIron,
				["RewardCoins"] = entry.RewardCoins
			};
			if (entry.Extra != null)
			{
				foreach (JProperty item in entry.Extra.Properties())
				{
					jObject[item.Name] = item.Value.DeepClone();
				}
			}
			targets.Add(jObject);
		}
	}

	internal static void SetBiomeCosts(JObject root, List<BiomeCostEntry> entries)
	{
		if (!(root["TreasureMap"]?["BiomeInfo"] is JArray jArray))
		{
			throw new InvalidDataException("adventuredata.json has no TreasureMap.BiomeInfo array");
		}
		foreach (BiomeCostEntry entry in entries)
		{
			foreach (JToken item in jArray)
			{
				if (item is JObject jObject && string.Equals((string?)jObject["Biome"], entry.Biome, StringComparison.OrdinalIgnoreCase))
				{
					jObject["Cost"] = entry.Cost;
					jObject["ForestTokens"] = entry.ForestTokens;
				}
			}
		}
	}

	internal static void SetItemsByBoss(JObject root, string category, List<ItemByBossEntry> entries)
	{
		JArray obj = (root["ItemInfo"] as JArray) ?? throw new InvalidDataException("iteminfo.json has no ItemInfo array");
		JObject jObject = null;
		foreach (JToken item in obj)
		{
			if (item is JObject jObject2 && (string?)jObject2["Type"] == category)
			{
				jObject = jObject2;
				break;
			}
		}
		if (jObject == null)
		{
			throw new InvalidDataException("iteminfo.json has no category named " + category);
		}
		JObject obj2 = (jObject["ItemsByBoss"] as JObject) ?? new JObject();
		JObject jObject3 = new JObject();
		foreach (JProperty item2 in obj2.Properties())
		{
			jObject3[item2.Name] = ItemsFor(entries, item2.Name);
		}
		foreach (ItemByBossEntry entry in entries)
		{
			if (!jObject3.ContainsKey(entry.Boss))
			{
				jObject3[entry.Boss] = ItemsFor(entries, entry.Boss);
			}
		}
		jObject["ItemsByBoss"] = jObject3;
	}

	private static JArray ItemsFor(List<ItemByBossEntry> entries, string boss)
	{
		JArray jArray = new JArray();
		foreach (ItemByBossEntry entry in entries)
		{
			if (entry.Boss == boss)
			{
				jArray.Add(entry.Item.Trim());
			}
		}
		return jArray;
	}

	internal static void SetBiomeDrops(JObject root, BiomeDropRow row, List<WeightEntry> amount, List<WeightEntry> rarity)
	{
		JArray obj = (root["LootTables"] as JArray) ?? throw new InvalidDataException("loottables.json has no LootTables array");
		LootTableMigration.NormalizeJson(root);
		JObject jObject = null;
		int num = 0;
		foreach (JToken item in obj)
		{
			if (item is JObject jObject2 && (string?)jObject2["Object"] == row.Object && num++ == row.Occurrence)
			{
				jObject = jObject2;
				break;
			}
		}
		if (jObject == null)
		{
			throw new InvalidDataException("loottables.json has no table for " + row.Object);
		}
		JObject jObject3 = jObject;
		if (row.Level.HasValue)
		{
			JArray obj2 = jObject["LeveledLoot"] as JArray;
			jObject3 = ((obj2 != null) ? obj2.OfType<JObject>().FirstOrDefault((JObject def) => (int?)def["Level"] == row.Level) : null) ?? throw new InvalidDataException($"loottables.json: {row.Object} has no LeveledLoot entry for level {row.Level}");
		}
		if (amount != null)
		{
			jObject3["Drops"] = TableToJArray(WeightTable.ToRows(amount));
		}
		if (rarity == null || !(jObject3["Loot"] is JArray source))
		{
			return;
		}
		float[] array = WeightTable.ToWeights(rarity, Rarities.Count);
		int count = BiomeDropTables.WriteLength(array, row.RarityLength);
		HashSet<string> keyedSets = BiomeDropTables.RarityKeyedSets(root["ItemSets"] as JArray);
		foreach (JObject item2 in BiomeDropTables.RarityTargets(source.OfType<JObject>(), (JObject entry) => entry["Rarity"] is JArray, (JObject entry) => BiomeDropTables.IsRarityKeyed((string?)entry["Item"], BiomeDropTables.HasRarityItems(entry), keyedSets)))
		{
			item2["Rarity"] = new JArray(array.Take(count).Select(Number));
		}
	}

	internal static void EnsureUpgradeLevels(JObject root, EnchantingFeature feature, int count)
	{
		PadWithLast(root["UpgradeCosts"]?[feature.ToString()] as JArray, count, new JArray());
		if (root["UpgradeValues"]?[feature.ToString()] is JArray { Count: >0 } jArray)
		{
			PadWithLast(jArray, count, null);
		}
	}

	private static void PadWithLast(JArray levels, int count, JToken whenEmpty)
	{
		if (levels != null)
		{
			while (levels.Count < count)
			{
				JToken jToken = ((levels.Count > 0) ? levels[levels.Count - 1] : null);
				levels.Add((jToken != null && jToken.Type != JTokenType.Null) ? jToken.DeepClone() : (whenEmpty?.DeepClone() ?? JValue.CreateNull()));
			}
		}
	}

	internal static void SetUpgradeCost(JObject root, EnchantingFeature feature, int level, List<CostEntry> cost)
	{
		if (!(root["UpgradeCosts"]?[feature.ToString()] is JArray jArray))
		{
			throw new InvalidDataException($"enchantingupgrades.json has no UpgradeCosts.{feature} array");
		}
		if (level < 0 || level >= jArray.Count)
		{
			throw new InvalidDataException($"enchantingupgrades.json: UpgradeCosts.{feature} has no level {level}");
		}
		JArray jArray2 = new JArray();
		foreach (CostEntry item in cost)
		{
			jArray2.Add(new JObject
			{
				["Item"] = item.Item.Trim(),
				["Amount"] = item.Amount
			});
		}
		jArray[level] = jArray2;
	}

	private static JToken Number(float value)
	{
		if (!(Math.Abs((double)value - Math.Round(value)) < 9.999999747378752E-06))
		{
			return new JValue(value);
		}
		return new JValue((int)Math.Round(value));
	}
}
