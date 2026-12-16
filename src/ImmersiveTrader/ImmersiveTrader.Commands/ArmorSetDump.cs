using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx;
using UnityEngine;

namespace ImmersiveTrader.Commands;

internal static class ArmorSetDump
{
	internal static string Run()
	{
		ObjectDB instance = ObjectDB.instance;
		if (instance == null)
		{
			return "Enter a world first.";
		}
		Dictionary<string, Recipe> dictionary = new Dictionary<string, Recipe>();
		foreach (Recipe recipe in instance.m_recipes)
		{
			if (recipe != null && recipe.m_item != null && recipe.m_enabled && !dictionary.ContainsKey(recipe.m_item.name))
			{
				dictionary[recipe.m_item.name] = recipe;
			}
		}
		SortedDictionary<string, List<ItemDrop>> sortedDictionary = new SortedDictionary<string, List<ItemDrop>>(StringComparer.OrdinalIgnoreCase);
		foreach (GameObject item in instance.m_items)
		{
			ItemDrop itemDrop = ((item != null) ? item.GetComponent<ItemDrop>() : null);
			ItemDrop.ItemData.SharedData sharedData = itemDrop?.m_itemData?.m_shared;
			if (sharedData != null && !string.IsNullOrEmpty(sharedData.m_setName))
			{
				if (!sortedDictionary.TryGetValue(sharedData.m_setName, out var value))
				{
					value = (sortedDictionary[sharedData.m_setName] = new List<ItemDrop>());
				}
				value.Add(itemDrop);
			}
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine($"Armor sets in this build: {sortedDictionary.Count}");
		foreach (KeyValuePair<string, List<ItemDrop>> item2 in sortedDictionary)
		{
			ItemDrop.ItemData.SharedData shared = item2.Value[0].m_itemData.m_shared;
			StatusEffect setStatusEffect = shared.m_setStatusEffect;
			stringBuilder.AppendLine();
			stringBuilder.AppendLine($"== {item2.Key}  (pieces for bonus: {shared.m_setSize})");
			if (setStatusEffect != null)
			{
				stringBuilder.AppendLine("   Bonus: " + L(setStatusEffect.m_name) + " - " + L(setStatusEffect.GetTooltipString()).Replace("\n", "; "));
			}
			foreach (ItemDrop item3 in item2.Value.OrderBy((ItemDrop d) => d.m_itemData.m_shared.m_itemType))
			{
				ItemDrop.ItemData.SharedData shared2 = item3.m_itemData.m_shared;
				stringBuilder.Append($"   - {L(shared2.m_name)} [{item3.name}] armor {shared2.m_armor}");
				if (dictionary.TryGetValue(item3.name, out var value2))
				{
					string arg = ((value2.m_craftingStation != null) ? L(value2.m_craftingStation.m_name) : "hand");
					string arg2 = string.Join(", ", from x in value2.m_resources
						where x?.m_resItem != null
						select $"{x.m_amount} {L(x.m_resItem.m_itemData.m_shared.m_name)} [{x.m_resItem.name}]");
					stringBuilder.AppendLine($" | {arg} lvl {value2.m_minStationLevel} | {arg2}");
				}
				else
				{
					stringBuilder.AppendLine(" | no recipe (drop/other)");
				}
			}
		}
		string text = Path.Combine(Paths.ConfigPath, "ImmersiveTrader-armor-sets.txt");
		File.WriteAllText(text, stringBuilder.ToString());
		Plugin.Log.LogInfo("Armor sets dumped to " + text);
		return stringBuilder.ToString();
		static string L(string s)
		{
			return s;
		}
	}
}
