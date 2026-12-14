// Integration for Azumatt AAA_Crafting 2.1.12. One configuration file and one Harmony instance.
using System.IO;
using AzuAntiArthriticCrafting;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class BatchCraftModule
{
	internal static void Bind()
	{
		BatchCraftSettings.Bind();
		BatchGrant.Bind();
	}

	internal static void Start()
	{
		if (Settings.Dedicated) return;
		BatchCraftSettings.LoadAssets();
		MigratePreferences();
		BatchCraftSettings.Start();
	}

	internal static void Poll() => BatchGrant.Poll();

	private static void MigratePreferences()
	{
		if (!PlayerPrefs.HasKey(SaveKeys.CraftFavorites))
			PlayerPrefs.SetString(SaveKeys.CraftFavorites, PlayerPrefs.GetString("favoriteItems", ""));
		if (!PlayerPrefs.HasKey(SaveKeys.CraftTutorial))
			PlayerPrefs.SetInt(SaveKeys.CraftTutorial, PlayerPrefs.GetInt("AAA_HasSeenCraftingTutorial", 0));
	}
}
