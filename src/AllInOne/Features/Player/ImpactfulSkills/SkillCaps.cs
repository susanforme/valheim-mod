using System.Collections.Generic;
using BepInEx.Configuration;
using ImpactfulSkills.patches;
using UnityEngine;

namespace ImpactfulSkills;

internal static class SkillCaps
{
	private static Dictionary<Skills.SkillType, ConfigEntry<bool>> SkillToLevelCapConfigMap = new Dictionary<Skills.SkillType, ConfigEntry<bool>>();

	internal static void SetupSkillCapMap()
	{
		SkillToLevelCapConfigMap = new Dictionary<Skills.SkillType, ConfigEntry<bool>>
		{
			{
				Skills.SkillType.Swords,
				ValConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.Knives,
				ValConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.Clubs,
				ValConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.Polearms,
				ValConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.Spears,
				ValConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.Axes,
				ValConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.Bows,
				ValConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.ElementalMagic,
				ValConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.BloodMagic,
				ValConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.Crossbows,
				ValConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.Unarmed,
				ValConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.Blocking,
				ValConfig.BlockingBonusesPastLevel100
			},
			{
				Skills.SkillType.Pickaxes,
				ValConfig.MiningBonusesPastLevel100
			},
			{
				Skills.SkillType.WoodCutting,
				ValConfig.WoodcuttingBonusesPastLevel100
			},
			{
				Skills.SkillType.Jump,
				ValConfig.JumpBonusesPastLevel100
			},
			{
				Skills.SkillType.Sneak,
				ValConfig.SneakBonusesPastLevel100
			},
			{
				Skills.SkillType.Run,
				ValConfig.RunBonusesPastLevel100
			},
			{
				Skills.SkillType.Swim,
				ValConfig.SwimmingBonusesPastLevel100
			},
			{
				Skills.SkillType.Fishing,
				ValConfig.FishingBonusesPastLevel100
			},
			{
				Skills.SkillType.Cooking,
				ValConfig.CookingBonusesPastLevel100
			},
			{
				Skills.SkillType.Farming,
				ValConfig.FarmingBonusesPastLevel100
			},
			{
				Skills.SkillType.Crafting,
				ValConfig.CraftingBonusesPastLevel100
			},
			{
				Skills.SkillType.Dodge,
				ValConfig.DodgeBonusesPastLevel100
			},
			{
				Skills.SkillType.Ride,
				ValConfig.RideBonusesPastLevel100
			},
			{
				Hauling.HaulingSkill,
				ValConfig.HaulingBonusesPastLevel100
			},
			{
				AnimalWhisper.AnimalHandling,
				ValConfig.AnimalHandlingBonusesPastLevel100
			},
			{
				Voyaging.VoyagingSkill,
				ValConfig.VoyagerBonusesPastLevel100
			},
			{
				Forging.ForgingSkill,
				ValConfig.ForgingBonusesPastLevel100
			}
		};
	}

	public static float GetBonusSkillFactor(this Character character, Skills.SkillType skill, ConfigEntry<bool> pastLevel100 = null)
	{
		if (pastLevel100 == null && !SkillToLevelCapConfigMap.TryGetValue(skill, out pastLevel100))
		{
			Logger.LogWarning("Could not get skill cap config setting for " + skill.ToString() + ", will clamp skill factor to 0 - 1");
			return Mathf.Clamp01(character.GetSkillFactor(skill));
		}
		return BonusFactor(character.GetSkillFactor(skill), pastLevel100);
	}

	public static float GetBonusSkillLevel(this Character character, Skills.SkillType skill, ConfigEntry<bool> pastLevel100 = null)
	{
		if (pastLevel100 == null && !SkillToLevelCapConfigMap.TryGetValue(skill, out pastLevel100))
		{
			Logger.LogWarning("Could not get skill cap config setting for " + skill.ToString() + ", will clamp skill level to 0 - 100");
			return Mathf.Clamp(character.GetSkillLevel(skill), 0f, 100f);
		}
		return BonusLevel(character.GetSkillLevel(skill), pastLevel100);
	}

	public static float BonusFactor(float skillFactor, ConfigEntry<bool> pastLevel100)
	{
		if (!pastLevel100.Value)
		{
			return Mathf.Clamp01(skillFactor);
		}
		return Mathf.Max(0f, skillFactor);
	}

	public static float BonusLevel(float skillLevel, ConfigEntry<bool> pastLevel100)
	{
		if (!pastLevel100.Value)
		{
			return Mathf.Clamp(skillLevel, 0f, 100f);
		}
		return Mathf.Max(0f, skillLevel);
	}
}
