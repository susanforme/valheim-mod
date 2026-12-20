using System;
using System.Collections.Generic;
using EpicLoot.Adventure;
using EpicLoot.Crafting;

namespace EpicLoot;

public static class TemperMan
{
	public const int MaxRequirementRows = 4;

	public static Dictionary<ItemRarity, TemperRequirement[]> costMap = new Dictionary<ItemRarity, TemperRequirement[]>();

	private static readonly HashSet<string> WarnedInvalidPrefabs = new HashSet<string>();

	public static void ApplyConfig(TemperingConfig config)
	{
		WarnedInvalidPrefabs.Clear();
		costMap = new Dictionary<ItemRarity, TemperRequirement[]>();
		if (config?.CostsByRarity == null || config.CostsByRarity.Count == 0)
		{
			EpicLoot.LogWarning("Tempering: adventuredata.json has no Tempering.CostsByRarity entries, so nothing can be tempered. An on-disk adventuredata.json predating the Tempering block will do this - add the block or delete the file to pick the shipped one back up.");
			return;
		}
		foreach (KeyValuePair<ItemRarity, List<ItemAmountConfig>> item in config.CostsByRarity)
		{
			ItemRarity key = item.Key;
			if (item.Value == null)
			{
				EpicLoot.LogWarning($"Tempering: rarity {key} has a null cost list, treating it as " + "not temperable. Use [] for a temperable rarity that costs nothing.");
				continue;
			}
			List<TemperRequirement> list = new List<TemperRequirement>();
			foreach (ItemAmountConfig item2 in item.Value)
			{
				if (item2 == null || string.IsNullOrWhiteSpace(item2.Item))
				{
					EpicLoot.LogWarning($"Tempering: skipping cost entry with no Item name for rarity {key}.");
				}
				else if (item2.Amount <= 0)
				{
					EpicLoot.LogWarning($"Tempering: skipping cost entry '{item2.Item}' for rarity {key}, Amount must be greater than 0.");
				}
				else
				{
					list.Add(new TemperRequirement(item2.Item, item2.Amount));
				}
			}
			if (list.Count > 4)
			{
				EpicLoot.LogWarning($"Tempering: rarity {key} has {list.Count} cost entries, " + $"but the temper panel only displays {4}. All of them are still required and consumed.");
			}
			costMap[key] = list.ToArray();
		}
	}

	public static bool IsTemperableRarity(ItemRarity rarity)
	{
		return costMap.ContainsKey(rarity);
	}

	public static TemperRequirement[] GetRequirements(ItemRarity rarity)
	{
		if (!costMap.TryGetValue(rarity, out var value))
		{
			return Array.Empty<TemperRequirement>();
		}
		return value;
	}

	public static TemperRequirement[] GetResolvedRequirements(ItemRarity rarity)
	{
		TemperRequirement[] requirements = GetRequirements(rarity);
		List<TemperRequirement> list = new List<TemperRequirement>(requirements.Length);
		TemperRequirement[] array = requirements;
		foreach (TemperRequirement temperRequirement in array)
		{
			if (temperRequirement.isValid)
			{
				list.Add(temperRequirement);
			}
			else if (WarnedInvalidPrefabs.Add($"{rarity}:{temperRequirement.prefab}"))
			{
				EpicLoot.LogWarning($"Tempering: cost item '{temperRequirement.prefab}' for rarity {rarity} " + "could not be found, skipping that requirement.");
			}
		}
		return list.ToArray();
	}
}
