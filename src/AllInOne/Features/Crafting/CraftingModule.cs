using AllInOne.Recipes;
using AllInOne.RecipePins;
using UnityEngine;

namespace AllInOne;

internal static class CraftingModule
{
	internal static readonly CraftProgress Progress = new();

	internal static void Bind()
	{
		ReclaimModule.Bind();
		RecipeSettings.Bind();
		BatchGrant.Bind();
		Encyclopedia.EncyclopediaModule.Initialize();
		PinModule.Initialize();
	}

	internal static void Start(GameObject host)
	{
		ReclaimModule.Start(host);
		if (Settings.Dedicated) return;
		RecipeSettings.LoadAssets();
		MigratePreferences();
		RecipeSettings.Start();
	}

	internal static void Tick()
	{
		CraftFromContainers.PollAuthority();
		BatchGrant.Poll();
		ReclaimModule.Tick();
		Encyclopedia.EncyclopediaModule.Tick();
		if (!Settings.Dedicated) PinModule.Tick();
	}

	internal static int MaxCrafts(Player player, Recipe recipe) =>
		CraftQueue.MaxCrafts(player, recipe, null);

	internal static void Shutdown()
	{
		PinModule.Shutdown();
		Encyclopedia.EncyclopediaModule.Shutdown();
		Progress.Reset();
	}

	private static void MigratePreferences()
	{
		if (!PlayerPrefs.HasKey(SaveKeys.CraftFavorites))
			PlayerPrefs.SetString(SaveKeys.CraftFavorites, PlayerPrefs.GetString("favoriteItems", ""));
		if (!PlayerPrefs.HasKey(SaveKeys.CraftTutorial))
			PlayerPrefs.SetInt(SaveKeys.CraftTutorial, PlayerPrefs.GetInt("AAA_HasSeenCraftingTutorial", 0));
	}
}
