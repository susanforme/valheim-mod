using AllInOne.SkillFeatures.Grid;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.SkillFeatures;

internal static class SkillPerks
{
	internal class Perk
	{
		public string Name;

		public Func<bool> Enabled;

		public Func<float> Level;

		public bool Scales;

		public Func<float?> FullLevel;

		public bool Linear => Scales && PerkConfig.LinearRewards.Value;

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
		AddInnate(Skills.SkillType.WoodCutting, "$perk_woodcutting_damage", () => PerkConfig.EnableWoodcutting.Value);
		AddInnate(Skills.SkillType.WoodCutting, "$perk_woodcutting_yield", () => PerkConfig.EnableWoodcutting.Value);
		AddInnate(Skills.SkillType.Pickaxes, "$perk_mining_damage", () => PerkConfig.EnableMining.Value);
		AddInnate(Skills.SkillType.Pickaxes, "$perk_mining_yield", () => PerkConfig.EnableMining.Value);
		Add(Skills.SkillType.Pickaxes, "$unlock_mining_crit", () => PerkConfig.EnableMining.Value && PerkConfig.EnableMiningCritHit.Value, () => PerkConfig.RequiredLevelForMiningCrit.Value, (float _, float factor) => Mathf.Round(factor * 100f) >= (float)PerkConfig.RequiredLevelForMiningCrit.Value, scales: true,
			fullLevel: () => PerkConfig.RequiredLevelForMiningCrit.Value);
		Add(Skills.SkillType.Pickaxes, "$unlock_rockbreaker", () => PerkConfig.EnableMining.Value && PerkConfig.EnableMiningRockBreaker.Value, () => PerkConfig.RockBreakerRequiredLevel.Value, (float _, float factor) => Mathf.Round(factor * 100f) >= (float)PerkConfig.RockBreakerRequiredLevel.Value);
		Add(Skills.SkillType.Pickaxes, "$unlock_aoe_mining", () => PerkConfig.EnableMining.Value && PerkConfig.EnableMiningAOE.Value, () => PerkConfig.MiningAOELevel.Value, (float _, float factor) => Mathf.Round(factor * 100f) >= PerkConfig.MiningAOELevel.Value);
		AddInnate(Skills.SkillType.Sneak, "$perk_sneak_speed", () => PerkConfig.EnableStealth.Value || SkillServices.Settings.SneakSpeedBonusEnabled.Value);
		Add(Skills.SkillType.Sneak, "$unlock_quiet_sneak", () => PerkConfig.EnableStealth.Value, () => PerkConfig.SneakNoiseReductionLevel.Value, (float level, float _) => level >= PerkConfig.SneakNoiseReductionLevel.Value, scales: true);
		Add(Skills.SkillType.Sneak, "$unlock_backstab", () => PerkConfig.EnableSneakBonusDamage.Value, () => PerkConfig.SneakBackstabBonusLevel.Value, (float level, float _) => level >= (float)PerkConfig.SneakBackstabBonusLevel.Value, scales: true);
		AddInnate(Skills.SkillType.Run, "$perk_run_speed", () => PerkConfig.EnableRun.Value);
		Add(Skills.SkillType.Jump, "$unlock_jump_height", () => PerkConfig.EnableJump.Value, () => PerkConfig.JumpHeightRequiredLevel.Value, (float _, float factor) => factor * 100f >= PerkConfig.JumpHeightRequiredLevel.Value, scales: true,
			fullLevel: () => PerkConfig.JumpFullRewardLevel.Value);
		Add(Skills.SkillType.Jump, "$unlock_fall_damage", () => PerkConfig.EnableJump.Value && PerkConfig.EnableFallDamageReduction.Value, () => PerkConfig.FallDamageReductionRequiredLevel.Value, (float _, float factor) => factor * 100f >= PerkConfig.FallDamageReductionRequiredLevel.Value, scales: true,
			fullLevel: () => PerkConfig.JumpFullRewardLevel.Value);
		Add(Skills.SkillType.Jump, "$unlock_safe_fall", () => PerkConfig.EnableJump.Value && PerkConfig.EnableFallDamageHeightBonus.Value, () => PerkConfig.FallDamageHeightRequiredLevel.Value, (float _, float factor) => factor * 100f >= PerkConfig.FallDamageHeightRequiredLevel.Value, scales: true,
			fullLevel: () => PerkConfig.JumpFullRewardLevel.Value);
		AddInnate(AnimalWhisper.AnimalHandling, "$perk_taming_speed", () => PerkConfig.EnableAnimalWhisper.Value);
		AddInnate(AnimalWhisper.AnimalHandling, "$perk_hand_feeding", () => AnimalTaming.HandFeedingEnabled);
		AddInnate(AnimalWhisper.AnimalHandling, "$perk_slaughter_loot", () => PerkConfig.EnableAnimalWhisper.Value);
		Add(AnimalWhisper.AnimalHandling, "$unlock_calm_taming", () => PerkConfig.EnableAnimalWhisper.Value && PerkConfig.EnableTamingCalm.Value, () => PerkConfig.TamingCalmLevel.Value, (float level, float _) => level >= (float)PerkConfig.TamingCalmLevel.Value);
		Add(AnimalWhisper.AnimalHandling, "$unlock_better_bees", () => AnimalWhisper.PerksActive && PerkConfig.EnableBeeBonuses.Value, () => PerkConfig.BetterBeesLevel.Value, (float level, float _) => level >= (float)PerkConfig.BetterBeesLevel.Value, scales: true);
		Add(AnimalWhisper.AnimalHandling, "$unlock_bees_anywhere", () => PerkConfig.EnableBeeBiomeUnrestricted.Value, () => PerkConfig.BeeBiomeUnrestrictedLevel.Value, (float level, float _) => level >= (float)PerkConfig.BeeBiomeUnrestrictedLevel.Value);
		Add(AnimalWhisper.AnimalHandling, "$unlock_bonus_star", () => PerkConfig.EnableAnimalWhisper.Value && PerkConfig.EnableAnimalBonusStar.Value, () => PerkConfig.AnimalBonusStarRequiredLevel.Value, (float _, float factor) => factor * 100f >= (float)PerkConfig.AnimalBonusStarRequiredLevel.Value, scales: true);
		AddInnate(Skills.SkillType.Farming, "$perk_farming_luck", () => PerkConfig.EnableGathering.Value);
		AddInnate(Skills.SkillType.Farming, "$perk_scythe_reach", () => PerkConfig.EnableGathering.Value);
		AddInnate(Skills.SkillType.Farming, "$perk_planting_stamina", () => true);
		Add(Skills.SkillType.Farming, "$unlock_growth_time", () => PerkConfig.EnableFarmingGrowthTimeDisplay.Value, () => PerkConfig.FarmingGrowthTimeDisplayLevel.Value, (float level, float _) => level >= (float)PerkConfig.FarmingGrowthTimeDisplayLevel.Value);
		Add(Skills.SkillType.Farming, "$unlock_aoe_harvest", () => PerkConfig.EnableGathering.Value && PerkConfig.EnableGatheringAOE.Value, () => PerkConfig.FarmingRangeRequiredLevel.Value, (float _, float factor) => factor * 100f >= (float)PerkConfig.FarmingRangeRequiredLevel.Value);
		Add(Skills.SkillType.Farming, "$unlock_multiplant", () => PerkConfig.EnableFarmingMultiPlant.Value && !PlantGrid.UseOtherPlantGridSystem, () => PerkConfig.FarmingMultiplantRequiredLevel.Value, (float level, float _) => level >= (float)PerkConfig.FarmingMultiplantRequiredLevel.Value);
		Add(Skills.SkillType.Farming, "$unlock_plant_anywhere", () => PerkConfig.EnableFarmingBiomeUnrestricted.Value, () => PerkConfig.FarmingBiomeUnrestrictedLevel.Value, (float level, float _) => level >= (float)PerkConfig.FarmingBiomeUnrestrictedLevel.Value);
		AddInnate(Voyaging.VoyagingSkill, "$perk_sail_speed", () => PerkConfig.EnableVoyager.Value);
		AddInnate(Voyaging.VoyagingSkill, "$perk_crew_speed", () => PerkConfig.EnableVoyager.Value && PerkConfig.EnableFriendsRowSpeedBonus.Value);
		AddInnate(Voyaging.VoyagingSkill, "$perk_exploration", () => PerkConfig.EnableVoyager.Value);
		Add(Voyaging.VoyagingSkill, "$unlock_paddle_speed", () => PerkConfig.EnableVoyager.Value, () => PerkConfig.VoyagerPaddleSpeedBonusLevel.Value, (float level, float _) => level >= PerkConfig.VoyagerPaddleSpeedBonusLevel.Value, scales: true);
		Add(Voyaging.VoyagingSkill, "$unlock_boat_damage", () => PerkConfig.EnableVoyager.Value && PerkConfig.EnableBoatDamageReduction.Value, () => PerkConfig.BoatDamageReductionLevel.Value, (float level, float _) => level >= (float)PerkConfig.BoatDamageReductionLevel.Value, scales: true);
		Add(Voyaging.VoyagingSkill, "$unlock_sail_wind", () => PerkConfig.EnableVoyager.Value, () => PerkConfig.VoyagerReduceCuttingStart.Value, (float level, float _) => Voyaging.GetCuttingProgress(level) > 0f);
		Add(Voyaging.VoyagingSkill, "$unlock_impact_resist", () => PerkConfig.VoyagerImpactResistance.Value, () => PerkConfig.VoyagerImpactResistanceLevel.Value, (float level, float _) => level >= (float)PerkConfig.VoyagerImpactResistanceLevel.Value);
		AddInnate(Hauling.HaulingSkill, "$perk_carry_weight", () => PerkConfig.EnableHauling.Value && PerkConfig.EnableCarryWeightBonus.Value);
		AddInnate(Hauling.HaulingSkill, "$perk_cart_weight", () => PerkConfig.EnableHauling.Value && PerkConfig.EnableHaulingCartMassReduction.Value);
		Skills.SkillType[] attackStaminaSkills = AttackStaminaSkills;
		for (int num = 0; num < attackStaminaSkills.Length; num++)
		{
			AddInnate(attackStaminaSkills[num], "$perk_attack_stamina", () => PerkConfig.EnableWeaponSkill.Value);
		}
		AddInnate(Skills.SkillType.Bows, "$perk_bow_draw", () => PerkConfig.EnableWeaponSkill.Value);
		AddInnate(Skills.SkillType.Bows, "$perk_distance_xp", () => PerkConfig.EnableWeaponSkill.Value && PerkConfig.EnableBowDistanceXP.Value);
		AddInnate(Skills.SkillType.Crossbows, "$perk_distance_xp", () => PerkConfig.EnableWeaponSkill.Value && PerkConfig.EnableCrossbowDistanceXP.Value);
		attackStaminaSkills = EquipSkills;
		for (int num = 0; num < attackStaminaSkills.Length; num++)
		{
			Add(attackStaminaSkills[num], "$unlock_quick_equip", () => PerkConfig.EnableWeaponSkill.Value, () => PerkConfig.WeaponSkillEquipRequiredLevel.Value, (float _, float factor) => factor * 100f >= (float)PerkConfig.WeaponSkillEquipRequiredLevel.Value, scales: true);
		}
		Add(Skills.SkillType.Crossbows, "$unlock_crossbow_pause", () => PerkConfig.EnableWeaponSkill.Value && PerkConfig.EnableCrossbowReloadPause.Value, () => PerkConfig.CrossbowReloadPauseLevel.Value, (float level, float _) => level >= (float)PerkConfig.CrossbowReloadPauseLevel.Value);
		attackStaminaSkills = new Skills.SkillType[2]
		{
			Skills.SkillType.ElementalMagic,
			Skills.SkillType.BloodMagic
		};
		for (int num = 0; num < attackStaminaSkills.Length; num++)
		{
			Add(attackStaminaSkills[num], "$unlock_crossbow_pause", () => PerkConfig.EnableWeaponSkill.Value && PerkConfig.EnableMagicReloadPause.Value, () => PerkConfig.MagicReloadPauseLevel.Value, (float level, float _) => level >= (float)PerkConfig.MagicReloadPauseLevel.Value);
		}
		Add(Skills.SkillType.Blocking, "$unlock_block_power", () => PerkConfig.EnableBlocking.Value, () => PerkConfig.BlockPowerRequiredLevel.Value, (float level, float _) => level >= (float)PerkConfig.BlockPowerRequiredLevel.Value, scales: true);
		Add(Skills.SkillType.Blocking, "$unlock_block_stamina", () => PerkConfig.EnableBlocking.Value, () => PerkConfig.BlockStaminaGainRequiredLevel.Value, (float level, float _) => level >= (float)PerkConfig.BlockStaminaGainRequiredLevel.Value, scales: true);
		Add(Skills.SkillType.Swim, "$unlock_swim_speed", () => PerkConfig.EnableSwimming.Value, () => PerkConfig.SwimSpeedRequiredLevel.Value, (float _, float factor) => factor * 100f >= (float)PerkConfig.SwimSpeedRequiredLevel.Value, scales: true);
		Add(Skills.SkillType.Swim, "$unlock_swim_stamina", () => PerkConfig.EnableSwimming.Value && PerkConfig.EnableSwimStaminaCostReduction.Value, () => PerkConfig.SwimStaminaReductionLevel.Value, (float _, float factor) => factor * 100f >= (float)PerkConfig.SwimStaminaReductionLevel.Value, scales: true);
		Add(Skills.SkillType.Crafting, "$unlock_durability_saves", () => PerkConfig.EnableDurabilityLossPrevention.Value, () => PerkConfig.DurabilitySaveLevel.Value, (float _, float factor) => (float)PerkConfig.DurabilitySaveLevel.Value <= Mathf.Round(factor * 100f), scales: true,
			fullLevel: () => PerkConfig.ScaleDurabilitySaveBySkillLevel.Value ? null : PerkConfig.DurabilitySaveLevel.Value);
		Add(Skills.SkillType.Crafting, "$unlock_bonus_crafts", () => PerkConfig.EnableCrafting.Value && PerkConfig.EnableBonusItemCrafting.Value, () => PerkConfig.CraftingBonusCraftsLevel.Value, (float level, float _) => level >= (float)PerkConfig.CraftingBonusCraftsLevel.Value, scales: true);
		Add(Skills.SkillType.Crafting, "$unlock_material_returns", () => PerkConfig.EnableCrafting.Value && PerkConfig.EnableMaterialReturns.Value, () => PerkConfig.CraftingMaterialReturnsLevel.Value, (float level, float _) => level >= (float)PerkConfig.CraftingMaterialReturnsLevel.Value, scales: true);
		AddInnate(Skills.SkillType.Cooking, "$perk_food_decay", () => PerkConfig.EnableCooking.Value && PerkConfig.EnableCookingDegradeReduction.Value);
		AddInnate(Skills.SkillType.Cooking, "$perk_cooking_streak", () => PerkConfig.EnableCooking.Value && PerkConfig.EnableCookingStreak.Value);
		Add(Skills.SkillType.Cooking, "$unlock_bonus_cooking", () => PerkConfig.EnableCooking.Value && PerkConfig.EnableCookingBonusItems.Value, () => PerkConfig.RequiredLevelForBonusCookingItems.Value, (float level, float _) => level >= (float)PerkConfig.RequiredLevelForBonusCookingItems.Value, scales: true);
		Add(Skills.SkillType.Cooking, "$unlock_food_stamina_regen", () => PerkConfig.EnableCooking.Value && PerkConfig.EnableCookingStaminaRegen.Value, () => PerkConfig.CookingStaminaRegenRequiredLevel.Value, (float level, float _) => level >= (float)PerkConfig.CookingStaminaRegenRequiredLevel.Value, scales: true);
		Add(Forging.ForgingSkill, "$unlock_station_tier1", () => PerkConfig.EnableForging.Value && PerkConfig.EnableStationBonusTier1.Value, () => PerkConfig.StationBonusTier1Level.Value, (float level, float _) => level >= (float)PerkConfig.StationBonusTier1Level.Value);
		Add(Forging.ForgingSkill, "$unlock_station_tier2", () => PerkConfig.EnableForging.Value && PerkConfig.EnableStationBonusTier2.Value, () => PerkConfig.StationBonusTier2Level.Value, (float level, float _) => level >= (float)PerkConfig.StationBonusTier2Level.Value);
		Add(Forging.ForgingSkill, "$unlock_refinement", () => PerkConfig.EnableForging.Value && PerkConfig.EnableRefinementBonus.Value, () => PerkConfig.RefinementBonusLevel.Value, (float level, float _) => level >= (float)PerkConfig.RefinementBonusLevel.Value, scales: true);
		Add(Forging.ForgingSkill, "$forging_masterwork", () => PerkConfig.EnableForging.Value && PerkConfig.EnableMasterwork.Value, () => PerkConfig.MasterworkLevel.Value, (float level, float _) => level >= (float)PerkConfig.MasterworkLevel.Value);
		Add(Forging.ForgingSkill, "$forging_lightweight", () => PerkConfig.EnableForging.Value && PerkConfig.EnableLightweight.Value, () => PerkConfig.LightweightLevel.Value, (float level, float _) => level >= (float)PerkConfig.LightweightLevel.Value);
		Add(Skills.SkillType.BloodMagic, "$unlock_shield_reset", () => PerkConfig.EnableBloodMagic.Value && PerkConfig.EnableBloodMagicShieldReset.Value, () => PerkConfig.BloodMagicShieldResetLevel.Value, (float level, float _) => level >= (float)PerkConfig.BloodMagicShieldResetLevel.Value);
		Add(Skills.SkillType.ElementalMagic, "$unlock_elemental_accuracy", () => PerkConfig.EnableElementalMagic.Value && PerkConfig.EnableElementalMagicSpreadReduction.Value, () => PerkConfig.ElementalMagicSpreadReductionLevel.Value, (float level, float _) => level >= (float)PerkConfig.ElementalMagicSpreadReductionLevel.Value, scales: true);
		return all;
		void Add(Skills.SkillType skill, string name, Func<bool> enabled, Func<float> level, Func<float, float, bool> reached, bool scales = false, Func<float?> fullLevel = null)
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
					Reached = reached,
					Scales = scales,
					FullLevel = fullLevel
				});
			}
		}
		void AddInnate(Skills.SkillType skill, string name, Func<bool> enabled)
		{
			Add(skill, name, enabled, null, (float _, float _) => true);
		}
	}
}
