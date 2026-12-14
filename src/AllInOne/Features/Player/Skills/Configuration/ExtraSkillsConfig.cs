using System;
using System.Collections.Generic;
using BepInEx.Configuration;

namespace AllInOne.SkillFeatures;

internal sealed class ExtraSkillsConfig
{
	internal const float DefaultVitalityHealthBonusAt100 = 10f;

	internal const float DefaultVitalityHealthRegenBonusPercentAt100 = 10f;

	internal const float DefaultVitalityFoodXpPerHealth = 0.01f;

	internal const float DefaultVitalityMaxFoodXpPerEat = 2f;

	internal const float DefaultVitalitySleepXpPerWake = 0.25f;

	internal const float DefaultVitalitySleepAwardCooldownSeconds = 2f;

	internal const float DefaultArcanaEitrBonusAt100 = 10f;

	internal const float DefaultArcanaEitrRegenBonusPercentAt100 = 10f;

	internal const float DefaultArcanaFoodXpPerEitr = 0.02f;

	internal const float DefaultArcanaMaxFoodXpPerEat = 2f;

	internal const float DefaultArcanaXpPerEitrSpent = 0.02f;

	internal const float DefaultArcanaMaxXpPerSpendEvent = 2f;

	internal const float DefaultEnduranceStaminaBonusAt100 = 20f;

	internal const float DefaultEnduranceStaminaRegenBonusPercentAt100 = 10f;

	internal const float DefaultExplorationBaseRadius = 100f;

	internal const float DefaultExplorationBonusPixelRingsAt100 = 5f;

	internal const float DefaultExplorationXpPerNewPixel = 0.06f;

	internal const float DefaultExplorationMaxPixelXpPerPass = 1f;

	internal const float DefaultExplorationBiomeDiscoveryXp = 1.5f;

	internal const float DefaultExplorationLocationDiscoveryXp = 0.75f;

	internal const float DefaultFortitudeArmorBonusAt100 = 10f;

	internal const float DefaultFortitudeXpPerHpLost = 0.016f;

	internal const float DefaultFortitudeMaxXpPerHit = 1f;

	internal const float DefaultFortitudeElementalXpMultiplier = 0.5f;

	internal const float DefaultFortitudeEnvironmentalXpMultiplier = 0.25f;

	internal const float DefaultFortitudeSelfAndFallXpMultiplier = 0f;

	internal const float DefaultHaulingCarryWeightBonusAt100 = 50f;

	internal const float DefaultHaulingWeightRatioThreshold = 0.75f;

	internal const float DefaultHaulingXpPerMeter = 0.04f;

	internal const float DefaultHaulingAwardDistance = 5f;

	internal const float DefaultHaulingMaxLoadXpMultiplier = 2f;

	internal const float DefaultHaulingTeleportDistanceCutoff = 5f;

	internal const float DefaultHaulingFallbackMaxCarryWeight = 300f;

	internal const float DefaultMiningPickaxeBonusAt100 = 0.25f;

	internal const float DefaultWoodcuttingChopBonusAt100 = 0.25f;

	internal const float DefaultWoodcuttingMinChopToConsider = 0.001f;

	internal const float DefaultWoodcuttingVirtualChopMaxConvertAt100 = 0.12f;

	internal const bool DefaultWoodcuttingVirtualChopOnlyIfNoChopDamage = true;

	internal const float DefaultPickaxeMaxReductionAt100 = 0.25f;

	internal const float DefaultPickaxeMinCostMultiplier = 0.2f;

	internal const float DefaultSneakSpeedBonusAt100 = 0.2f;

	internal const float DefaultSailingTopSpeedBonusAt100 = 0f;

	internal const float DefaultSailingCollisionDamageReductionAt100 = 0.2f;

	internal const float DefaultSailingDeadZoneStartAt100 = 0.92f;

	internal const float DefaultSailingDeadZoneEndAt100 = 0.97f;

	internal const float DefaultFarmingBonusHarvestChanceAt100 = 0.25f;

	internal const int DefaultFarmingBonusHarvestAmount = 1;

	internal const float DefaultForagingAoeRadiusAtUnlock = 2f;

	internal const float DefaultForagingAoeRadiusAt100 = 5f;

	internal const float DefaultWoodcuttingSeedReturnChanceAt100 = 1f;

	internal const float DefaultTamingTimeReductionAt100 = 0.3f;

	private readonly Dictionary<int, ConfigEntry<float>> _xpBySkill = new Dictionary<int, ConfigEntry<float>>();

	private readonly HashSet<int> _totalExcluded = new HashSet<int>();

	internal ConfigEntry<bool> LockConfiguration { get; private set; }

	internal ConfigEntry<float> GlobalXpMultiplier { get; private set; }

	internal ConfigEntry<bool> SkillFloorsEnabled { get; private set; }

	internal ConfigEntry<SkillRecoveryMode> RecoveryMode { get; private set; }

	internal ConfigEntry<float> CatchUpBonusPerLostLevel { get; private set; }

	internal ConfigEntry<float> CatchUpMaximumBonus { get; private set; }

	internal bool UseSkillFloors => AllInOne.Settings.Ready && ((RecoveryMode != null && RecoveryMode.Value != SkillRecoveryMode.Legacy) ? (RecoveryMode.Value == SkillRecoveryMode.SkillFloors) : (SkillFloorsEnabled != null && SkillFloorsEnabled.Value));

	internal bool UseCatchUpXp => AllInOne.Settings.Ready && RecoveryMode != null && RecoveryMode.Value == SkillRecoveryMode.CatchUpXp;

	internal ConfigEntry<bool> MasteredSkillProtection { get; private set; }

	internal ConfigEntry<string> TotalLevelExcludedSkillIds { get; private set; }

	internal ConfigEntry<TotalLevelProviderMode> TotalLevelProvider { get; private set; }

	internal ConfigEntry<bool> TotalHudEnabled { get; private set; }

	internal ConfigEntry<float> TotalHudPositionX { get; private set; }

	internal ConfigEntry<float> TotalHudPositionY { get; private set; }

	internal ConfigEntry<float> TotalHudScale { get; private set; }

	internal ConfigEntry<bool> TotalHudShowPercent { get; private set; }

	internal ConfigEntry<bool> TotalHudShowSkillAverageWithSR { get; private set; }

	internal ConfigEntry<bool> LogSkillXpEvents { get; private set; }

	internal ConfigEntry<bool> LogCompatibility { get; private set; }

	internal ConfigEntry<bool> VitalityEnabled { get; private set; }

	internal ConfigEntry<float> VitalityGainMultiplier { get; private set; }

	internal ConfigEntry<float> VitalityEffectMultiplier { get; private set; }

	internal ConfigEntry<float> VitalityHealthBonusAt100 { get; private set; }

	internal ConfigEntry<float> VitalityHealthRegenBonusPercentAt100 { get; private set; }

	internal ConfigEntry<float> VitalityFoodXpPerHealth { get; private set; }

	internal ConfigEntry<float> VitalityMaxFoodXpPerEat { get; private set; }

	internal ConfigEntry<float> VitalitySleepXpPerWake { get; private set; }

	internal ConfigEntry<float> VitalitySleepAwardCooldownSeconds { get; private set; }

	internal ConfigEntry<bool> ArcanaEnabled { get; private set; }

	internal ConfigEntry<float> ArcanaGainMultiplier { get; private set; }

	internal ConfigEntry<float> ArcanaEffectMultiplier { get; private set; }

	internal ConfigEntry<float> ArcanaEitrBonusAt100 { get; private set; }

	internal ConfigEntry<float> ArcanaEitrRegenBonusPercentAt100 { get; private set; }

	internal ConfigEntry<float> ArcanaFoodXpPerEitr { get; private set; }

	internal ConfigEntry<float> ArcanaMaxFoodXpPerEat { get; private set; }

	internal ConfigEntry<float> ArcanaXpPerEitrSpent { get; private set; }

	internal ConfigEntry<float> ArcanaMaxXpPerSpendEvent { get; private set; }

	internal ConfigEntry<bool> EnduranceEnabled { get; private set; }

	internal ConfigEntry<float> EnduranceGainMultiplier { get; private set; }

	internal ConfigEntry<float> EnduranceEffectMultiplier { get; private set; }

	internal ConfigEntry<float> EnduranceStaminaBonusAt100 { get; private set; }

	internal ConfigEntry<float> EnduranceStaminaRegenBonusPercentAt100 { get; private set; }

	internal ConfigEntry<float> EnduranceRearmFraction { get; private set; }

	internal ConfigEntry<float> EnduranceTriggerFraction { get; private set; }

	internal ConfigEntry<float> EnduranceMinimumSpent { get; private set; }

	internal ConfigEntry<float> EnduranceXpPerStaminaSpent { get; private set; }

	internal ConfigEntry<float> EnduranceMaxXpPerCycle { get; private set; }

	internal ConfigEntry<float> EnduranceMinStaminaUseToTrigger => EnduranceMinimumSpent;

	internal ConfigEntry<float> EnduranceXpFractionOfLastUse => EnduranceXpPerStaminaSpent;

	internal ConfigEntry<float> EnduranceMaxXpPerExhaust => EnduranceMaxXpPerCycle;

	internal ConfigEntry<float> EnduranceRecoverThresholdFraction => EnduranceRearmFraction;

	internal ConfigEntry<float> EnduranceExhaustedStaminaThreshold { get; private set; }

	internal ConfigEntry<bool> ExplorationEnabled { get; private set; }

	internal ConfigEntry<float> ExplorationGainMultiplier { get; private set; }

	internal ConfigEntry<float> ExplorationEffectMultiplier { get; private set; }

	internal ConfigEntry<float> ExplorationBaseRadius { get; private set; }

	internal ConfigEntry<float> ExplorationBonusPixelRingsAt100 { get; private set; }

	internal ConfigEntry<float> ExplorationXpPerNewPixel { get; private set; }

	internal ConfigEntry<float> ExplorationMaxPixelXpPerPass { get; private set; }

	internal ConfigEntry<float> ExplorationBiomeDiscoveryXp { get; private set; }

	internal ConfigEntry<float> ExplorationLocationDiscoveryXp { get; private set; }

	internal ConfigEntry<float> ExplorationMinimumRadiusMultiplier { get; private set; }

	internal ConfigEntry<bool> FortitudeEnabled { get; private set; }

	internal ConfigEntry<float> FortitudeGainMultiplier { get; private set; }

	internal ConfigEntry<float> FortitudeEffectMultiplier { get; private set; }

	internal ConfigEntry<float> FortitudeArmorBonusAt100 { get; private set; }

	internal ConfigEntry<float> FortitudeXpPerHpLost { get; private set; }

	internal ConfigEntry<float> FortitudeMaxXpPerHit { get; private set; }

	internal ConfigEntry<float> FortitudeElementalXpMultiplier { get; private set; }

	internal ConfigEntry<float> FortitudeEnvironmentalXpMultiplier { get; private set; }

	internal ConfigEntry<float> FortitudeSelfAndFallXpMultiplier { get; private set; }

	internal ConfigEntry<bool> HaulingEnabled { get; private set; }

	internal ConfigEntry<float> HaulingGainMultiplier { get; private set; }

	internal ConfigEntry<float> HaulingEffectMultiplier { get; private set; }

	internal ConfigEntry<float> HaulingCarryWeightBonusAt100 { get; private set; }

	internal ConfigEntry<float> HaulingWeightRatioThreshold { get; private set; }

	internal ConfigEntry<float> HaulingXpPerMeter { get; private set; }

	internal ConfigEntry<float> HaulingAwardDistance { get; private set; }

	internal ConfigEntry<float> HaulingMaxLoadXpMultiplier { get; private set; }

	internal ConfigEntry<float> HaulingTeleportDistanceCutoff { get; private set; }

	internal ConfigEntry<float> HaulingFallbackMaxCarryWeight { get; private set; }

	internal ConfigEntry<bool> SailingEnabled { get; private set; }

	internal ConfigEntry<float> SailingGainMultiplier { get; private set; }

	internal ConfigEntry<float> SailingEffectMultiplier { get; private set; }

	internal ConfigEntry<float> SailingXpPerMeter { get; private set; }

	internal ConfigEntry<float> SailingAwardDistance { get; private set; }

	internal ConfigEntry<float> SailingSteeringBonusAt100 { get; private set; }

	internal ConfigEntry<float> SailingAccelerationBonusAt100 { get; private set; }

	internal ConfigEntry<float> SailingTopSpeedBonusAt100 { get; private set; }

	internal ConfigEntry<float> SailingCollisionDamageReductionAt100 { get; private set; }

	internal ConfigEntry<bool> SailingHeadwindAssistEnabled { get; private set; }

	internal ConfigEntry<float> SailingDeadZoneStartAt100 { get; private set; }

	internal ConfigEntry<float> SailingDeadZoneEndAt100 { get; private set; }

	internal ConfigEntry<bool> TamingEnabled { get; private set; }

	internal ConfigEntry<float> TamingGainMultiplier { get; private set; }

	internal ConfigEntry<float> TamingEffectMultiplier { get; private set; }

	internal ConfigEntry<float> TamingTimeReductionAt100 { get; private set; }

	internal ConfigEntry<float> TamingProgressXpPerFullTame { get; private set; }

	internal ConfigEntry<float> TamingCompletionXp { get; private set; }

	internal ConfigEntry<float> TamingBreedingXp { get; private set; }

	internal ConfigEntry<float> TamingInfluenceRadius { get; private set; }

	internal ConfigEntry<bool> MiningBonusEnabled { get; private set; }

	internal ConfigEntry<float> MiningBonusMultiplier { get; private set; }

	internal ConfigEntry<float> MiningPickaxeBonusAt100 { get; private set; }

	internal ConfigEntry<bool> ImprovisedMiningEnabled { get; private set; }

	internal ConfigEntry<float> ImprovisedMiningChanceAt100 { get; private set; }

	internal ConfigEntry<float> ImprovisedMiningPickaxeDamage { get; private set; }

	internal ConfigEntry<bool> WoodcuttingBonusEnabled { get; private set; }

	internal ConfigEntry<float> WoodcuttingBonusMultiplier { get; private set; }

	internal ConfigEntry<float> WoodcuttingChopBonusAt100 { get; private set; }

	internal ConfigEntry<float> WoodcuttingMinChopToConsider { get; private set; }

	internal ConfigEntry<bool> WoodcuttingVirtualChopEnabled { get; private set; }

	internal ConfigEntry<float> WoodcuttingVirtualChopMultiplier { get; private set; }

	internal ConfigEntry<float> WoodcuttingVirtualChopMaxConvertAt100 { get; private set; }

	internal ConfigEntry<bool> WoodcuttingVirtualChopOnlyIfNoChopDamage { get; private set; }

	internal ConfigEntry<bool> WoodcuttingSeedReturnEnabled { get; private set; }

	internal ConfigEntry<float> WoodcuttingSeedReturnChanceAt100 { get; private set; }

	internal ConfigEntry<int> WoodcuttingSeedReturnMaxExtraSeeds { get; private set; }

	internal ConfigEntry<string> WoodcuttingSeedReturnOverrides { get; private set; }

	internal ConfigEntry<bool> FarmingEnhancementsEnabled { get; private set; }

	internal ConfigEntry<float> FarmingBonusHarvestChanceAt100 { get; private set; }

	internal ConfigEntry<int> FarmingBonusHarvestAmount { get; private set; }

	internal ConfigEntry<bool> ForagingAoeHarvestEnabled { get; private set; }

	internal ConfigEntry<int> ForagingAoeUnlockLevel { get; private set; }

	internal ConfigEntry<float> ForagingAoeRadiusAtUnlock { get; private set; }

	internal ConfigEntry<float> ForagingAoeRadiusAt100 { get; private set; }

	internal ConfigEntry<int> ForagingAoeMaxExtraPickablesAt100 { get; private set; }

	internal ConfigEntry<bool> ForagingAoeRespawningOnly { get; private set; }

	internal ConfigEntry<bool> FarmingGrowthTimeDisplayEnabled { get; private set; }

	internal ConfigEntry<int> FarmingGrowthTimeDisplayUnlockLevel { get; private set; }

	internal ConfigEntry<bool> ForagingRespawnInfoEnabled { get; private set; }

	internal ConfigEntry<int> ForagingRespawnInfoUnlockLevel { get; private set; }

	internal ConfigEntry<bool> PickaxeStaminaReductionEnabled { get; private set; }

	internal ConfigEntry<float> PickaxeStaminaReductionMultiplier { get; private set; }

	internal ConfigEntry<float> PickaxeMaxReductionAt100 { get; private set; }

	internal ConfigEntry<float> PickaxeMinCostMultiplier { get; private set; }

	internal ConfigEntry<bool> SneakSpeedBonusEnabled { get; private set; }

	internal ConfigEntry<float> SneakSpeedBonusAt100 { get; private set; }

	internal ConfigEntry<bool> CombatIdentitiesEnabled { get; private set; }

	internal ConfigEntry<float> CombatIdentityPowerBudgetAt100 { get; private set; }

	internal ConfigEntry<bool> CraftingExtraYieldEligibilityFix { get; private set; }

	internal ConfigEntry<bool> GearCraftingXpEnabled { get; private set; }

	internal ConfigEntry<float> GearXpAmmunition { get; private set; }

	internal ConfigEntry<float> GearXpCape { get; private set; }

	internal ConfigEntry<float> GearXpArmor { get; private set; }

	internal ConfigEntry<float> GearXpShield { get; private set; }

	internal ConfigEntry<float> GearXpOneHanded { get; private set; }

	internal ConfigEntry<float> GearXpRanged { get; private set; }

	internal ConfigEntry<float> GearXpTwoHanded { get; private set; }

	internal ConfigEntry<bool> BlacksmithingEnabled { get; private set; }

	internal ConfigEntry<bool> MaterialMasteryEnabled { get; private set; }

	internal ConfigEntry<float> MaterialMasteryMaxChanceAt100 { get; private set; }

	internal ConfigEntry<int> MaterialMasteryMinimumRequirement { get; private set; }

	internal ConfigEntry<int> MaterialMasteryMaxSaved { get; private set; }

	internal ConfigEntry<bool> KitchenMasteryEnabled { get; private set; }

	internal ConfigEntry<float> KitchenMasterySpeedAt100 { get; private set; }

	internal ConfigEntry<float> KitchenMasteryBurnGraceAt100 { get; private set; }

	internal ConfigEntry<bool> KitchenMasteryFermenter { get; private set; }

	internal ExtraSkillsConfig()
	{
		GlobalXpMultiplier = SyncedRange("00 - General", "Global XP Multiplier", 1f, 0f, 10f, string.Empty, 990);
		SkillFloorsEnabled = Synced("01 - Progression", "Skill Floors Enabled", v: false, string.Empty, 900);
		RecoveryMode = Synced("01 - Progression", "Recovery Mode", SkillRecoveryMode.Legacy, string.Empty, 895);
		CatchUpBonusPerLostLevel = SyncedRange("01 - Progression", "Catch-Up Bonus Per Lost Level", 0.15f, 0f, 1f, string.Empty, 894);
		CatchUpMaximumBonus = SyncedRange("01 - Progression", "Catch-Up Maximum Bonus", 1.5f, 0f, 5f, string.Empty, 893);
		MasteredSkillProtection = Synced("01 - Progression", "Protect Mastered Skills At 100", v: false, string.Empty, 890);
		TotalLevelProvider = Local("02 - Total Level", "Progression Provider", TotalLevelProviderMode.Auto, string.Empty, 810);
		TotalLevelExcludedSkillIds = Local("02 - Total Level", "Excluded Skill IDs", "", string.Empty, 800);
		ParseExcluded();
		TotalLevelExcludedSkillIds.SettingChanged += delegate
		{
			ParseExcluded();
			TotalLevelService.Invalidate();
		};
		TotalHudEnabled = Local("03 - Total Level HUD", "Enabled", v: true, string.Empty, 800);
		TotalHudPositionX = Local("03 - Total Level HUD", "Position X", 30f, string.Empty, 790, advanced: true);
		TotalHudPositionY = Local("03 - Total Level HUD", "Position Y", -160f, string.Empty, 780, advanced: true);
		TotalHudScale = LocalRange("03 - Total Level HUD", "Scale", 1f, 0.5f, 2.5f, string.Empty, 770);
		TotalHudShowPercent = Local("03 - Total Level HUD", "Show Percent", v: true, string.Empty, 760);
		TotalHudShowSkillAverageWithSR = Local("03 - Total Level HUD", "Show Skill Average With SkillsReworked", v: true, string.Empty, 750);
		HookHudLayout(TotalHudPositionX);
		HookHudLayout(TotalHudPositionY);
		HookHudLayout(TotalHudScale);
		VitalityEnabled = Synced("10 - BES - Vitality", "Enabled", v: true, string.Empty, 700);
		VitalityGainMultiplier = SyncedRange("10 - BES - Vitality", "XP Multiplier", 1f, 0f, 10f, string.Empty, 690);
		VitalityEffectMultiplier = SyncedRange("10 - BES - Vitality", "Effect Multiplier", 1f, 0f, 10f, string.Empty, 680);
		VitalityHealthBonusAt100 = SyncedRange("10 - BES - Vitality", "Health Bonus At 100", 10f, 0f, 100f, string.Empty, 670);
		VitalityHealthRegenBonusPercentAt100 = SyncedRange("10 - BES - Vitality", "Health Regen Bonus % At 100", 10f, 0f, 500f, string.Empty, 665);
		VitalityFoodXpPerHealth = SyncedRange("10 - BES - Vitality", "Food XP Per Health", 0.01f, 0f, 1f, string.Empty, 660, advanced: true);
		VitalityMaxFoodXpPerEat = SyncedRange("10 - BES - Vitality", "Max Food XP Per Eat", 2f, 0f, 100f, string.Empty, 650, advanced: true);
		VitalitySleepXpPerWake = SyncedRange("10 - BES - Vitality", "Sleep XP", 0.25f, 0f, 100f, string.Empty, 640, advanced: true);
		VitalitySleepAwardCooldownSeconds = SyncedRange("10 - BES - Vitality", "Sleep XP Cooldown", 2f, 0f, 120f, string.Empty, 630, advanced: true);
		ArcanaEnabled = Synced("11 - BES - Arcana", "Enabled", v: true, string.Empty, 700);
		ArcanaGainMultiplier = SyncedRange("11 - BES - Arcana", "XP Multiplier", 1f, 0f, 10f, string.Empty, 690);
		ArcanaEffectMultiplier = SyncedRange("11 - BES - Arcana", "Effect Multiplier", 1f, 0f, 10f, string.Empty, 680);
		ArcanaEitrBonusAt100 = SyncedRange("11 - BES - Arcana", "Eitr Bonus At 100", 10f, 0f, 100f, string.Empty, 670);
		ArcanaEitrRegenBonusPercentAt100 = SyncedRange("11 - BES - Arcana", "Eitr Regen Bonus % At 100", 10f, 0f, 500f, string.Empty, 665);
		ArcanaFoodXpPerEitr = SyncedRange("11 - BES - Arcana", "Food XP Per Eitr", 0.02f, 0f, 1f, string.Empty, 660, advanced: true);
		ArcanaMaxFoodXpPerEat = SyncedRange("11 - BES - Arcana", "Max Food XP Per Eat", 2f, 0f, 100f, string.Empty, 650, advanced: true);
		ArcanaXpPerEitrSpent = SyncedRange("11 - BES - Arcana", "XP Per Eitr Spent", 0.02f, 0f, 1f, string.Empty, 640, advanced: true);
		ArcanaMaxXpPerSpendEvent = SyncedRange("11 - BES - Arcana", "Max XP Per Spend Event", 2f, 0f, 100f, string.Empty, 630, advanced: true);
		EnduranceEnabled = Synced("12 - BES - Endurance", "Enabled", v: true, string.Empty, 700);
		EnduranceGainMultiplier = SyncedRange("12 - BES - Endurance", "XP Multiplier", 1f, 0f, 10f, string.Empty, 690);
		EnduranceEffectMultiplier = SyncedRange("12 - BES - Endurance", "Effect Multiplier", 1f, 0f, 10f, string.Empty, 680);
		EnduranceStaminaBonusAt100 = SyncedRange("12 - BES - Endurance", "Stamina Bonus At 100", 20f, 0f, 200f, string.Empty, 670);
		EnduranceStaminaRegenBonusPercentAt100 = SyncedRange("12 - BES - Endurance", "Stamina Regen Bonus % At 100", 10f, 0f, 500f, string.Empty, 665);
		EnduranceRearmFraction = SyncedRange("12 - BES - Endurance", "Cycle Rearm Fraction", 0.7f, 0.1f, 1f, string.Empty, 660, advanced: true);
		EnduranceTriggerFraction = SyncedRange("12 - BES - Endurance", "Cycle Trigger Fraction", 0.1f, 0f, 0.9f, string.Empty, 650, advanced: true);
		EnduranceMinimumSpent = SyncedRange("12 - BES - Endurance", "Minimum Stamina Spent", 25f, 0f, 1000f, string.Empty, 640, advanced: true);
		EnduranceXpPerStaminaSpent = SyncedRange("12 - BES - Endurance", "XP Per Stamina Spent", 0.02f, 0f, 1f, string.Empty, 630, advanced: true);
		EnduranceMaxXpPerCycle = SyncedRange("12 - BES - Endurance", "Max XP Per Cycle", 5f, 0f, 100f, string.Empty, 620, advanced: true);
		EnduranceExhaustedStaminaThreshold = SyncedRange("12 - BES - Endurance", "Legacy Exhausted Threshold", 1f, 0f, 100f, string.Empty, 610, advanced: true);
		ExplorationEnabled = Synced("13 - BES - Exploration", "Enabled", v: true, string.Empty, 700);
		ExplorationGainMultiplier = SyncedRange("13 - BES - Exploration", "XP Multiplier", 1f, 0f, 10f, string.Empty, 690);
		ExplorationEffectMultiplier = SyncedRange("13 - BES - Exploration", "Effect Multiplier", 1f, 0f, 10f, string.Empty, 680);
		ExplorationBaseRadius = SyncedRange("13 - BES - Exploration", "Base Radius", 100f, 1f, 1000f, string.Empty, 670, advanced: true);
		ExplorationBonusPixelRingsAt100 = SyncedRange("13 - BES - Exploration", "Bonus Pixel Rings At 100", 5f, 0f, 100f, string.Empty, 660);
		ExplorationMinimumRadiusMultiplier = SyncedRange("13 - BES - Exploration", "Minimum Radius Multiplier", 0.5f, 0.1f, 1f, string.Empty, 650, advanced: true);
		ExplorationXpPerNewPixel = SyncedRange("13 - BES - Exploration", "XP Per New Pixel", 0.06f, 0f, 10f, string.Empty, 640, advanced: true);
		ExplorationMaxPixelXpPerPass = SyncedRange("13 - BES - Exploration", "Max Pixel XP Per Pass", 1f, 0f, 100f, string.Empty, 630, advanced: true);
		ExplorationBiomeDiscoveryXp = SyncedRange("13 - BES - Exploration", "Biome Discovery XP", 1.5f, 0f, 100f, string.Empty, 620, advanced: true);
		ExplorationLocationDiscoveryXp = SyncedRange("13 - BES - Exploration", "Location Discovery XP", 0.75f, 0f, 100f, string.Empty, 610, advanced: true);
		FortitudeEnabled = Synced("14 - BES - Fortitude", "Enabled", v: true, string.Empty, 700);
		FortitudeGainMultiplier = SyncedRange("14 - BES - Fortitude", "XP Multiplier", 1f, 0f, 10f, string.Empty, 690);
		FortitudeEffectMultiplier = SyncedRange("14 - BES - Fortitude", "Effect Multiplier", 1f, 0f, 10f, string.Empty, 680);
		FortitudeArmorBonusAt100 = SyncedRange("14 - BES - Fortitude", "Armor Bonus At 100", 10f, 0f, 100f, string.Empty, 670);
		FortitudeXpPerHpLost = SyncedRange("14 - BES - Fortitude", "XP Per HP Lost", 0.016f, 0f, 1f, string.Empty, 660, advanced: true);
		FortitudeMaxXpPerHit = SyncedRange("14 - BES - Fortitude", "Max XP Per Hit", 1f, 0f, 100f, string.Empty, 650, advanced: true);
		FortitudeElementalXpMultiplier = SyncedRange("14 - BES - Fortitude", "Elemental XP Multiplier", 0.5f, 0f, 2f, string.Empty, 640, advanced: true);
		FortitudeEnvironmentalXpMultiplier = SyncedRange("14 - BES - Fortitude", "Environmental XP Multiplier", 0.25f, 0f, 2f, string.Empty, 630, advanced: true);
		FortitudeSelfAndFallXpMultiplier = SyncedRange("14 - BES - Fortitude", "Self And Fall XP Multiplier", 0f, 0f, 2f, string.Empty, 620, advanced: true);
		HaulingEnabled = Synced("15 - BES - Hauling", "Enabled", v: true, string.Empty, 700);
		HaulingGainMultiplier = SyncedRange("15 - BES - Hauling", "XP Multiplier", 1f, 0f, 10f, string.Empty, 690);
		HaulingEffectMultiplier = SyncedRange("15 - BES - Hauling", "Effect Multiplier", 1f, 0f, 10f, string.Empty, 680);
		HaulingCarryWeightBonusAt100 = SyncedRange("15 - BES - Hauling", "Carry Weight Bonus At 100", 50f, 0f, 1000f, string.Empty, 670);
		HaulingWeightRatioThreshold = SyncedRange("15 - BES - Hauling", "Training Load Threshold", 0.75f, 0.1f, 2f, string.Empty, 660, advanced: true);
		HaulingXpPerMeter = SyncedRange("15 - BES - Hauling", "XP Per Meter", 0.04f, 0f, 10f, string.Empty, 650, advanced: true);
		HaulingAwardDistance = SyncedRange("15 - BES - Hauling", "Award Distance", 5f, 0.1f, 100f, string.Empty, 640, advanced: true);
		HaulingMaxLoadXpMultiplier = SyncedRange("15 - BES - Hauling", "Max Load XP Multiplier", 2f, 1f, 10f, string.Empty, 630, advanced: true);
		HaulingTeleportDistanceCutoff = SyncedRange("15 - BES - Hauling", "Teleport Distance Cutoff", 5f, 0.1f, 1000f, string.Empty, 620, advanced: true);
		HaulingFallbackMaxCarryWeight = SyncedRange("15 - BES - Hauling", "Fallback Carry Weight", 300f, 1f, 100000f, string.Empty, 610, advanced: true);
		SailingEnabled = Synced("16 - BES - Sailing", "Enabled", v: true, string.Empty, 700);
		SailingGainMultiplier = SyncedRange("16 - BES - Sailing", "XP Multiplier", 1f, 0f, 10f, string.Empty, 690);
		SailingEffectMultiplier = SyncedRange("16 - BES - Sailing", "Effect Multiplier", 1f, 0f, 10f, string.Empty, 680);
		SailingXpPerMeter = SyncedRange("16 - BES - Sailing", "XP Per Meter", 0.02f, 0f, 10f, string.Empty, 670, advanced: true);
		SailingAwardDistance = SyncedRange("16 - BES - Sailing", "Award Distance", 25f, 1f, 1000f, string.Empty, 660, advanced: true);
		SailingSteeringBonusAt100 = SyncedRange("16 - BES - Sailing", "Steering Response At 100", 0.1f, 0f, 1f, string.Empty, 650);
		SailingAccelerationBonusAt100 = SyncedRange("16 - BES - Sailing", "Acceleration At 100", 0.05f, 0f, 1f, string.Empty, 640);
		SailingTopSpeedBonusAt100 = SyncedRange("16 - BES - Sailing", "Top Speed Bonus At 100", 0f, 0f, 1f, string.Empty, 630);
		SailingCollisionDamageReductionAt100 = SyncedRange("16 - BES - Sailing", "Collision Damage Reduction At 100", 0.2f, 0f, 0.95f, string.Empty, 620);
		SailingHeadwindAssistEnabled = Synced("16 - BES - Sailing", "Headwind Assist", v: true, string.Empty, 610);
		SailingDeadZoneStartAt100 = SyncedRange("16 - BES - Sailing", "Level 100 Dead Zone Start", 0.92f, 0.75f, 0.99f, string.Empty, 600);
		SailingDeadZoneEndAt100 = SyncedRange("16 - BES - Sailing", "Level 100 Dead Zone End", 0.97f, 0.8f, 0.999f, string.Empty, 590);
		TamingEnabled = Synced("17 - BES - Taming", "Enabled", v: true, string.Empty, 700);
		TamingGainMultiplier = SyncedRange("17 - BES - Taming", "XP Multiplier", 1f, 0f, 10f, string.Empty, 690);
		TamingEffectMultiplier = SyncedRange("17 - BES - Taming", "Effect Multiplier", 1f, 0f, 10f, string.Empty, 680);
		TamingTimeReductionAt100 = SyncedRange("17 - BES - Taming", "Taming Time Reduction At 100", 0.3f, 0f, 0.9f, string.Empty, 670);
		TamingProgressXpPerFullTame = SyncedRange("17 - BES - Taming", "Progress XP Per Full Tame", 15f, 0f, 500f, string.Empty, 665, advanced: true);
		TamingCompletionXp = SyncedRange("17 - BES - Taming", "Tame Completion XP", 5f, 0f, 100f, string.Empty, 660, advanced: true);
		TamingBreedingXp = SyncedRange("17 - BES - Taming", "Successful Breeding XP", 1f, 0f, 100f, string.Empty, 650, advanced: true);
		TamingInfluenceRadius = SyncedRange("17 - BES - Taming", "Influence Radius", 30f, 1f, 100f, string.Empty, 640, advanced: true);
		MiningBonusEnabled = Synced("30 - Vanilla - Pickaxes", "Additional Pickaxe Damage", v: true, string.Empty, 700);
		MiningBonusMultiplier = SyncedRange("30 - Vanilla - Pickaxes", "Damage Bonus Multiplier", 1f, 0f, 10f, string.Empty, 690);
		MiningPickaxeBonusAt100 = SyncedRange("30 - Vanilla - Pickaxes", "Damage Bonus At 100", 0.25f, 0f, 2f, string.Empty, 680);
		ImprovisedMiningEnabled = Synced("30 - Vanilla - Pickaxes", "Improvised Mining", v: true, string.Empty, 670);
		ImprovisedMiningChanceAt100 = SyncedRange("30 - Vanilla - Pickaxes", "Improvised Mining Chance At 100", 0.08f, 0f, 1f, string.Empty, 660, advanced: true);
		ImprovisedMiningPickaxeDamage = SyncedRange("30 - Vanilla - Pickaxes", "Improvised Pickaxe Damage", 5f, 0f, 100f, string.Empty, 650, advanced: true);
		PickaxeStaminaReductionEnabled = Synced("30 - Vanilla - Pickaxes", "Additional Stamina Reduction", v: true, string.Empty, 640);
		PickaxeStaminaReductionMultiplier = SyncedRange("30 - Vanilla - Pickaxes", "Stamina Effect Multiplier", 1f, 0f, 10f, string.Empty, 630);
		PickaxeMaxReductionAt100 = SyncedRange("30 - Vanilla - Pickaxes", "Stamina Reduction At 100", 0.25f, 0f, 1f, string.Empty, 620);
		PickaxeMinCostMultiplier = SyncedRange("30 - Vanilla - Pickaxes", "Minimum Cost Multiplier", 0.2f, 0.05f, 1f, string.Empty, 610, advanced: true);
		WoodcuttingBonusEnabled = Synced("31 - Vanilla - Wood Cutting", "Additional Chop Damage", v: true, string.Empty, 700);
		WoodcuttingBonusMultiplier = SyncedRange("31 - Vanilla - Wood Cutting", "Chop Bonus Multiplier", 1f, 0f, 10f, string.Empty, 690);
		WoodcuttingChopBonusAt100 = SyncedRange("31 - Vanilla - Wood Cutting", "Chop Bonus At 100", 0.25f, 0f, 2f, string.Empty, 680);
		WoodcuttingMinChopToConsider = SyncedRange("31 - Vanilla - Wood Cutting", "Minimum Chop To Scale", 0.001f, 0f, 1000f, string.Empty, 670, advanced: true);
		WoodcuttingVirtualChopEnabled = Synced("31 - Vanilla - Wood Cutting", "Virtual Chop", v: true, string.Empty, 660);
		WoodcuttingVirtualChopMultiplier = SyncedRange("31 - Vanilla - Wood Cutting", "Virtual Chop Multiplier", 1f, 0f, 10f, string.Empty, 650);
		WoodcuttingVirtualChopMaxConvertAt100 = SyncedRange("31 - Vanilla - Wood Cutting", "Virtual Chop At 100", 0.12f, 0f, 1f, string.Empty, 640);
		WoodcuttingVirtualChopOnlyIfNoChopDamage = Synced("31 - Vanilla - Wood Cutting", "Virtual Chop Only Without Chop Damage", v: true, string.Empty, 630, advanced: true);
		WoodcuttingSeedReturnEnabled = Synced("31 - Vanilla - Wood Cutting", "Additional Seed Return", v: true, string.Empty, 620);
		WoodcuttingSeedReturnChanceAt100 = SyncedRange("31 - Vanilla - Wood Cutting", "Additional Seed Chance At 100", 1f, 0f, 1f, string.Empty, 610);
		WoodcuttingSeedReturnMaxExtraSeeds = SyncedInt("31 - Vanilla - Wood Cutting", "Maximum Additional Seeds", 1, 0, 10, string.Empty, 600);
		WoodcuttingSeedReturnOverrides = Synced("31 - Vanilla - Wood Cutting", "Tree Seed Overrides", "", string.Empty, 590, advanced: true);
		SneakSpeedBonusEnabled = Synced("32 - Vanilla - Sneak", "Crouch Speed Identity", v: true, string.Empty, 700);
		SneakSpeedBonusAt100 = SyncedRange("32 - Vanilla - Sneak", "Speed Bonus At 100", 0.2f, 0f, 1f, string.Empty, 690);
		FarmingEnhancementsEnabled = Synced("33 - Vanilla - Farming & Foraging", "Farming Enhancements", v: true, string.Empty, 700);
		FarmingBonusHarvestChanceAt100 = SyncedRange("33 - Vanilla - Farming & Foraging", "Bonus Harvest Chance At 100", 0.25f, 0f, 1f, string.Empty, 690);
		FarmingBonusHarvestAmount = SyncedInt("33 - Vanilla - Farming & Foraging", "Bonus Harvest Amount", 1, 0, 20, string.Empty, 680);
		ForagingAoeHarvestEnabled = Synced("33 - Vanilla - Farming & Foraging", "Foraging AOE Harvest", v: true, string.Empty, 670);
		ForagingAoeUnlockLevel = SyncedInt("33 - Vanilla - Farming & Foraging", "Foraging AOE Unlock Level", 25, 0, 100, string.Empty, 660);
		ForagingAoeRadiusAtUnlock = SyncedRange("33 - Vanilla - Farming & Foraging", "Foraging AOE Radius At Unlock", 2f, 0.5f, 20f, string.Empty, 650);
		ForagingAoeRadiusAt100 = SyncedRange("33 - Vanilla - Farming & Foraging", "Foraging AOE Radius At 100", 5f, 0.5f, 30f, string.Empty, 640);
		ForagingAoeMaxExtraPickablesAt100 = SyncedInt("33 - Vanilla - Farming & Foraging", "Foraging AOE Max Extra Pickables At 100", 8, 0, 50, string.Empty, 630);
		ForagingAoeRespawningOnly = Synced("33 - Vanilla - Farming & Foraging", "Foraging AOE Respawning Pickables Only", v: true, string.Empty, 620);
		FarmingGrowthTimeDisplayEnabled = Local("33 - Vanilla - Farming & Foraging", "Growth Time Information", v: true, string.Empty, 610);
		FarmingGrowthTimeDisplayUnlockLevel = SyncedInt("33 - Vanilla - Farming & Foraging", "Growth Time Info Unlock Level", 12, 0, 100, string.Empty, 600);
		ForagingRespawnInfoEnabled = Local("33 - Vanilla - Farming & Foraging", "Foraging Respawn Information", v: true, string.Empty, 590);
		ForagingRespawnInfoUnlockLevel = SyncedInt("33 - Vanilla - Farming & Foraging", "Respawn Info Unlock Level", 30, 0, 100, string.Empty, 580);
		CombatIdentitiesEnabled = Synced("40 - Combat Identities", "Enabled", v: true, string.Empty, 700);
		CombatIdentityPowerBudgetAt100 = SyncedRange("40 - Combat Identities", "Power Budget At 100", 0.04f, 0f, 0.2f, string.Empty, 690);
		CraftingExtraYieldEligibilityFix = Synced("50 - Crafting", "Safe Extra Yield Eligibility", v: true, string.Empty, 700);
		GearCraftingXpEnabled = Synced("50 - Crafting", "Gear Crafting XP", v: true, string.Empty, 665);
		GearXpAmmunition = SyncedRange("50 - Crafting", "Gear XP - Ammunition", 1.25f, 1f, 5f, string.Empty, 664);
		GearXpCape = SyncedRange("50 - Crafting", "Gear XP - Capes", 1.5f, 1f, 5f, string.Empty, 663);
		GearXpArmor = SyncedRange("50 - Crafting", "Gear XP - Armor", 1.75f, 1f, 5f, string.Empty, 662);
		GearXpShield = SyncedRange("50 - Crafting", "Gear XP - Shields", 1.75f, 1f, 5f, string.Empty, 661);
		GearXpOneHanded = SyncedRange("50 - Crafting", "Gear XP - One-Handed", 2f, 1f, 5f, string.Empty, 660);
		GearXpRanged = SyncedRange("50 - Crafting", "Gear XP - Bows", 2f, 1f, 5f, string.Empty, 659);
		GearXpTwoHanded = SyncedRange("50 - Crafting", "Gear XP - Two-Handed", 2.25f, 1f, 5f, string.Empty, 658);
		BlacksmithingEnabled = Synced("50 - Crafting", "Blacksmithing Material Efficiency", v: true, string.Empty, 657);
		MaterialMasteryEnabled = Synced("50 - Crafting", "Material Mastery", v: false, string.Empty, 690);
		MaterialMasteryMaxChanceAt100 = SyncedRange("50 - Crafting", "Material Mastery Max Chance At 100", 0.05f, 0f, 0.5f, string.Empty, 680);
		MaterialMasteryMinimumRequirement = SyncedInt("50 - Crafting", "Material Mastery Minimum Requirement", 10, 2, 1000, string.Empty, 670);
		MaterialMasteryMaxSaved = SyncedInt("50 - Crafting", "Material Mastery Max Saved", 10, 1, 100, string.Empty, 660);
		KitchenMasteryEnabled = Synced("51 - Cooking", "Kitchen Mastery", v: true, string.Empty, 700);
		KitchenMasterySpeedAt100 = SyncedRange("51 - Cooking", "Cooking Speed At 100", 0.1f, 0f, 0.5f, string.Empty, 690);
		KitchenMasteryBurnGraceAt100 = SyncedRange("51 - Cooking", "Burn Grace At 100", 0.2f, 0f, 2f, string.Empty, 680);
		KitchenMasteryFermenter = Synced("51 - Cooking", "Affect Fermenter", v: false, string.Empty, 670, advanced: true);
		HookCustomSkillEnablement(VitalityEnabled, 15001);
		HookCustomSkillEnablement(ArcanaEnabled, 15002);
		HookCustomSkillEnablement(EnduranceEnabled, 15003);
		HookCustomSkillEnablement(ExplorationEnabled, 15004);
		HookCustomSkillEnablement(FortitudeEnabled, 15005);
		HookCustomSkillEnablement(HaulingEnabled, 15006);
		HookCustomSkillEnablement(SailingEnabled, 15007);
		HookCustomSkillEnablement(TamingEnabled, 15008);
		BindVanillaXp();
		LogSkillXpEvents = Local("99 - Debug", "Log Skill XP Events", v: false, string.Empty, 100, advanced: true);
		LogCompatibility = Local("99 - Debug", "Log Compatibility", v: true, string.Empty, 90, advanced: true);
	}

	private void HookHudLayout(ConfigEntry<float> entry)
	{
		if (entry == null)
		{
			return;
		}
		entry.SettingChanged += delegate
		{
			try
			{
				TotalLevelHud.ApplyConfigLayout();
			}
			catch (Exception ex)
			{
				if (SkillServices.Log != null)
				{
					SkillServices.Log.LogWarning("[BES config] Failed to apply live HUD layout change: " + ex.Message);
				}
			}
		};
	}

	internal void HookCustomSkillEnablement(ConfigEntry<bool> entry, int skillId)
	{
		if (entry == null)
		{
			return;
		}
		entry.SettingChanged += delegate
		{
			try
			{
				SkillRegistry.NotifySkillEnablementChanged((Skills.SkillType)skillId);
			}
			catch (Exception ex)
			{
				if (SkillServices.Log != null)
				{
					SkillServices.Log.LogWarning("[BES config] Failed to reconcile custom skill " + skillId + " after Enabled changed: " + ex.Message);
				}
			}
		};
	}

	private void BindVanillaXp()
	{
		Skills.SkillType[] array = (Skills.SkillType[])Enum.GetValues(typeof(Skills.SkillType));
		Skills.SkillType[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			Skills.SkillType skillType = array2[i];
			if (skillType != Skills.SkillType.None && skillType != Skills.SkillType.All)
			{
				int key = (int)skillType;
				if (!_xpBySkill.ContainsKey(key))
				{
					_xpBySkill[key] = SyncedRange("60 - XP Multipliers", skillType.ToString() + " XP", 1f, 0f, 10f, string.Empty, 0, advanced: true);
				}
			}
		}
	}

	internal SkillPairPolicy Hauling => new(HaulingEnabled.Value, PerkConfig.EnableHauling?.Value == true);
	internal SkillPairPolicy Sailing => new(SailingEnabled.Value, PerkConfig.EnableVoyager?.Value == true);
	internal SkillPairPolicy Taming => new(TamingEnabled.Value, PerkConfig.EnableAnimalWhisper?.Value == true);

	internal bool IsSkillEnabled(int id)
	{
		return id switch
		{
			15001 => VitalityEnabled.Value,
			15002 => ArcanaEnabled.Value,
			15003 => EnduranceEnabled.Value,
			15004 => ExplorationEnabled.Value,
			15005 => FortitudeEnabled.Value,
			15006 => Hauling.Enabled,
			15007 => Sailing.Enabled,
			15008 => Taming.Enabled,
			_ => true,
		};
	}

	internal float GetSkillGainMultiplier(int id)
	{
		return id switch
		{
			15001 => VitalityGainMultiplier.Value,
			15002 => ArcanaGainMultiplier.Value,
			15003 => EnduranceGainMultiplier.Value,
			15004 => ExplorationGainMultiplier.Value,
			15005 => FortitudeGainMultiplier.Value,
			15006 => HaulingGainMultiplier.Value,
			15007 => SailingGainMultiplier.Value,
			15008 => TamingGainMultiplier.Value,
			_ => 1f,
		};
	}

	internal float GetSkillEffectMultiplier(int id)
	{
		return id switch
		{
			15001 => VitalityEffectMultiplier.Value,
			15002 => ArcanaEffectMultiplier.Value,
			15003 => EnduranceEffectMultiplier.Value,
			15004 => ExplorationEffectMultiplier.Value,
			15005 => FortitudeEffectMultiplier.Value,
			15006 => HaulingEffectMultiplier.Value,
			15007 => SailingEffectMultiplier.Value,
			15008 => TamingEffectMultiplier.Value,
			_ => 1f,
		};
	}

	internal float GetXpMultiplier(Skills.SkillType type)
	{
		if (SkillRegistry.TryGetCustomSkill(type, out var skill))
		{
			return GetSkillGainMultiplier(skill.FixedSkillId);
		}
		ConfigEntry<float> value;
		return _xpBySkill.TryGetValue((int)type, out value) ? value.Value : 1f;
	}

	internal bool IsExcludedFromTotalLevel(Skills.SkillType type)
	{
		return _totalExcluded.Contains((int)type);
	}

	private void ParseExcluded()
	{
		_totalExcluded.Clear();
		string text = ((TotalLevelExcludedSkillIds != null) ? TotalLevelExcludedSkillIds.Value : string.Empty);
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		string[] array = text.Split(new char[1] { ',' });
		for (int i = 0; i < array.Length; i++)
		{
			if (int.TryParse(array[i].Trim(), out var result))
			{
				_totalExcluded.Add(result);
			}
		}
	}

	private ConfigEntry<T> Synced<T>(string g, string n, T v, string d, int order, bool advanced = false)
	{
		ConfigEntry<T> configEntry = AllInOne.ExtensionSettings.Bind("BalrondExtraSkills", g, n, v, null);
		return configEntry;
	}

	private ConfigEntry<float> SyncedRange(string g, string n, float v, float min, float max, string d, int order, bool advanced = false)
	{
		ConfigEntry<float> configEntry = AllInOne.ExtensionSettings.Bind("BalrondExtraSkills", g, n, v, new AcceptableValueRange<float>(min, max));
		return configEntry;
	}

	private ConfigEntry<int> SyncedInt(string g, string n, int v, int min, int max, string d, int order, bool advanced = false)
	{
		ConfigEntry<int> configEntry = AllInOne.ExtensionSettings.Bind("BalrondExtraSkills", g, n, v, new AcceptableValueRange<int>(min, max));
		return configEntry;
	}

	private ConfigEntry<T> Local<T>(string g, string n, T v, string d, int order, bool advanced = false)
	{
		return AllInOne.ExtensionSettings.Bind("BalrondExtraSkills", g, n, v, local: true);
	}

	private ConfigEntry<float> LocalRange(string g, string n, float v, float min, float max, string d, int order)
	{
		return AllInOne.ExtensionSettings.Bind("BalrondExtraSkills", g, n, v, new AcceptableValueRange<float>(min, max), true);
	}
}
