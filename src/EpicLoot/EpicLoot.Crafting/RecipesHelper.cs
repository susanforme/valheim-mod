using System;
using Common;

namespace EpicLoot.Crafting;

public static class RecipesHelper
{
	public static RecipesConfig Config = new RecipesConfig();

	public static event Action OnSetupRecipeConfig;

	public static void Initialize(RecipesConfig config)
	{
		Config = config;
		OnSetupRecipeConfig?.Invoke();
		if (EpicLoot.IsObjectDBReady())
		{
			SetupRecipes();
		}
	}

	public static RecipesConfig GetCFG()
	{
		return Config;
	}

	public static void SetupRecipes()
	{
		PrefabCreator.Reset();
		foreach (RecipeConfig recipe in Config.recipes)
		{
			if (!string.IsNullOrEmpty(recipe.craftingStation))
			{
				PrefabCreator.AddNewRecipe(recipe.name, recipe.item, recipe);
			}
		}
	}
}
