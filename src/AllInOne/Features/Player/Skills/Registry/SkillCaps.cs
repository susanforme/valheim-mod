using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne.SkillFeatures;

internal static class SkillCaps
{
	private static Dictionary<Skills.SkillType, ConfigEntry<bool>> SkillToLevelCapConfigMap = new Dictionary<Skills.SkillType, ConfigEntry<bool>>();

	internal static void SetupSkillCapMap()
	{
		SkillToLevelCapConfigMap = new Dictionary<Skills.SkillType, ConfigEntry<bool>>
		{
			{
				Skills.SkillType.Swords,
				PerkConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.Knives,
				PerkConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.Clubs,
				PerkConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.Polearms,
				PerkConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.Spears,
				PerkConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.Axes,
				PerkConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.Bows,
				PerkConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.ElementalMagic,
				PerkConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.BloodMagic,
				PerkConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.Crossbows,
				PerkConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.Unarmed,
				PerkConfig.WeaponSkillBonusesPastLevel100
			},
			{
				Skills.SkillType.Blocking,
				PerkConfig.BlockingBonusesPastLevel100
			},
			{
				Skills.SkillType.Pickaxes,
				PerkConfig.MiningBonusesPastLevel100
			},
			{
				Skills.SkillType.WoodCutting,
				PerkConfig.WoodcuttingBonusesPastLevel100
			},
			{
				Skills.SkillType.Jump,
				PerkConfig.JumpBonusesPastLevel100
			},
			{
				Skills.SkillType.Sneak,
				PerkConfig.SneakBonusesPastLevel100
			},
			{
				Skills.SkillType.Run,
				PerkConfig.RunBonusesPastLevel100
			},
			{
				Skills.SkillType.Swim,
				PerkConfig.SwimmingBonusesPastLevel100
			},
			{
				Skills.SkillType.Fishing,
				PerkConfig.FishingBonusesPastLevel100
			},
			{
				Skills.SkillType.Cooking,
				PerkConfig.CookingBonusesPastLevel100
			},
			{
				Skills.SkillType.Farming,
				PerkConfig.FarmingBonusesPastLevel100
			},
			{
				Skills.SkillType.Crafting,
				PerkConfig.CraftingBonusesPastLevel100
			},
			{
				Skills.SkillType.Dodge,
				PerkConfig.DodgeBonusesPastLevel100
			},
			{
				Skills.SkillType.Ride,
				PerkConfig.RideBonusesPastLevel100
			},
			{
				Hauling.HaulingSkill,
				PerkConfig.HaulingBonusesPastLevel100
			},
			{
				AnimalWhisper.AnimalHandling,
				PerkConfig.AnimalHandlingBonusesPastLevel100
			},
			{
				Voyaging.VoyagingSkill,
				PerkConfig.VoyagerBonusesPastLevel100
			},
			{
				Forging.ForgingSkill,
				PerkConfig.ForgingBonusesPastLevel100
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
