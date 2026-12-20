using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;

namespace Common;

public static class PrefabCreator
{
	public static ManualLogSource Logger;

	public static Dictionary<string, CraftingStation> CraftingStations;

	public static T RequireComponent<T>(GameObject go) where T : Component
	{
		T val = go.GetComponent<T>();
		if (val == null)
		{
			val = go.AddComponent<T>();
		}
		return val;
	}

	public static void Reset()
	{
		CraftingStations = null;
	}

	private static void InitCraftingStations()
	{
		if (CraftingStations != null)
		{
			return;
		}
		CraftingStations = new Dictionary<string, CraftingStation>();
		foreach (Recipe recipe in ObjectDB.instance.m_recipes)
		{
			if (recipe.m_craftingStation != null && !CraftingStations.ContainsKey(recipe.m_craftingStation.name))
			{
				CraftingStations.Add(recipe.m_craftingStation.name, recipe.m_craftingStation);
			}
		}
	}

	public static Recipe CreateRecipe(string name, string itemId, RecipeConfig recipeConfig)
	{
		InitCraftingStations();
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(itemId);
		if (itemPrefab == null)
		{
			Logger?.LogWarning("[PrefabCreator] Could not find item prefab (" + itemId + ")");
			return null;
		}
		Recipe recipe = ScriptableObject.CreateInstance<Recipe>();
		recipe.name = name;
		recipe.m_amount = recipeConfig.amount;
		recipe.m_minStationLevel = recipeConfig.minStationLevel;
		recipe.m_item = itemPrefab.GetComponent<ItemDrop>();
		recipe.m_enabled = recipeConfig.enabled;
		if (!string.IsNullOrEmpty(recipeConfig.craftingStation))
		{
			if (!CraftingStations.ContainsKey(recipeConfig.craftingStation))
			{
				Logger?.LogWarning("[PrefabCreator] Could not find crafting station (" + itemId + "): " + recipeConfig.craftingStation);
				string text = string.Join(", ", CraftingStations.Keys);
				Logger?.LogInfo("[PrefabCreator] Available Stations: " + text);
			}
			else
			{
				recipe.m_craftingStation = CraftingStations[recipeConfig.craftingStation];
			}
		}
		if (!string.IsNullOrEmpty(recipeConfig.repairStation))
		{
			if (!CraftingStations.ContainsKey(recipeConfig.repairStation))
			{
				Logger?.LogWarning("[PrefabCreator] Could not find repair station (" + itemId + "): " + recipeConfig.repairStation);
				string text2 = string.Join(", ", CraftingStations.Keys);
				Logger?.LogInfo("[PrefabCreator] Available Stations: " + text2);
			}
			else
			{
				recipe.m_repairStation = CraftingStations[recipeConfig.repairStation];
			}
		}
		List<Piece.Requirement> list = new List<Piece.Requirement>();
		foreach (RecipeRequirementConfig resource in recipeConfig.resources)
		{
			GameObject itemPrefab2 = ObjectDB.instance.GetItemPrefab(resource.item);
			if (itemPrefab2 == null)
			{
				Logger?.LogError("[PrefabCreator] Could not find requirement item (" + itemId + "): " + resource.item);
				continue;
			}
			list.Add(new Piece.Requirement
			{
				m_amount = resource.amount,
				m_resItem = itemPrefab2.GetComponent<ItemDrop>()
			});
		}
		recipe.m_resources = list.ToArray();
		return recipe;
	}

	public static Recipe AddNewRecipe(string name, string itemId, RecipeConfig recipeConfig)
	{
		Recipe recipe = CreateRecipe(name, itemId, recipeConfig);
		if (recipe == null)
		{
			Logger?.LogError("[PrefabCreator] Failed to create recipe (" + name + ")");
			return null;
		}
		return AddNewRecipe(recipe);
	}

	public static Recipe AddNewRecipe(Recipe recipe)
	{
		int num = ObjectDB.instance.m_recipes.RemoveAll((Recipe x) => x.name == recipe.name);
		if (num > 0)
		{
			Logger?.LogInfo($"[PrefabCreator] Removed recipe ({recipe.name}): {num}");
		}
		ObjectDB.instance.m_recipes.Add(recipe);
		Logger?.LogInfo("[PrefabCreator] Added recipe: " + recipe.name);
		return recipe;
	}
}
