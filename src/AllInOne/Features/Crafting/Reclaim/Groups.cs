// Adapted from Azumatt Recycle_N_Reclaim 1.4.5. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using YamlDotNet.Serialization;

namespace AllInOne.Reclaim;

[HarmonyPatch(typeof(ObjectDB), "Awake")]
internal static class PredefinedGroupGrab
{
	[HarmonyPriority(0)]
	private static void Postfix(ObjectDB __instance)
	{
		if (ZNetScene.instance != null && !Settings.Dedicated)
		{
			ReclaimModule.ResetGroups();
			GroupUtils.CreatePredefinedGroups(__instance);
			Reclaimer.BuildRecipeCache(__instance);
		}
	}
}

internal static class GroupUtils
{
	public static string GetPrefabName(string name)
	{
		char[] anyOf = new char[2] { '(', ' ' };
		int num = name.IndexOfAny(anyOf);
		if (num >= 0)
		{
			return name.Substring(0, num);
		}
		return name;
	}

	internal static void CreatePredefinedGroups(ObjectDB db)
	{
		var materialGroups = new Dictionary<string, string>();
		var cultivator = db.GetItemPrefab("Cultivator")?.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_buildPieces;
		if (cultivator != null)
		{
			foreach (var prefab in cultivator.m_pieces)
			{
				if (!prefab) continue;
				var resources = prefab.GetComponent<Piece>()?.m_resources;
				if (resources?.Length != 1) continue;
				var key = resources[0]?.m_resItem?.m_itemData?.m_shared?.m_name;
				if (key == null || materialGroups.ContainsKey(key)) continue;
				var grown = prefab.GetComponent<Plant>()?.m_grownPrefabs?.FirstOrDefault();
				materialGroups[key] = grown != null && grown.GetComponent<Pickable>()?.m_amount > 1 ? "Crops" : "Seeds";
			}
		}
		foreach (string device in new[] { "smelter", "blastfurnace", "charcoal_kiln" })
		{
			var smelter = ZNetScene.instance.GetPrefab(device)?.GetComponent<Smelter>();
			if (smelter?.m_conversion == null) continue;
			foreach (var conversion in smelter.m_conversion)
			{
				string from = conversion?.m_from?.m_itemData?.m_shared?.m_name;
				string to = conversion?.m_to?.m_itemData?.m_shared?.m_name;
				if (from != null) materialGroups[from] = device == "charcoal_kiln" ? "Woods" : "Ores";
				if (to != null && device != "charcoal_kiln") materialGroups[to] = "Metals";
			}
		}
		materialGroups["$item_elderbark"] = "Woods";
		foreach (GameObject item in db.m_items)
		{
			if (item == null) continue;
			var componentInChildren = item.GetComponentInChildren<ItemDrop>();
			if (componentInChildren?.m_itemData?.m_shared?.m_name == null) continue;
			ItemDrop.ItemData.SharedData sharedData = componentInChildren.m_itemData.m_shared;
			string text = "";
			if ((double)sharedData.m_food > 0.0 && (double)sharedData.m_foodStamina > 0.0)
			{
				text = "Food";
			}
			if ((double)sharedData.m_food > 0.0 && (double)sharedData.m_foodStamina == 0.0)
			{
				text = "Potion";
			}
			else if (sharedData.m_itemType == ItemDrop.ItemData.ItemType.Fish)
			{
				text = "Fish";
			}
			switch (sharedData.m_itemType)
			{
			case ItemDrop.ItemData.ItemType.OneHandedWeapon:
			case ItemDrop.ItemData.ItemType.Bow:
			case ItemDrop.ItemData.ItemType.TwoHandedWeapon:
			case ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft:
				switch (sharedData.m_skillType)
				{
				case Skills.SkillType.Swords:
					text = "Swords";
					break;
				case Skills.SkillType.Bows:
					text = "Bows";
					break;
				case Skills.SkillType.Crossbows:
					text = "Crossbows";
					break;
				case Skills.SkillType.Axes:
					text = "Axes";
					break;
				case Skills.SkillType.Clubs:
					text = "Clubs";
					break;
				case Skills.SkillType.Knives:
					text = "Knives";
					break;
				case Skills.SkillType.Pickaxes:
					text = "Pickaxes";
					break;
				case Skills.SkillType.Polearms:
					text = "Polearms";
					break;
				case Skills.SkillType.Spears:
					text = "Spears";
					break;
				}
				break;
			case ItemDrop.ItemData.ItemType.Torch:
				text = "Equipment";
				break;
			case ItemDrop.ItemData.ItemType.Trophy:
				text = (new string[6] { "eikthyr", "elder", "bonemass", "dragonqueen", "goblinking", "SeekerQueen" }.Any(sharedData.m_name.EndsWith) ? "Boss Trophy" : "Trophy");
				break;
			case ItemDrop.ItemData.ItemType.Material:
				if (materialGroups.TryGetValue(sharedData.m_name, out var group)) text = group;
				break;
			case ItemDrop.ItemData.ItemType.Helmet:
				text = "Helmets";
				break;
			case ItemDrop.ItemData.ItemType.Chest:
			case ItemDrop.ItemData.ItemType.Legs:
			case ItemDrop.ItemData.ItemType.Hands:
			case ItemDrop.ItemData.ItemType.Shoulder:
				text = "Armor";
				break;
			case ItemDrop.ItemData.ItemType.Ammo:
			case ItemDrop.ItemData.ItemType.AmmoNonEquipable:
				text = "Ammunition";
				break;
			case ItemDrop.ItemData.ItemType.Utility:
				text = "Utilities";
				break;
			case ItemDrop.ItemData.ItemType.Tool:
				text = "Tools";
				break;
			case ItemDrop.ItemData.ItemType.Misc:
				text = "Miscellaneous";
				break;
			case ItemDrop.ItemData.ItemType.Customization:
				text = "Customizations";
				break;
			}
			var name = Utils.GetPrefabName(item);
			if (!string.IsNullOrEmpty(text)) AddItemToGroup(text, name);
			AddItemToGroup("All", name);
		}
	}

	private static void AddItemToGroup(string groupName, string prefabName)
	{
		if (!ReclaimModule.predefinedGroups.TryGetValue(groupName, out var items))
			ReclaimModule.predefinedGroups[groupName] = items = new HashSet<string>();
		if (!ReclaimModule.yamlData.Groups.TryGetValue(groupName, out var group))
			ReclaimModule.yamlData.Groups[groupName] = group = new List<string>();
		if (items.Add(prefabName)) group.Add(prefabName);
	}

	public static float? GetRecycleRateOverride(string prefabName)
	{
		Dictionary<string, float> dictionary = ReclaimModule.yamlData?.Reclaiming?.RecycleRates;
		if (dictionary == null || dictionary.Count == 0)
		{
			return null;
		}
		if (dictionary.TryGetValue(prefabName, out var value))
		{
			return Mathf.Clamp01(value);
		}
		foreach (KeyValuePair<string, float> item in dictionary)
		{
			if (ReclaimModule.yamlData.Groups.TryGetValue(item.Key, out var value2) && value2.Contains(prefabName))
			{
				return Mathf.Clamp01(item.Value);
			}
		}
		return null;
	}

	public static bool IsPrefabExcludedInReclaiming(string prefabName)
	{
		return IsPrefabExcludedInEntity(ReclaimModule.yamlData.Reclaiming, prefabName);
	}

	public static bool IsPrefabExcludedInInventory(string prefabName)
	{
		return IsPrefabExcludedInEntity(ReclaimModule.yamlData.Inventory, prefabName);
	}

	public static bool IsPrefabExcludedInContainer(string containerName, string prefabName)
	{
		if (ReclaimModule.yamlData.Containers.TryGetValue(containerName, out var value))
		{
			return IsPrefabExcludedInEntity(value, prefabName);
		}
		return false;
	}

	private static bool IsPrefabExcludedInEntity(Exclusions rules, string prefabName)
	{
		bool Matches(string reference) => reference == prefabName || (reference != null &&
			ReclaimModule.yamlData.Groups.TryGetValue(reference, out var group) && group.Contains(prefabName));
		return rules.IncludeOverride?.Any(Matches) != true && rules.Exclude?.Any(Matches) == true;
	}
}

internal class Root
{
	[YamlMember(Alias = "groups")]
	public Dictionary<string, List<string>> Groups { get; set; }

	[YamlMember(Alias = "containers")]
	public Dictionary<string, Exclusions> Containers { get; set; }

	[YamlMember(Alias = "reclaiming")]
	public Reclaiming Reclaiming { get; set; }

	[YamlMember(Alias = "inventory")]
	public Exclusions Inventory { get; set; }
}

internal class Exclusions
{
	[YamlMember(Alias = "exclude")]
	public List<string> Exclude { get; set; }

	[YamlMember(Alias = "includeOverride")]
	public List<string> IncludeOverride { get; set; }
}

internal sealed class Reclaiming : Exclusions
{
	[YamlMember(Alias = "recycleRates")]
	public Dictionary<string, float> RecycleRates { get; set; }
}
