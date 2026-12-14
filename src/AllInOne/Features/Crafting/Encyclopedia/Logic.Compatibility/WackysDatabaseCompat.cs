using System;
using System.Collections.Generic;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace VNEI.Logic.Compatibility;

public static class WackysDatabaseCompat
{
	public static Dictionary<Recipe, bool> RequiredUpgradeItemsString = new Dictionary<Recipe, bool>();

	public static Dictionary<Recipe, bool> RequiredCraftItemsString = new Dictionary<Recipe, bool>();

	public static bool WackyMoleDatabaseLoaded { get; private set; }

	public static void Init()
	{
		WackyMoleDatabaseLoaded = Chainloader.PluginInfos.ContainsKey("WackyMole.WackysDatabase");
		if (WackyMoleDatabaseLoaded)
		{
			Type type = AccessTools.TypeByName("wackydatabase.WMRecipeCust, WackysDatabase");
			if (type != null &&
				AccessTools.Field(type, "RequiredUpgradeItemsString")?.GetValue(null) is Dictionary<Recipe, bool> upgrades &&
				AccessTools.Field(type, "RequiredCraftItemsString")?.GetValue(null) is Dictionary<Recipe, bool> crafts)
			{
				RequiredUpgradeItemsString = upgrades;
				RequiredCraftItemsString = crafts;
			}
			else
			{
				WackyMoleDatabaseLoaded = false;
				Log.LogWarning(Loc.T("WackysDatabaseCompat.WackysDatabase_recipes_missing_Check_the_version"));
			}
		}
	}

	public static bool HasRecipeEnableOverride(Recipe recipe)
	{
		if (!WackyMoleDatabaseLoaded)
		{
			return false;
		}
		if (RequiredUpgradeItemsString.TryGetValue(recipe, out var value) && value)
		{
			return true;
		}
		if (RequiredCraftItemsString.TryGetValue(recipe, out value) && value)
		{
			return true;
		}
		return false;
	}

	public static bool CanBeCrafted(Recipe recipe)
	{
		if (!WackyMoleDatabaseLoaded)
		{
			return true;
		}
		if (RequiredUpgradeItemsString.TryGetValue(recipe, out var value) && value)
		{
			return false;
		}
		return true;
	}

	public static bool CanBeUpgraded(Recipe recipe)
	{
		if (!WackyMoleDatabaseLoaded)
		{
			return true;
		}
		if (RequiredCraftItemsString.TryGetValue(recipe, out var value) && value)
		{
			return false;
		}
		return true;
	}
}
