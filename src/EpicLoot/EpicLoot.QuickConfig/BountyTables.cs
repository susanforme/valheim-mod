using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EpicLoot.Adventure;
using EpicLoot.Biomes;
using EpicLoot.Config;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace EpicLoot.QuickConfig;

internal static class BountyTables
{
	private static readonly string[] EditedProperties = new string[5] { "Biome", "TargetID", "RewardGold", "RewardIron", "RewardCoins" };

	internal static BountiesValue Read()
	{
		JObject root;
		try
		{
			string path = Path.Combine(ELConfig.GetOverhaulDirectoryPath(), "adventuredata.json");
			if (!File.Exists(path))
			{
				return null;
			}
			root = JObject.Parse(File.ReadAllText(path));
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarning("Quick Configure could not read adventuredata.json for the bounty editor: " + ex.Message);
			return null;
		}
		return Read(root);
	}

	internal static BountiesValue Read(JObject root)
	{
		if (!(root?["Bounties"]?["Targets"] is JArray jArray))
		{
			return null;
		}
		BountiesValue bountiesValue = new BountiesValue();
		foreach (JToken item in jArray)
		{
			if (item is JObject jObject)
			{
				string text = ((string?)jObject["Biome"]) ?? "";
				if (!bountiesValue.Entries.TryGetValue(text, out var value))
				{
					value = new List<BountyEntry>();
					bountiesValue.Entries[text] = value;
					bountiesValue.FileBiomes.Add(text);
				}
				JObject jObject2 = (JObject)jObject.DeepClone();
				string[] editedProperties = EditedProperties;
				foreach (string propertyName in editedProperties)
				{
					jObject2.Remove(propertyName);
				}
				value.Add(new BountyEntry
				{
					TargetID = (((string?)jObject["TargetID"]) ?? ""),
					RewardIron = ((int?)jObject["RewardIron"]).GetValueOrDefault(),
					RewardGold = ((int?)jObject["RewardGold"]).GetValueOrDefault(),
					RewardCoins = ((int?)jObject["RewardCoins"]).GetValueOrDefault(),
					Extra = (jObject2.HasValues ? jObject2 : null)
				});
			}
		}
		bountiesValue.BiomeOrder.AddRange(bountiesValue.FileBiomes);
		try
		{
			foreach (BiomeDefinition definition in BiomeDataManager.BiomesInOrder)
			{
				if (!string.IsNullOrEmpty(definition?.Name) && !bountiesValue.FileBiomes.Any((string name) => string.Equals(name, definition.Name, StringComparison.OrdinalIgnoreCase) || (BiomeDataManager.TryResolve(name, out var biome) && biome == definition.Biome)))
				{
					bountiesValue.BiomeOrder.Add(definition.Name);
					bountiesValue.Entries[definition.Name] = new List<BountyEntry>();
				}
			}
		}
		catch (Exception)
		{
		}
		return bountiesValue;
	}

	internal static IList<string> MonsterNames()
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		try
		{
			if (ZNetScene.instance != null && ZNetScene.instance.m_prefabs != null)
			{
				foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
				{
					if (!(prefab == null) && !(prefab.GetComponent<Character>() == null) && !(prefab.GetComponent<Player>() != null))
					{
						hashSet.Add(prefab.name);
					}
				}
			}
			else
			{
				List<BountyTargetConfig> list = AdventureDataManager.Config?.Bounties?.Targets;
				if (list != null)
				{
					foreach (BountyTargetConfig item in list)
					{
						if (!string.IsNullOrEmpty(item?.TargetID))
						{
							hashSet.Add(item.TargetID);
						}
					}
				}
				LootTable[] array = LootRoller.Config?.LootTables;
				if (array != null)
				{
					LootTable[] array2 = array;
					foreach (LootTable lootTable in array2)
					{
						if (lootTable != null && !string.IsNullOrEmpty(lootTable.RefObject) && !string.IsNullOrEmpty(lootTable.Object))
						{
							hashSet.Add(lootTable.Object);
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarning("Quick Configure could not list monsters for the bounty picker: " + ex.Message);
		}
		if (hashSet.Count <= 0)
		{
			return null;
		}
		return hashSet.OrderBy((string name) => name, StringComparer.OrdinalIgnoreCase).ToList();
	}
}
