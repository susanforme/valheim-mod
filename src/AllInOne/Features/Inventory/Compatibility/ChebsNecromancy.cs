using Bags = global::AdventureBackpacks.AdventureBackpacks;
using System;
using System.Collections.Generic;
using System.IO;
using AdventureBackpacks.API;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;

namespace AllInOne.InventoryFeatures.Compatibility;

public static class ChebsNecromancy
{
	public static void SetupNecromancyBackpackUsingApi()
	{
		string text = "SetEffect_NecromancyArmor";
		string text2 = "chebgonaz";
		string path = "Assets";
		string text3 = "";
		string str = "friendlyskeletonwand_necromancy_skill";
		StatusEffect statusEffect = null;
		if (!ABAPI.IsLoaded())
		{
			return;
		}
		PluginInfo pluginInfo = Chainloader.PluginInfos["com.chebgonaz.ChebsNecromancy"];
		text3 = Path.Combine(Paths.PluginPath, Path.GetDirectoryName(pluginInfo.Location) ?? "", path, text2);
		if (!File.Exists(text3))
		{
			text3 = Path.Combine(Paths.PluginPath, Path.GetDirectoryName(pluginInfo.Location) ?? "", text2);
		}
		AssetBundle assetBundle = ((!File.Exists(text3)) ? null : AssetBundle.LoadFromFile(text3));
		if (assetBundle == null)
		{
			Bags.Log.Error("Can't find Asset Bundle for Status Effect: " + text + " - Effect Not Registered");
			return;
		}
		Skills.SkillType skillLevel = (Skills.SkillType)Math.Abs(str.GetStableHashCode());
		try
		{
			SE_Stats sE_Stats = assetBundle.LoadAsset<SE_Stats>(text);
			if (sE_Stats != null)
			{
				sE_Stats.m_skillLevel = skillLevel;
				sE_Stats.m_skillLevelModifier = 10f;
			}
			statusEffect = sE_Stats;
		}
		finally
		{
			assetBundle.Unload(unloadAllLoadedObjects: false);
		}
		ABAPI.RegisterEffect(new ABAPI.EffectDefinition("Necromancy Armor Effect", "Necromancy Armor Effect", text, "When activated the backpack provides the Necromancy Armor effect from Cheb's Necromancy", statusEffect));
		AssetBundle assetBundle2 = Utilities.LoadAssetBundle("chebsbackpack", "Assets.Bundles");
		if (assetBundle2 == null)
		{
			Bags.Log.Warning("Asset Bundle Not Found");
			return;
		}
		string prefabName = "BackpackNecromancy";
		ABAPI.RegisterBackpack(new ABAPI.BackpackDefinition(assetBundle2, prefabName)
		{
			ItemName = "$item_friendlyskeletonwand_spectralshroud_backpack",
			CraftingTable = "piece_workbench",
			StationLevel = 1,
			MaxRequiredStationLevel = 4,
			RecipeIngredients =
			{
				new ABAPI.RecipeIngredient("ChebGonaz_SpectralShroud", 1),
				new ABAPI.RecipeIngredient("TrollHide", 5)
			},
			UpgradeIngredients =
			{
				new ABAPI.RecipeIngredient("Chain", 1),
				new ABAPI.RecipeIngredient("TrollHide", 5)
			},
			UpgraderIngredients =
			{
				new ABAPI.RecipeIngredient("Upgrader1Armor", 1)
			},
			DropsFrom =
			{
				new ABAPI.DropTarget("ChebGonaz_GuardianWraith", 0.002f)
			},
			BackpackBiome = (BackpackBiomes.BlackForest | BackpackBiomes.EffectBiome1),
			BackpackSizeByQuality =
			{
				{
					1,
					new Vector2(3f, 3f)
				},
				{
					2,
					new Vector2(4f, 3f)
				},
				{
					3,
					new Vector2(5f, 3f)
				},
				{
					4,
					new Vector2(6f, 3f)
				}
			},
			WeightMultiplier = 20f,
			EffectsToApply = {
			{
				BackpackBiomes.EffectBiome1,
				new KeyValuePair<StatusEffect, int>(statusEffect, 1)
			} },
			ItemSetStatusEffect = statusEffect
		});
	}
}
