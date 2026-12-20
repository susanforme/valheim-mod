using System.Collections.Generic;
using BepInEx.Configuration;
using Jotunn.Configs;

namespace Common;

public class RecipeDefinition
{
	public ConfigEntry<string> RecipeConfig { get; set; }

	public List<RecipeIngredient> RecipeItems { get; set; }

	public List<RequirementConfig> RecipeReqs { get; set; }

	public Recipe ResolvedRecipe { get; set; }
}
