using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace LongshipUpgrades;

internal static class ItemNameTokens
{
	[HarmonyPatch(typeof(Player), "Load")]
	private static class Player_Load_UpdateRegisters
	{
		private static void Prefix()
		{
			UpdateRegisters();
		}
	}

	private static readonly Dictionary<string, string> itemNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, GameObject> itemPrefabs = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, string> craftingStationNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private static List<GameObject> prefabs;
	private static List<GameObject> items;
	private static List<Recipe> recipes;
	private static (int Items, int Recipes, int Prefabs) revisions;

	internal static void Clear()
	{
		prefabs = items = null;
		recipes = null;
		itemNames.Clear();
		itemPrefabs.Clear();
		craftingStationNames.Clear();
	}

	internal static void UpdateRegisters()
	{
		if (!ObjectDB.instance)
		{
			return;
		}
		var db = ObjectDB.instance;
		var objects = ZNetScene.instance ? ZNetScene.instance.m_prefabs : null;
		var objectVersion = AllInOne.CommunityPatch.ListVersion<GameObject>.Read;
		var recipeVersion = AllInOne.CommunityPatch.ListVersion<Recipe>.Read;
		bool cacheable = objects != null && objectVersion != null && recipeVersion != null;
		var current = cacheable ? (objectVersion(db.m_items), recipeVersion(db.m_recipes), objectVersion(objects)) : default;
		if (cacheable && items == db.m_items && recipes == db.m_recipes && prefabs == objects && current == revisions) return;
		Clear();
		foreach (GameObject item in ObjectDB.instance.m_items)
		{
			if ((bool)item && item.TryGetComponent<ItemDrop>(out var component))
			{
				ItemDrop.ItemData.SharedData sharedData = component.m_itemData?.m_shared;
				if (sharedData != null && !string.IsNullOrWhiteSpace(sharedData.m_name))
				{
					RegisterItem(item.name, sharedData.m_name, item);
				}
			}
		}
		foreach (Recipe recipe in ObjectDB.instance.m_recipes)
		{
			RegisterCraftingStation(recipe?.m_craftingStation);
			RegisterCraftingStation(recipe?.m_repairStation);
		}
		if (!ZNetScene.instance)
		{
			return;
		}
		foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
		{
			if ((bool)prefab)
			{
				CraftingStation componentInChildren = prefab.GetComponentInChildren<CraftingStation>(includeInactive: true);
				if ((bool)componentInChildren)
				{
					RegisterCraftingStation(componentInChildren, prefab.name);
				}
			}
		}
		if (cacheable)
		{
			revisions = current;
			items = db.m_items;
			recipes = db.m_recipes;
			prefabs = objects;
		}
	}

	private static void RegisterItem(string prefabName, string itemNameToken, GameObject prefab)
	{
		if (!string.IsNullOrWhiteSpace(prefabName) && !string.IsNullOrWhiteSpace(itemNameToken) && (bool)prefab)
		{
			itemNames[prefabName] = itemNameToken;
			itemNames[itemNameToken] = itemNameToken;
			itemPrefabs[prefabName] = prefab;
			itemPrefabs[itemNameToken] = prefab;
		}
	}

	private static void RegisterCraftingStation(CraftingStation station, string prefabName = null)
	{
		if ((bool)station && !string.IsNullOrWhiteSpace(station.m_name))
		{
			string text = station.m_name.Trim();
			craftingStationNames[text] = text;
			string text2 = (string.IsNullOrWhiteSpace(prefabName) ? Utils.GetPrefabName(station.gameObject.name) : Utils.GetPrefabName(prefabName));
			if (!string.IsNullOrWhiteSpace(text2))
			{
				craftingStationNames[text2] = text;
			}
		}
	}

	internal static string GetItemName(this string input)
	{
		string text = input?.Trim() ?? string.Empty;
		string value;
		return itemNames.TryGetValue(text, out value) ? value : text;
	}

	internal static bool TryGetItemPrefab(string input, out GameObject prefab)
	{
		string key = input?.Trim() ?? string.Empty;
		if (itemPrefabs.Count == 0)
		{
			UpdateRegisters();
		}
		if (itemPrefabs.TryGetValue(key, out prefab) && (bool)prefab)
		{
			return true;
		}
		UpdateRegisters();
		if (itemPrefabs.TryGetValue(key, out prefab) && (bool)prefab)
		{
			return true;
		}
		prefab = null;
		return false;
	}

	internal static string GetCraftingStationName(this string input)
	{
		string text = input?.Trim() ?? string.Empty;
		if (string.IsNullOrWhiteSpace(text))
		{
			return string.Empty;
		}
		if (craftingStationNames.Count == 0)
		{
			UpdateRegisters();
		}
		if (craftingStationNames.TryGetValue(text, out var value))
		{
			return value;
		}
		UpdateRegisters();
		return craftingStationNames.TryGetValue(text, out value) ? value : text;
	}
}
