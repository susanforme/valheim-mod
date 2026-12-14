using System;
using System.Collections.Generic;
using ImpactfulSkills.modules.Multiplant;
using UnityEngine;

namespace ImpactfulSkills.patches;

internal static class SkillPerks
{
	internal class Perk
	{
		public string Name;

		public Func<bool> Enabled;

		public Func<float> Level;

		public Func<float, float, bool> Reached;

		public string Description => Name + "_description";
	}

	private static readonly Skills.SkillType[] EquipSkills = new Skills.SkillType[14]
	{
		Skills.SkillType.Swords,
		Skills.SkillType.Knives,
		Skills.SkillType.Clubs,
		Skills.SkillType.Polearms,
		Skills.SkillType.Spears,
		Skills.SkillType.Axes,
		Skills.SkillType.Bows,
		Skills.SkillType.Crossbows,
		Skills.SkillType.Unarmed,
		Skills.SkillType.ElementalMagic,
		Skills.SkillType.BloodMagic,
		Skills.SkillType.Pickaxes,
		Skills.SkillType.Blocking,
		Skills.SkillType.Fishing
	};

	private static readonly Skills.SkillType[] AttackStaminaSkills = new Skills.SkillType[8]
	{
		Skills.SkillType.Swords,
		Skills.SkillType.Knives,
		Skills.SkillType.Clubs,
		Skills.SkillType.Polearms,
		Skills.SkillType.Spears,
		Skills.SkillType.Axes,
		Skills.SkillType.Unarmed,
		Skills.SkillType.Pickaxes
	};

	private static Dictionary<Skills.SkillType, List<Perk>> perks;

	internal static Dictionary<Skills.SkillType, List<Perk>> BySkill => perks ?? (perks = Build());

	private static Dictionary<Skills.SkillType, List<Perk>> Build()
	{
		Dictionary<Skills.SkillType, List<Perk>> all = new Dictionary<Skills.SkillType, List<Perk>>();
		AddInnate(Skills.SkillType.WoodCutting, "$perk_woodcutting_damage", () => ValConfig.EnableWoodcutting.Value);
		AddInnate(Skills.SkillType.WoodCutting, "$perk_woodcutting_yield", () => ValConfig.EnableWoodcutting.Value);
		AddInnate(Skills.SkillType.Pickaxes, "$perk_mining_damage", () => ValConfig.EnableMining.Value);
		AddInnate(Skills.SkillType.Pickaxes, "$perk_mining_yield", () => ValConfig.EnableMining.Value);
		Add(Skills.SkillType.Pickaxes, "$unlock_mining_crit", () => ValConfig.EnableMining.Value && ValConfig.EnableMiningCritHit.Value, () => ValConfig.RequiredLevelForMiningCrit.Value, (float _, float factor) => Mathf.Round(factor * 100f) >= (float)ValConfig.RequiredLevelForMiningCrit.Value);
		Add(Skills.SkillType.Pickaxes, "$unlock_rockbreaker", () => ValConfig.EnableMining.Value && ValConfig.EnableMiningRockBreaker.Value, () => ValConfig.RockBreakerRequiredLevel.Value, (float _, float factor) => Mathf.Round(factor * 100f) >= (float)ValConfig.RockBreakerRequiredLevel.Value);
		Add(Skills.SkillType.Pickaxes, "$unlock_aoe_mining", () => ValConfig.EnableMining.Value && ValConfig.EnableMiningAOE.Value, () => ValConfig.MiningAOELevel.Value, (float _, float factor) => Mathf.Round(factor * 100f) >= ValConfig.MiningAOELevel.Value);
		AddInnate(Skills.SkillType.Sneak, "$perk_sneak_speed", () => ValConfig.EnableStealth.Value);
		Add(Skills.SkillType.Sneak, "$unlock_quiet_sneak", () => ValConfig.EnableStealth.Value, () => ValConfig.SneakNoiseReductionLevel.Value, (float level, float _) => level >= ValConfig.SneakNoiseReductionLevel.Value);
		Add(Skills.SkillType.Sneak, "$unlock_backstab", () => ValConfig.EnableSneakBonusDamage.Value, () => ValConfig.SneakBackstabBonusLevel.Value, (float level, float _) => level >= (float)ValConfig.SneakBackstabBonusLevel.Value);
		AddInnate(Skills.SkillType.Run, "$perk_run_speed", () => ValConfig.EnableRun.Value);
		Add(Skills.SkillType.Jump, "$unlock_jump_height", () => ValConfig.EnableJump.Value, () => ValConfig.JumpHeightRequiredLevel.Value, (float _, float factor) => factor * 100f >= ValConfig.JumpHeightRequiredLevel.Value);
		Add(Skills.SkillType.Jump, "$unlock_fall_damage", () => ValConfig.EnableJump.Value && ValConfig.EnableFallDamageReduction.Value, () => ValConfig.FallDamageReductionRequiredLevel.Value, (float _, float factor) => factor * 100f >= ValConfig.FallDamageReductionRequiredLevel.Value);
		Add(Skills.SkillType.Jump, "$unlock_safe_fall", () => ValConfig.EnableJump.Value && ValConfig.EnableFallDamageHeightBonus.Value, () => ValConfig.FallDamageHeightRequiredLevel.Value, (float _, float factor) => factor * 100f >= ValConfig.FallDamageHeightRequiredLevel.Value);
		AddInnate(AnimalWhisper.AnimalHandling, "$perk_taming_speed", () => ValConfig.EnableAnimalWhisper.Value);
		AddInnate(AnimalWhisper.AnimalHandling, "$perk_hand_feeding", () => AnimalTaming.HandFeedingEnabled);
		AddInnate(AnimalWhisper.AnimalHandling, "$perk_slaughter_loot", () => ValConfig.EnableAnimalWhisper.Value);
		Add(AnimalWhisper.AnimalHandling, "$unlock_calm_taming", () => ValConfig.EnableAnimalWhisper.Value && ValConfig.EnableTamingCalm.Value, () => ValConfig.TamingCalmLevel.Value, (float level, float _) => level >= (float)ValConfig.TamingCalmLevel.Value);
		Add(AnimalWhisper.AnimalHandling, "$unlock_better_bees", () => ValConfig.EnableBeeBonuses.Value, () => ValConfig.BetterBeesLevel.Value, (float level, float _) => level >= (float)ValConfig.BetterBeesLevel.Value);
		Add(AnimalWhisper.AnimalHandling, "$unlock_bees_anywhere", () => ValConfig.EnableBeeBiomeUnrestricted.Value, () => ValConfig.BeeBiomeUnrestrictedLevel.Value, (float level, float _) => level >= (float)ValConfig.BeeBiomeUnrestrictedLevel.Value);
		Add(AnimalWhisper.AnimalHandling, "$unlock_bonus_star", () => ValConfig.EnableAnimalWhisper.Value && ValConfig.EnableAnimalBonusStar.Value, () => ValConfig.AnimalBonusStarRequiredLevel.Value, (float _, float factor) => factor * 100f >= (float)ValConfig.AnimalBonusStarRequiredLevel.Value);
		AddInnate(Skills.SkillType.Farming, "$perk_farming_luck", () => ValConfig.EnableGathering.Value);
		AddInnate(Skills.SkillType.Farming, "$perk_scythe_reach", () => ValConfig.EnableGathering.Value);
		AddInnate(Skills.SkillType.Farming, "$perk_planting_stamina", () => true);
		Add(Skills.SkillType.Farming, "$unlock_growth_time", () => ValConfig.EnableFarmingGrowthTimeDisplay.Value, () => ValConfig.FarmingGrowthTimeDisplayLevel.Value, (float level, float _) => level >= (float)ValConfig.FarmingGrowthTimeDisplayLevel.Value);
		Add(Skills.SkillType.Farming, "$unlock_aoe_harvest", () => ValConfig.EnableGathering.Value && ValConfig.EnableGatheringAOE.Value, () => ValConfig.FarmingRangeRequiredLevel.Value, (float _, float factor) => factor * 100f >= (float)ValConfig.FarmingRangeRequiredLevel.Value);
		Add(Skills.SkillType.Farming, "$unlock_multiplant", () => ValConfig.EnableFarmingMultiPlant.Value && !PlantGrid.UseOtherPlantGridSystem, () => ValConfig.FarmingMultiplantRequiredLevel.Value, (float level, float _) => level >= (float)ValConfig.FarmingMultiplantRequiredLevel.Value);
		Add(Skills.SkillType.Farming, "$unlock_plant_anywhere", () => ValConfig.EnableFarmingBiomeUnrestricted.Value, () => ValConfig.FarmingBiomeUnrestrictedLevel.Value, (float level, float _) => level >= (float)ValConfig.FarmingBiomeUnrestrictedLevel.Value);
		AddInnate(Voyaging.VoyagingSkill, "$perk_sail_speed", () => ValConfig.EnableVoyager.Value);
		AddInnate(Voyaging.VoyagingSkill, "$perk_crew_speed", () => ValConfig.EnableVoyager.Value && ValConfig.EnableFriendsRowSpeedBonus.Value);
		AddInnate(Voyaging.VoyagingSkill, "$perk_exploration", () => ValConfig.EnableVoyager.Value);
		Add(Voyaging.VoyagingSkill, "$unlock_paddle_speed", () => ValConfig.EnableVoyager.Value, () => ValConfig.VoyagerPaddleSpeedBonusLevel.Value, (float level, float _) => level >= ValConfig.VoyagerPaddleSpeedBonusLevel.Value);
		Add(Voyaging.VoyagingSkill, "$unlock_boat_damage", () => ValConfig.EnableBoatDamageReduction.Value, () => ValConfig.BoatDamageReductionLevel.Value, (float level, float _) => level >= (float)ValConfig.BoatDamageReductionLevel.Value);
		Add(Voyaging.VoyagingSkill, "$unlock_sail_wind", () => ValConfig.EnableVoyager.Value, () => ValConfig.VoyagerReduceCuttingStart.Value, (float level, float _) => Voyaging.GetCuttingProgress(level) > 0f);
		Add(Voyaging.VoyagingSkill, "$unlock_impact_resist", () => ValConfig.VoyagerImpactResistance.Value, () => ValConfig.VoyagerImpactResistanceLevel.Value, (float level, float _) => level >= (float)ValConfig.VoyagerImpactResistanceLevel.Value);
		AddInnate(Hauling.HaulingSkill, "$perk_carry_weight", () => ValConfig.EnableHauling.Value && ValConfig.EnableCarryWeightBonus.Value);
		AddInnate(Hauling.HaulingSkill, "$perk_cart_weight", () => ValConfig.EnableHauling.Value && ValConfig.EnableHaulingCartMassReduction.Value);
		Skills.SkillType[] attackStaminaSkills = AttackStaminaSkills;
		for (int num = 0; num < attackStaminaSkills.Length; num++)
		{
			AddInnate(attackStaminaSkills[num], "$perk_attack_stamina", () => ValConfig.EnableWeaponSkill.Value);
		}
		AddInnate(Skills.SkillType.Bows, "$perk_bow_draw", () => ValConfig.EnableWeaponSkill.Value);
		AddInnate(Skills.SkillType.Bows, "$perk_distance_xp", () => ValConfig.EnableWeaponSkill.Value && ValConfig.EnableBowDistanceXP.Value);
		AddInnate(Skills.SkillType.Crossbows, "$perk_distance_xp", () => ValConfig.EnableWeaponSkill.Value && ValConfig.EnableCrossbowDistanceXP.Value);
		attackStaminaSkills = EquipSkills;
		for (int num = 0; num < attackStaminaSkills.Length; num++)
		{
			Add(attackStaminaSkills[num], "$unlock_quick_equip", () => true, () => ValConfig.WeaponSkillEquipRequiredLevel.Value, (float _, float factor) => factor * 100f >= (float)ValConfig.WeaponSkillEquipRequiredLevel.Value);
		}
		Add(Skills.SkillType.Crossbows, "$unlock_crossbow_pause", () => ValConfig.EnableWeaponSkill.Value && ValConfig.EnableCrossbowReloadPause.Value, () => ValConfig.CrossbowReloadPauseLevel.Value, (float level, float _) => level >= (float)ValConfig.CrossbowReloadPauseLevel.Value);
		attackStaminaSkills = new Skills.SkillType[2]
		{
			Skills.SkillType.ElementalMagic,
			Skills.SkillType.BloodMagic
		};
		for (int num = 0; num < attackStaminaSkills.Length; num++)
		{
			Add(attackStaminaSkills[num], "$unlock_crossbow_pause", () => ValConfig.EnableWeaponSkill.Value && ValConfig.EnableMagicReloadPause.Value, () => ValConfig.MagicReloadPauseLevel.Value, (float level, float _) => level >= (float)ValConfig.MagicReloadPauseLevel.Value);
		}
		Add(Skills.SkillType.Blocking, "$unlock_block_power", () => ValConfig.EnableBlocking.Value, () => ValConfig.BlockPowerRequiredLevel.Value, (float level, float _) => level >= (float)ValConfig.BlockPowerRequiredLevel.Value);
		Add(Skills.SkillType.Blocking, "$unlock_block_stamina", () => ValConfig.EnableBlocking.Value, () => ValConfig.BlockStaminaGainRequiredLevel.Value, (float level, float _) => level >= (float)ValConfig.BlockStaminaGainRequiredLevel.Value);
		Add(Skills.SkillType.Swim, "$unlock_swim_speed", () => ValConfig.EnableSwimming.Value, () => ValConfig.SwimSpeedRequiredLevel.Value, (float _, float factor) => factor * 100f >= (float)ValConfig.SwimSpeedRequiredLevel.Value);
		Add(Skills.SkillType.Swim, "$unlock_swim_stamina", () => ValConfig.EnableSwimming.Value && ValConfig.EnableSwimStaminaCostReduction.Value, () => ValConfig.SwimStaminaReductionLevel.Value, (float _, float factor) => factor * 100f >= (float)ValConfig.SwimStaminaReductionLevel.Value);
		Add(Skills.SkillType.Crafting, "$unlock_durability_saves", () => ValConfig.EnableDurabilityLossPrevention.Value, () => ValConfig.DurabilitySaveLevel.Value, (float _, float factor) => (float)ValConfig.DurabilitySaveLevel.Value <= Mathf.Round(factor * 100f));
		Add(Skills.SkillType.Crafting, "$unlock_bonus_crafts", () => ValConfig.EnableCrafting.Value && ValConfig.EnableBonusItemCrafting.Value, () => ValConfig.CraftingBonusCraftsLevel.Value, (float level, float _) => level >= (float)ValConfig.CraftingBonusCraftsLevel.Value);
		Add(Skills.SkillType.Crafting, "$unlock_material_returns", () => ValConfig.EnableMaterialReturns.Value, () => ValConfig.CraftingMaterialReturnsLevel.Value, (float level, float _) => level >= (float)ValConfig.CraftingMaterialReturnsLevel.Value);
		AddInnate(Skills.SkillType.Cooking, "$perk_food_decay", () => ValConfig.EnableCooking.Value && ValConfig.EnableCookingDegradeReduction.Value);
		AddInnate(Skills.SkillType.Cooking, "$perk_cooking_streak", () => ValConfig.EnableCooking.Value && ValConfig.EnableCookingStreak.Value);
		Add(Skills.SkillType.Cooking, "$unlock_bonus_cooking", () => ValConfig.EnableCrafting.Value && ValConfig.EnableCookingBonusItems.Value, () => ValConfig.RequiredLevelForBonusCookingItems.Value, (float level, float _) => level >= (float)ValConfig.RequiredLevelForBonusCookingItems.Value);
		Add(Skills.SkillType.Cooking, "$unlock_food_stamina_regen", () => ValConfig.EnableCooking.Value && ValConfig.EnableCookingStaminaRegen.Value, () => ValConfig.CookingStaminaRegenRequiredLevel.Value, (float level, float _) => level >= (float)ValConfig.CookingStaminaRegenRequiredLevel.Value);
		Add(Forging.ForgingSkill, "$unlock_station_tier1", () => ValConfig.EnableForging.Value && ValConfig.EnableStationBonusTier1.Value, () => ValConfig.StationBonusTier1Level.Value, (float level, float _) => level >= (float)ValConfig.StationBonusTier1Level.Value);
		Add(Forging.ForgingSkill, "$unlock_station_tier2", () => ValConfig.EnableForging.Value && ValConfig.EnableStationBonusTier2.Value, () => ValConfig.StationBonusTier2Level.Value, (float level, float _) => level >= (float)ValConfig.StationBonusTier2Level.Value);
		Add(Forging.ForgingSkill, "$unlock_refinement", () => ValConfig.EnableForging.Value && ValConfig.EnableRefinementBonus.Value, () => ValConfig.RefinementBonusLevel.Value, (float level, float _) => level >= (float)ValConfig.RefinementBonusLevel.Value);
		Add(Forging.ForgingSkill, "$forging_masterwork", () => ValConfig.EnableForging.Value && ValConfig.EnableMasterwork.Value, () => ValConfig.MasterworkLevel.Value, (float level, float _) => level >= (float)ValConfig.MasterworkLevel.Value);
		Add(Forging.ForgingSkill, "$forging_lightweight", () => ValConfig.EnableForging.Value && ValConfig.EnableLightweight.Value, () => ValConfig.LightweightLevel.Value, (float level, float _) => level >= (float)ValConfig.LightweightLevel.Value);
		Add(Skills.SkillType.BloodMagic, "$unlock_shield_reset", () => ValConfig.EnableBloodMagic.Value && ValConfig.EnableBloodMagicShieldReset.Value, () => ValConfig.BloodMagicShieldResetLevel.Value, (float level, float _) => level >= (float)ValConfig.BloodMagicShieldResetLevel.Value);
		Add(Skills.SkillType.ElementalMagic, "$unlock_elemental_accuracy", () => ValConfig.EnableElementalMagic.Value && ValConfig.EnableElementalMagicSpreadReduction.Value, () => ValConfig.ElementalMagicSpreadReductionLevel.Value, (float level, float _) => level >= (float)ValConfig.ElementalMagicSpreadReductionLevel.Value);
		return all;
		void Add(Skills.SkillType skill, string name, Func<bool> enabled, Func<float> level, Func<float, float, bool> reached)
		{
			if (skill != Skills.SkillType.None)
			{
				if (!all.TryGetValue(skill, out var value))
				{
					value = new List<Perk>();
					all[skill] = value;
				}
				value.Add(new Perk
				{
					Name = name,
					Enabled = enabled,
					Level = level,
					Reached = reached
				});
			}
		}
		void AddInnate(Skills.SkillType skill, string name, Func<bool> enabled)
		{
			Add(skill, name, enabled, null, (float _, float _) => true);
		}
	}
}
