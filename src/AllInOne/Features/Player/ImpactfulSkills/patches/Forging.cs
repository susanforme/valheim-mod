using System;
using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using Jotunn.Configs;
using Jotunn.Managers;
using UnityEngine;

namespace ImpactfulSkills.patches;

internal static class Forging
{
	[HarmonyPatch(typeof(CraftingStation), "GetLevel")]
	private static class StationLevelBonusPatch
	{
		private static void Postfix(CraftingStation __instance, ref int __result)
		{
			if (!(Player.m_localPlayer == null))
			{
				__result += StationLevelBonus(Player.m_localPlayer, __instance.m_name);
			}
		}
	}

	public static Skills.SkillType ForgingSkill = Skills.SkillType.None;

	private static HashSet<string> Tier1Stations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static HashSet<string> Tier2Stations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static Dictionary<string, float> StationXPWeights = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

	private static HashSet<string> NoXPItems = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static HashSet<string> MetalIngredients = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	public static void SetupForgingSkill()
	{
		SkillConfig skillConfig = new SkillConfig();
		skillConfig.Name = "$skill_Forging";
		skillConfig.Description = "$skill_Forging_description";
		Sprite sprite = ImpactfulSkills.EmbeddedResourceBundle.LoadAsset<Sprite>("Assets/Custom/Icons/skill_icons/Forge.png");
		if (sprite == null)
		{
			sprite = ImpactfulSkills.EmbeddedResourceBundle.LoadAsset<Sprite>("Assets/Custom/Icons/skill_icons/gatherer.png");
		}
		skillConfig.Icon = sprite;
		skillConfig.Identifier = "midnightsfx.forging";
		skillConfig.IncreaseStep = 1f;
		ForgingSkill = SkillManager.Instance.AddSkill(skillConfig);
		ConsoleSkillNames.Register(skillConfig);
		Tier1Stations = ParseNameList(ValConfig.StationBonusTier1Stations.Value);
		Tier2Stations = ParseNameList(ValConfig.StationBonusTier2Stations.Value);
		StationXPWeights = ParseStationXPWeights(ValConfig.ForgingStationXPWeights.Value);
		NoXPItems = ParseNameList(ValConfig.ForgingNoXPItems.Value);
		MetalIngredients = ParseNameList(ValConfig.ForgingMetalIngredients.Value);
		ValConfig.StationBonusTier1Stations.SettingChanged += delegate
		{
			Tier1Stations = ParseNameList(ValConfig.StationBonusTier1Stations.Value);
		};
		ValConfig.StationBonusTier2Stations.SettingChanged += delegate
		{
			Tier2Stations = ParseNameList(ValConfig.StationBonusTier2Stations.Value);
		};
		ValConfig.ForgingStationXPWeights.SettingChanged += delegate
		{
			StationXPWeights = ParseStationXPWeights(ValConfig.ForgingStationXPWeights.Value);
		};
		ValConfig.ForgingNoXPItems.SettingChanged += delegate
		{
			NoXPItems = ParseNameList(ValConfig.ForgingNoXPItems.Value);
		};
		ValConfig.ForgingMetalIngredients.SettingChanged += delegate
		{
			MetalIngredients = ParseNameList(ValConfig.ForgingMetalIngredients.Value);
		};
	}

	private static HashSet<string> ParseNameList(string value)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		string[] array = value.Split(new char[1] { ',' });
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length > 0)
			{
				hashSet.Add(text);
			}
		}
		return hashSet;
	}

	private static bool ListMatches(HashSet<string> names, string name)
	{
		if (names.Contains(name))
		{
			return true;
		}
		foreach (string name2 in names)
		{
			if (name2.Length > 1 && name2.EndsWith("*") && name.StartsWith(name2.Substring(0, name2.Length - 1), StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	private static Dictionary<string, float> ParseStationXPWeights(string value)
	{
		Dictionary<string, float> dictionary = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
		string[] array = value.Split(new char[1] { ',' });
		foreach (string text in array)
		{
			string[] array2 = text.Split(new char[1] { ':' });
			string text2 = array2[0].Trim();
			if (text2.Length != 0)
			{
				float value2 = 1f;
				if (array2.Length > 1 && float.TryParse(array2[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
				{
					value2 = result;
				}
				else if (array2.Length > 1)
				{
					Logger.LogWarning("Could not read the XP multiplier in ForgingStationXPWeights entry '" + text + "', using 1.");
				}
				dictionary[text2] = value2;
			}
		}
		return dictionary;
	}

	internal static float ForgingLevel(Player player)
	{
		return player.GetSkillLevel(ForgingSkill);
	}

	internal static int StationLevelBonus(Player player, string stationName)
	{
		if (!ValConfig.EnableForging.Value || player == null || string.IsNullOrEmpty(stationName))
		{
			return 0;
		}
		float num = ForgingLevel(player);
		int num2 = 0;
		if (ValConfig.EnableStationBonusTier1.Value && num >= (float)ValConfig.StationBonusTier1Level.Value && Tier1Stations.Contains(stationName))
		{
			num2 += ValConfig.StationBonusTier1Amount.Value;
		}
		if (ValConfig.EnableStationBonusTier2.Value && num >= (float)ValConfig.StationBonusTier2Level.Value && Tier2Stations.Contains(stationName))
		{
			num2 += ValConfig.StationBonusTier2Amount.Value;
		}
		return num2;
	}

	internal static float ItemXPMultiplier(Recipe recipe)
	{
		if (recipe == null || recipe.m_item == null)
		{
			return 1f;
		}
		if (ListMatches(NoXPItems, recipe.m_item.gameObject.name))
		{
			return 0f;
		}
		if (recipe.m_resources != null)
		{
			Piece.Requirement[] resources = recipe.m_resources;
			foreach (Piece.Requirement requirement in resources)
			{
				if (requirement.m_resItem != null && ListMatches(MetalIngredients, requirement.m_resItem.gameObject.name))
				{
					return 1f;
				}
			}
		}
		return ValConfig.ForgingNonMetalXPMultiplier.Value;
	}

	internal static void GrantCraftXP(Player player, ForgedItems.CraftContext craft)
	{
		if (!ValConfig.EnableForging.Value || player == null)
		{
			return;
		}
		float num = ItemXPMultiplier(craft.Recipe);
		if (num <= 0f)
		{
			return;
		}
		float num2 = 0f;
		if (craft.AtUpgrader)
		{
			if (!craft.RefineAttempted)
			{
				return;
			}
			num2 = ValConfig.ForgingRefineAttemptXP.Value * (float)craft.TargetQuality;
			if (craft.RefineSucceeded)
			{
				num2 *= ValConfig.ForgingRefineSuccessXPMultiplier.Value;
			}
			goto IL_0126;
		}
		if (craft.Produced == null)
		{
			return;
		}
		string text = ((craft.Station != null) ? craft.Station.m_name : null);
		float value = 1f;
		int num3;
		if (text != null)
		{
			num3 = (StationXPWeights.TryGetValue(text, out value) ? 1 : 0);
			if (num3 != 0)
			{
				goto IL_00ba;
			}
		}
		else
		{
			num3 = 0;
		}
		value = 1f;
		goto IL_00ba;
		IL_0126:
		num2 *= num;
		if (!(num2 <= 0f))
		{
			Logger.LogDebug(string.Format("Forging XP {0} for {1} (upgrade: {2}, refinement: {3}, item multiplier: {4}).", new object[5] { num2, craft.PrefabName, craft.IsUpgrade, craft.AtUpgrader, num }));
			player.RaiseSkill(ForgingSkill, num2);
		}
		return;
		IL_00ba:
		if (num3 != 0)
		{
			num2 += ValConfig.ForgingStationCraftXP.Value * value * (float)craft.Multiplier;
		}
		if (craft.Forgeable)
		{
			num2 = ((!craft.IsUpgrade) ? (num2 + ValConfig.ForgingEquipmentCraftXP.Value * value * (float)Mathf.Max(1, craft.Recipe.m_minStationLevel) * (float)craft.Multiplier) : (num2 + ValConfig.ForgingUpgradeXP.Value * value * (float)craft.TargetQuality));
		}
		goto IL_0126;
	}
}
