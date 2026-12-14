using System;
using System.Collections;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using ImpactfulSkills.common;
using ImpactfulSkills.modules;
using ImpactfulSkills.patches;
using Jotunn.Entities;
using Jotunn.Extensions;
using Jotunn.Managers;
using UnityEngine;

namespace ImpactfulSkills;

internal class ValConfig
{
	private const bool UseNumberedSections = false;

	public static ConfigFile cfg;

	public static ConfigEntry<bool> EnableDebugMode;

	public const string cfgFolder = "ImpactfulSkills";

	public static bool AOEFeaturesEnabled = true;

	public static ConfigEntry<KeyboardShortcut> AOEToggleHotkey;

	public static ConfigEntry<bool> EnableUnlockMessages;

	public static ConfigEntry<bool> ShowUnlockMessages;

	public static ConfigEntry<bool> EnableWoodcutting;

	public static ConfigEntry<float> WoodCuttingDmgMod;

	public static ConfigEntry<float> WoodCuttingLootFactor;

	public static ConfigEntry<bool> WoodcuttingBonusesPastLevel100;

	public static ConfigEntry<bool> EnableMining;

	public static ConfigEntry<float> MiningDmgMod;

	public static ConfigEntry<float> MiningLootFactor;

	public static ConfigEntry<float> MiningAOERange;

	public static ConfigEntry<float> MiningAOELevel;

	public static ConfigEntry<bool> EnableMiningAOE;

	public static ConfigEntry<bool> EnableMiningRockBreaker;

	public static ConfigEntry<bool> ProtectLeviathansWhenMined;

	public static ConfigEntry<float> RockBreakerMaxChance;

	public static ConfigEntry<int> RockBreakerRequiredLevel;

	public static ConfigEntry<float> RockBreakerDamage;

	public static ConfigEntry<int> MinehitsPerInterval;

	public static ConfigEntry<float> ChanceForAOEOnHit;

	public static ConfigEntry<bool> SkillLevelBonusEnabledForMiningDropChance;

	public static ConfigEntry<bool> ChanceForAOEOnHitScalesWithSkill;

	public static ConfigEntry<bool> EnableMiningCritHit;

	public static ConfigEntry<int> RequiredLevelForMiningCrit;

	public static ConfigEntry<float> ChanceForMiningCritHit;

	public static ConfigEntry<float> CriticalHitDmgMult;

	public static ConfigEntry<bool> SkipNonRockDropIncreases;

	public static ConfigEntry<bool> ReducedChanceDropsForLowAmountDrops;

	public static ConfigEntry<float> DistanceMiningDropMultiplierChecks;

	public static ConfigEntry<float> RockbreakerSafetyResetTimeout;

	public static ConfigEntry<string> SkipNonRockDropPrefabs;

	public static ConfigEntry<bool> FractionalDropsAsChance;

	public static ConfigEntry<bool> MiningBonusesPastLevel100;

	public static ConfigEntry<bool> EnableStealth;

	public static ConfigEntry<float> SneakSpeedFactor;

	public static ConfigEntry<float> SneakNoiseReductionLevel;

	public static ConfigEntry<float> SneakNoiseReductionFactor;

	public static ConfigEntry<bool> EnableSneakBonusDamage;

	public static ConfigEntry<int> SneakBackstabBonusLevel;

	public static ConfigEntry<float> SneakBackstabBonusFactor;

	public static ConfigEntry<bool> SneakBonusesPastLevel100;

	public static ConfigEntry<bool> EnableRun;

	public static ConfigEntry<float> RunSpeedFactor;

	public static ConfigEntry<bool> RunBonusesPastLevel100;

	public static ConfigEntry<bool> EnableJump;

	public static ConfigEntry<float> JumpHeightFactor;

	public static ConfigEntry<float> JumpHeightRequiredLevel;

	public static ConfigEntry<bool> EnableFallDamageReduction;

	public static ConfigEntry<float> FallDamageReductionFactor;

	public static ConfigEntry<float> FallDamageReductionRequiredLevel;

	public static ConfigEntry<float> FallDamageHeightBonus;

	public static ConfigEntry<float> FallDamageHeightRequiredLevel;

	public static ConfigEntry<bool> EnableFallDamageHeightBonus;

	public static ConfigEntry<bool> JumpBonusesPastLevel100;

	public static ConfigEntry<bool> EnableAnimalWhisper;

	public static ConfigEntry<float> AnimalTamingSpeedFactor;

	public static ConfigEntry<float> TamedAnimalLootIncreaseFactor;

	public static ConfigEntry<float> AnimalHandlingLootRange;

	public static ConfigEntry<bool> AnimalHandlingFractionalDropsAsChance;

	public static ConfigEntry<int> BetterBeesLevel;

	public static ConfigEntry<bool> EnableBeeBonuses;

	public static ConfigEntry<int> BeeBiomeUnrestrictedLevel;

	public static ConfigEntry<bool> EnableBeeBiomeUnrestricted;

	public static ConfigEntry<float> BeeHoneyOutputIncreaseBySkill;

	public static ConfigEntry<float> BeeHarvestXP;

	public static ConfigEntry<float> AnimalBreedingXP;

	public static ConfigEntry<float> AnimalBreedingXPRange;

	public static ConfigEntry<bool> EnableAnimalBonusStar;

	public static ConfigEntry<int> AnimalBonusStarRequiredLevel;

	public static ConfigEntry<float> AnimalBonusStarChance;

	public static ConfigEntry<bool> EnableTamingProgressDisplay;

	public static ConfigEntry<float> TamingProgressDisplayRange;

	public static ConfigEntry<bool> EnableTamingCalm;

	public static ConfigEntry<int> TamingCalmLevel;

	public static ConfigEntry<float> TamingCalmAttackedCooldown;

	public static ConfigEntry<bool> EnableTamingHandFeeding;

	public static ConfigEntry<float> TamingHandFeedCooldown;

	public static ConfigEntry<float> TamingHandFeedMinPercent;

	public static ConfigEntry<float> TamingHandFeedMaxPercent;

	public static ConfigEntry<float> TamingHandFeedXP;

	public static ConfigEntry<bool> AnimalHandlingBonusesPastLevel100;

	public static ConfigEntry<bool> EnableGathering;

	public static ConfigEntry<bool> EnableGatheringAOE;

	public static ConfigEntry<float> GatheringRangeFactor;

	public static ConfigEntry<float> ScytheHarvestRangeMultiplier;

	public static ConfigEntry<int> FarmingRangeRequiredLevel;

	public static ConfigEntry<string> GatheringLuckLevels;

	public static ConfigEntry<string> GatheringDisallowedItems;

	public static ConfigEntry<string> GatheringAllowedItems;

	public static ConfigEntry<bool> EnableFarmingBiomeUnrestricted;

	public static ConfigEntry<int> FarmingBiomeUnrestrictedLevel;

	public static ConfigEntry<bool> EnableFarmingGrowthTimeDisplay;

	public static ConfigEntry<int> FarmingGrowthTimeDisplayLevel;

	public static ConfigEntry<bool> EnableFarmingMultiPlant;

	public static ConfigEntry<int> FarmingMultiplantRequiredLevel;

	public static ConfigEntry<int> FarmingMultiplantMaxPlantedAtOnce;

	public static ConfigEntry<int> FarmingMultiplantColumnCount;

	public static ConfigEntry<int> FarmingMultiplantCountIncrement;

	public static ConfigEntry<bool> FarmingMultiPlantSnapToExisting;

	public static ConfigEntry<float> FarmingMultiPlantBufferSpace;

	public static ConfigEntry<float> PlantingCostStaminaReduction;

	public static ConfigEntry<float> PlantingSnapDistance;

	public static ConfigEntry<float> PlantingAOEHarvestResetSafety;

	public static ConfigEntry<bool> PreferOtherPlantGrid;

	public static ConfigEntry<string> FarmingSnapStyle;

	public static ConfigEntry<bool> FarmingSnapPreferCardinal;

	public static ConfigEntry<bool> EnableSnappingToOtherPlants;

	public static ConfigEntry<float> FarmingMultiPlantDistanceBufferModifier;

	public static ConfigEntry<bool> FarmingMultiPlantPersistOrientation;

	public static ConfigEntry<bool> FarmingMultiPlantRandomRotation;

	public static ConfigEntry<bool> FarmingMultiPlantCenterRows;

	public static ConfigEntry<bool> FarmingMultiPlantCenterColumns;

	public static ConfigEntry<bool> FarmingBonusesPastLevel100;

	public static ConfigEntry<bool> EnableVoyager;

	public static ConfigEntry<int> VoyagerSkillXPCheckFrequency;

	public static ConfigEntry<float> VoyagerReduceCuttingStart;

	public static ConfigEntry<float> VoyagerCuttingMinAngle;

	public static ConfigEntry<float> VoyagerSailingSpeedFactor;

	public static ConfigEntry<float> VoyagerIncreaseExplorationRadius;

	public static ConfigEntry<float> VoyagerPaddleSpeedBonus;

	public static ConfigEntry<float> VoyagerPaddleSpeedBonusLevel;

	public static ConfigEntry<bool> EnableBoatDamageReduction;

	public static ConfigEntry<int> BoatDamageReductionLevel;

	public static ConfigEntry<float> VoyagerDamageReductionAmount;

	public static ConfigEntry<bool> VoyagerImpactResistance;

	public static ConfigEntry<int> VoyagerImpactResistanceLevel;

	public static ConfigEntry<bool> EnableFriendsRowSpeedBonus;

	public static ConfigEntry<float> MaxFriendsRowSpeedBonus;

	public static ConfigEntry<bool> VoyagerBonusesPastLevel100;

	public static ConfigEntry<bool> EnableWeaponSkill;

	public static ConfigEntry<float> WeaponSkillStaminaReduction;

	public static ConfigEntry<float> WeaponSkillBowDrawStaminaCostReduction;

	public static ConfigEntry<float> WeaponSkillParryBonus;

	public static ConfigEntry<float> WeaponSkillEquipSpeedFactor;

	public static ConfigEntry<int> WeaponSkillEquipRequiredLevel;

	public static ConfigEntry<bool> EnableCrossbowReloadPause;

	public static ConfigEntry<int> CrossbowReloadPauseLevel;

	public static ConfigEntry<bool> EnableMagicReloadPause;

	public static ConfigEntry<int> MagicReloadPauseLevel;

	public static ConfigEntry<bool> EnableCrossbowDistanceXP;

	public static ConfigEntry<float> CrossbowDistanceXPMaxBonus;

	public static ConfigEntry<float> CrossbowDistanceXPMaxDistance;

	public static ConfigEntry<bool> EnableBowDistanceXP;

	public static ConfigEntry<float> BowDistanceXPMaxBonus;

	public static ConfigEntry<float> BowDistanceXPMinDistance;

	public static ConfigEntry<float> BowDistanceXPMaxDistance;

	public static ConfigEntry<float> BowDistanceXPCurve;

	public static ConfigEntry<bool> WeaponSkillBonusesPastLevel100;

	public static ConfigEntry<bool> EnableCooking;

	public static ConfigEntry<bool> EnableCookingDegradeReduction;

	public static ConfigEntry<bool> EnableCookingBonusItems;

	public static ConfigEntry<float> ChanceForCookingBonusItems;

	public static ConfigEntry<int> RequiredLevelForBonusCookingItems;

	public static ConfigEntry<int> CookingBonusItemMaxAmount;

	public static ConfigEntry<float> CookingBurnReduction;

	public static ConfigEntry<bool> EnableCookingStreak;

	public static ConfigEntry<float> CookingStreakBonusPerFood;

	public static ConfigEntry<float> CookingStreakMaxBonus;

	public static ConfigEntry<float> CookingStreakTimeout;

	public static ConfigEntry<bool> CookingStreakShowText;

	public static ConfigEntry<bool> EnableCookingEatXP;

	public static ConfigEntry<float> CookingEatXPPerFoodStat;

	public static ConfigEntry<bool> EnableCookingStaminaRegen;

	public static ConfigEntry<int> CookingStaminaRegenRequiredLevel;

	public static ConfigEntry<float> CookingStaminaRegenFactor;

	public static ConfigEntry<bool> CookingBonusesPastLevel100;

	public static ConfigEntry<bool> EnableHauling;

	public static ConfigEntry<bool> EnableCarryWeightBonus;

	public static ConfigEntry<float> HaulingMaxWeightBonus;

	public static ConfigEntry<bool> EnableHaulingCartMassReduction;

	public static ConfigEntry<float> HaulingCartMassReduction;

	public static ConfigEntry<float> HaulingXPRate;

	public static ConfigEntry<int> HaulingXPCheckInterval;

	public static ConfigEntry<float> HaulingXPMinDistance;

	public static ConfigEntry<bool> EnableHaulingCarryWeightXP;

	public static ConfigEntry<float> HaulingCarryWeightXPMinWeight;

	public static ConfigEntry<float> HaulingCarryWeightXPRate;

	public static ConfigEntry<float> HaulingMaxLoadRatio;

	public static ConfigEntry<bool> HaulingBonusesPastLevel100;

	public static ConfigEntry<bool> EnableBloodMagic;

	public static ConfigEntry<float> BloodMagicXPForShieldDamageRatio;

	public static ConfigEntry<float> BloodMagicXP;

	public static ConfigEntry<bool> EnableBloodMagicShieldReset;

	public static ConfigEntry<int> BloodMagicShieldResetLevel;

	public static ConfigEntry<bool> EnableElementalMagic;

	public static ConfigEntry<bool> EnableElementalMagicSpreadReduction;

	public static ConfigEntry<int> ElementalMagicSpreadReductionLevel;

	public static ConfigEntry<float> ElementalMagicProjectileSpreadReduction;

	public static ConfigEntry<bool> EnableKnowledgeSharing;

	public static ConfigEntry<float> AnimalTamingSkillGainRate;

	public static ConfigEntry<float> VoyagerSkillGainRate;

	public static ConfigEntry<float> SharedKnowledgeSkillBonusRate;

	public static ConfigEntry<float> SharedKnowledgeCap;

	public static ConfigEntry<string> SharedKnowledgeIgnoreList;

	public static ConfigEntry<bool> EnableCrafting;

	public static ConfigEntry<bool> EnableDurabilitySaves;

	public static ConfigEntry<bool> ScaleDurabilitySaveBySkillLevel;

	public static ConfigEntry<bool> EnableDurabilityLossPrevention;

	public static ConfigEntry<int> DurabilitySaveLevel;

	public static ConfigEntry<float> ChanceForDurabilityLossPrevention;

	public static ConfigEntry<int> CraftingMaxBonus;

	public static ConfigEntry<float> CraftingBonusChance;

	public static ConfigEntry<bool> EnableBonusItemCrafting;

	public static ConfigEntry<bool> EnableCraftBonusAsFraction;

	public static ConfigEntry<float> CraftBonusFractionOfCraftNumber;

	public static ConfigEntry<int> CraftingBonusCraftsLevel;

	public static ConfigEntry<bool> EnableMaterialReturns;

	public static ConfigEntry<int> CraftingMaterialReturnsLevel;

	public static ConfigEntry<float> MaxCraftingMaterialReturnPercent;

	public static ConfigEntry<float> ChanceForMaterialReturn;

	public static ConfigEntry<bool> RefundIdolsFromCrafting;

	public static ConfigEntry<bool> RefundForgeOfPotentialIdols;

	public static ConfigEntry<bool> ScaleCraftedEquipmentQuality;

	public static ConfigEntry<bool> CraftingBonusesPastLevel100;

	public static ConfigEntry<bool> EnableForging;

	public static ConfigEntry<bool> EnableStationBonusTier1;

	public static ConfigEntry<int> StationBonusTier1Level;

	public static ConfigEntry<string> StationBonusTier1Stations;

	public static ConfigEntry<int> StationBonusTier1Amount;

	public static ConfigEntry<bool> EnableStationBonusTier2;

	public static ConfigEntry<int> StationBonusTier2Level;

	public static ConfigEntry<string> StationBonusTier2Stations;

	public static ConfigEntry<int> StationBonusTier2Amount;

	public static ConfigEntry<bool> EnableRefinementBonus;

	public static ConfigEntry<int> RefinementBonusLevel;

	public static ConfigEntry<float> RefineSuccessChanceBonus;

	public static ConfigEntry<float> RefineBreakChanceReduction;

	public static ConfigEntry<float> RefineBreakRefundBonus;

	public static ConfigEntry<bool> EnableRefinementDecay;

	public static ConfigEntry<int> RefineDecayStartLevel;

	public static ConfigEntry<float> RefineDecayRate;

	public static ConfigEntry<bool> CapRefinedBreakRefund;

	public static ConfigEntry<bool> RollRefinementsWhenAttempted;

	public static ConfigEntry<bool> EnableMasterwork;

	public static ConfigEntry<int> MasterworkLevel;

	public static ConfigEntry<float> MasterworkStatBonus;

	public static ConfigEntry<bool> EnableLightweight;

	public static ConfigEntry<int> LightweightLevel;

	public static ConfigEntry<float> LightweightWeightReduction;

	public static ConfigEntry<float> LightweightMovementPenaltyReduction;

	public static ConfigEntry<float> LightweightNoPenaltyStatBonus;

	public static ConfigEntry<string> ForgingStationXPWeights;

	public static ConfigEntry<float> ForgingStationCraftXP;

	public static ConfigEntry<float> ForgingEquipmentCraftXP;

	public static ConfigEntry<float> ForgingUpgradeXP;

	public static ConfigEntry<float> ForgingRefineAttemptXP;

	public static ConfigEntry<float> ForgingRefineSuccessXPMultiplier;

	public static ConfigEntry<string> ForgingNoXPItems;

	public static ConfigEntry<string> ForgingMetalIngredients;

	public static ConfigEntry<float> ForgingNonMetalXPMultiplier;

	public static ConfigEntry<bool> ForgingBonusesPastLevel100;

	public static ConfigEntry<bool> EnableSwimming;

	public static ConfigEntry<int> SwimSpeedRequiredLevel;

	public static ConfigEntry<float> SwimmingSpeedFactor;

	public static ConfigEntry<bool> EnableSwimStaminaCostReduction;

	public static ConfigEntry<int> SwimStaminaReductionLevel;

	public static ConfigEntry<float> SwimStaminaCostReductionFactor;

	public static ConfigEntry<bool> SwimmingBonusesPastLevel100;

	public static ConfigEntry<bool> EnableBlocking;

	public static ConfigEntry<int> BlockPowerRequiredLevel;

	public static ConfigEntry<float> BlockPowerFactor;

	public static ConfigEntry<int> BlockStaminaGainRequiredLevel;

	public static ConfigEntry<float> BlockStaminaGainFactor;

	public static ConfigEntry<bool> EnableParryStaminaGain;

	public static ConfigEntry<bool> BlockingBonusesPastLevel100;

	public static ConfigEntry<bool> EnableQualityIngredientScaling;

	public static ConfigEntry<float> QualityIngredientOutputMultiplier;

	public static ConfigEntry<bool> RestrictQualityScalingToFish;

	public static ConfigEntry<bool> ScaleNonStackingCraftOutputs;

	public static ConfigEntry<bool> FishingBonusesPastLevel100;

	public static ConfigEntry<bool> EnableDodge;

	public static ConfigEntry<bool> DodgeBonusesPastLevel100;

	public static ConfigEntry<bool> EnableRide;

	public static ConfigEntry<bool> RideBonusesPastLevel100;

	public static ConfigEntry<bool> EnableExtraStamina;

	public static ConfigEntry<float> ExtraStaminaPerSkill;

	public static ConfigEntry<StatGains.BonusStaminaSkills> EnableExtraStaminaSkills;

	public static ConfigEntry<bool> EnableExtraEitr;

	public static ConfigEntry<float> ExtraEitrPerSkill;

	public static ConfigEntry<StatGains.BonusEitrSkills> EnableExtraEitrSkills;

	internal static CustomRPC SkillIncreaseXP;

	public ValConfig(ConfigFile cf)
	{
		cfg = cf;
		CreateConfigValues(cf);
		Logger.setDebugLogging(EnableDebugMode.Value);

		SkillIncreaseXP = NetworkManager.Instance.AddRPC(AllInOne.NetworkProtocol.Breeding, OnServerReceiveXPRequest, OnClientReceiveXPGrant);
	}

	private void CreateConfigValues(ConfigFile Config)
	{
		EnableDebugMode = AllInOne.ExtensionSettings.Bind("ImpactfulSkills", "Client config", "EnableDebugMode", false, null, true);
		EnableDebugMode.SettingChanged += Logger.enableDebugLogging;
		AOEToggleHotkey = BindClientConfig("Client config", "AOEToggleHotkey", new KeyboardShortcut(KeyCode.N), string.Empty);
		ShowUnlockMessages = BindClientConfig("Client config", "ShowUnlockMessages", value: true, string.Empty);
		EnableUnlockMessages = BindServerConfig("Notifications", "EnableUnlockMessages", value: true, string.Empty);
		EnableAnimalWhisper = BindServerConfig("AnimalHandling", "EnableAnimalWhisper", value: true, string.Empty);
		AnimalTamingSpeedFactor = BindServerConfig("AnimalHandling", "AnimalTamingSpeedFactor", 6f, string.Empty, advanced: false, 1f, 10f);
		TamedAnimalLootIncreaseFactor = BindServerConfig("AnimalHandling", "TamedAnimalLootIncreaseFactor", 3f, string.Empty, advanced: false, 1f, 10f);
		AnimalHandlingLootRange = BindServerConfig("AnimalHandling", "AnimalHandlingLootRange", 20f, string.Empty, advanced: false, 1f, 100f);
		AnimalHandlingFractionalDropsAsChance = BindServerConfig("AnimalHandling", "AnimalHandlingFractionalDropsAsChance", value: true, string.Empty);
		EnableBeeBonuses = BindServerConfig("AnimalHandling", "EnableBeeBonuses", value: true, string.Empty);
		BetterBeesLevel = BindServerConfig("AnimalHandling", "BetterBeesLevel", 15, string.Empty, advanced: false, 0, 100);
		BeeHoneyOutputIncreaseBySkill = BindServerConfig("AnimalHandling", "BeeHoneyOutputIncreaseBySkill", 1f, string.Empty);
		EnableBeeBiomeUnrestricted = BindServerConfig("AnimalHandling", "EnableBeeBiomeUnrestricted", value: true, string.Empty);
		BeeBiomeUnrestrictedLevel = BindServerConfig("AnimalHandling", "BeeBiomeUnrestrictedLevel", 25, string.Empty, advanced: false, 0, 100);
		BeeHarvestXP = BindServerConfig("AnimalHandling", "BeeHarvestXP", 2f, string.Empty, advanced: false, 0f, 20f);
		AnimalBreedingXP = BindServerConfig("AnimalHandling", "AnimalBreedingXP", 5f, string.Empty, advanced: false, 0f, 50f);
		AnimalBreedingXPRange = BindServerConfig("AnimalHandling", "AnimalBreedingXPRange", 30f, string.Empty, advanced: false, 1f, 100f);
		EnableAnimalBonusStar = BindServerConfig("AnimalHandling", "EnableAnimalBonusStar", value: true, string.Empty);
		AnimalBonusStarRequiredLevel = BindServerConfig("AnimalHandling", "AnimalBonusStarRequiredLevel", 75, string.Empty, advanced: false, 0, 100);
		AnimalBonusStarChance = BindServerConfig("AnimalHandling", "AnimalBonusStarChance", 0.25f, string.Empty, advanced: false, 0f, 1f);
		EnableTamingProgressDisplay = BindClientConfig("AnimalHandling", "EnableTamingProgressDisplay", value: true, string.Empty);
		TamingProgressDisplayRange = BindClientConfig("AnimalHandling", "TamingProgressDisplayRange", 40f, string.Empty, advanced: false, 5f, 100f);
		EnableTamingCalm = BindServerConfig("AnimalHandling", "EnableTamingCalm", value: true, string.Empty);
		TamingCalmLevel = BindServerConfig("AnimalHandling", "TamingCalmLevel", 15, string.Empty, advanced: false, 0, 100);
		TamingCalmAttackedCooldown = BindServerConfig("AnimalHandling", "TamingCalmAttackedCooldown", 60f, string.Empty, advanced: false, 0f, 600f);
		EnableTamingHandFeeding = BindServerConfig("AnimalHandling", "EnableTamingHandFeeding", value: true, string.Empty);
		TamingHandFeedCooldown = BindServerConfig("AnimalHandling", "TamingHandFeedCooldown", 30f, string.Empty, advanced: false, 5f, 300f);
		TamingHandFeedMinPercent = BindServerConfig("AnimalHandling", "TamingHandFeedMinPercent", 2f, string.Empty, advanced: false, 0f, 50f);
		TamingHandFeedMaxPercent = BindServerConfig("AnimalHandling", "TamingHandFeedMaxPercent", 25f, string.Empty, advanced: false, 0f, 50f);
		TamingHandFeedXP = BindServerConfig("AnimalHandling", "TamingHandFeedXP", 3f, string.Empty, advanced: false, 0f, 50f);
		AnimalHandlingBonusesPastLevel100 = BindServerConfig("AnimalHandling", "AnimalHandlingBonusesPastLevel100", value: false, PastLevel100Description("Animal Handling"));
		EnableBlocking = BindServerConfig("Blocking", "EnableBlocking", value: true, string.Empty);
		BlockPowerRequiredLevel = BindServerConfig("Blocking", "BlockPowerRequiredLevel", 25, string.Empty, advanced: true, 0, 100);
		BlockPowerFactor = BindServerConfig("Blocking", "BlockPowerFactor", 0.75f, string.Empty, advanced: true, 0.5f, 2f);
		BlockStaminaGainRequiredLevel = BindServerConfig("Blocking", "BlockStaminaGainRequiredLevel", 40, string.Empty, advanced: true, 0, 100);
		BlockStaminaGainFactor = BindServerConfig("Blocking", "BlockStaminaGainFactor", 0.5f, string.Empty, advanced: true, 0.5f, 2f);
		EnableParryStaminaGain = BindServerConfig("Blocking", "EnableParryStaminaGain", value: false, string.Empty);
		BlockingBonusesPastLevel100 = BindServerConfig("Blocking", "BlockingBonusesPastLevel100", value: false, PastLevel100Description("Blocking"));
		EnableBloodMagic = BindServerConfig("BloodMagic", "EnableBloodMagic", value: true, string.Empty);
		BloodMagicXPForShieldDamageRatio = BindServerConfig("BloodMagic", "BloodMagicXPForShieldDamageRatio", 50f, string.Empty, advanced: false, 1f, 200f);
		BloodMagicXP = BindServerConfig("BloodMagic", "BloodMagicXP", 1f, string.Empty, advanced: false, 0.1f, 10f);
		EnableBloodMagicShieldReset = BindServerConfig("BloodMagic", "EnableBloodMagicShieldReset", value: true, string.Empty);
		BloodMagicShieldResetLevel = BindServerConfig("BloodMagic", "BloodMagicShieldResetLevel", 50, string.Empty, advanced: false, 1, 100);
		EnableElementalMagic = BindServerConfig("ElementalMagic", "EnableElementalMagic", value: true, string.Empty);
		EnableElementalMagicSpreadReduction = BindServerConfig("ElementalMagic", "EnableElementalMagicSpreadReduction", value: true, string.Empty);
		ElementalMagicSpreadReductionLevel = BindServerConfig("ElementalMagic", "ElementalMagicSpreadReductionLevel", 25, string.Empty, advanced: false, 0, 100);
		ElementalMagicProjectileSpreadReduction = BindServerConfig("ElementalMagic", "ElementalMagicProjectileSpreadReduction", 0.5f, string.Empty, advanced: false, 0f, 1f);
		EnableCooking = BindServerConfig("Cooking", "EnableCooking", value: true, string.Empty);
		EnableCookingDegradeReduction = BindServerConfig("Cooking", "EnableCookingDegradeReduction", value: true, string.Empty);
		EnableCookingBonusItems = BindServerConfig("Cooking", "EnableCookingBonusItems", value: true, string.Empty);
		RequiredLevelForBonusCookingItems = BindServerConfig("Cooking", "RequiredLevelForBonusCookingItems", 10, string.Empty, advanced: false, 0, 100);
		ChanceForCookingBonusItems = BindServerConfig("Cooking", "ChanceForCookingBonusItems", 0.4f, string.Empty, advanced: false, 0f, 1f);
		CookingBonusItemMaxAmount = BindServerConfig("Cooking", "CookingBonusItemMaxAmount", 3, string.Empty, advanced: true, 0, 10);
		CookingBurnReduction = BindServerConfig("Cooking", "CookingBurnReduction", 0.5f, string.Empty, advanced: false, 0.1f, 1f);
		EnableCookingStreak = BindServerConfig("Cooking", "EnableCookingStreak", value: true, string.Empty);
		CookingStreakBonusPerFood = BindServerConfig("Cooking", "CookingStreakBonusPerFood", 0.1f, string.Empty, advanced: false, 0f, 1f);
		CookingStreakMaxBonus = BindServerConfig("Cooking", "CookingStreakMaxBonus", 1f, string.Empty, advanced: false, 0f, 10f);
		CookingStreakTimeout = BindServerConfig("Cooking", "CookingStreakTimeout", 120f, string.Empty, advanced: false, 0f, 600f);
		CookingStreakShowText = BindClientConfig("Cooking", "CookingStreakShowText", value: true, string.Empty);
		EnableCookingEatXP = BindServerConfig("Cooking", "EnableCookingEatXP", value: true, string.Empty);
		CookingEatXPPerFoodStat = BindServerConfig("Cooking", "CookingEatXPPerFoodStat", 0.01f, string.Empty, advanced: false, 0f, 1f);
		EnableCookingStaminaRegen = BindServerConfig("Cooking", "EnableCookingStaminaRegen", value: true, string.Empty);
		CookingStaminaRegenRequiredLevel = BindServerConfig("Cooking", "CookingStaminaRegenRequiredLevel", 25, string.Empty, advanced: false, 0, 100);
		CookingStaminaRegenFactor = BindServerConfig("Cooking", "CookingStaminaRegenFactor", 0.25f, string.Empty, advanced: false, 0f, 2f);
		CookingBonusesPastLevel100 = BindServerConfig("Cooking", "CookingBonusesPastLevel100", value: false, PastLevel100Description("Cooking"));
		EnableCrafting = BindServerConfig("Crafting", "EnableCrafting", value: true, string.Empty);
		EnableDurabilityLossPrevention = BindServerConfig("Crafting", "EnableDurabilityLossPrevention", value: true, string.Empty);
		EnableDurabilitySaves = BindServerConfig("Crafting", "EnableDurabilitySaves", value: true, string.Empty);
		DurabilitySaveLevel = BindServerConfig("Crafting", "DurabilitySaveLevel", 25, string.Empty);
		ChanceForDurabilityLossPrevention = BindServerConfig("Crafting", "ChanceForDurabilityLossPrevention", 0.25f, string.Empty, advanced: false, 0f, 1f);
		ScaleDurabilitySaveBySkillLevel = BindServerConfig("Crafting", "ScaleDurabilitySaveBySkillLevel", value: true, string.Empty);
		EnableBonusItemCrafting = BindServerConfig("Crafting", "EnableBonusItemCrafting", value: true, string.Empty);
		CraftingBonusCraftsLevel = BindServerConfig("Crafting", "CraftingBonusCraftsLevel", 50, string.Empty, advanced: false, 0, 100);
		CraftingMaxBonus = BindServerConfig("Crafting", "CraftingMaxBonus", 3, string.Empty);
		CraftingBonusChance = BindServerConfig("Crafting", "CraftingBonusChance", 0.3f, string.Empty, advanced: false, 0f, 1f);
		EnableCraftBonusAsFraction = BindServerConfig("Crafting", "EnableCraftBonusAsFraction", value: true, string.Empty);
		CraftBonusFractionOfCraftNumber = BindServerConfig("Crafting", "CraftBonusFractionOfCraftNumber", 0.25f, string.Empty);
		EnableMaterialReturns = BindServerConfig("Crafting", "EnableMaterialReturns", value: true, string.Empty);
		CraftingMaterialReturnsLevel = BindServerConfig("Crafting", "CraftingMaterialReturnsLevel", 75, string.Empty, advanced: false, 0, 100);
		MaxCraftingMaterialReturnPercent = BindServerConfig("Crafting", "MaxCraftingMaterialReturnPercent", 0.3f, string.Empty, advanced: false, 0f, 1f);
		ChanceForMaterialReturn = BindServerConfig("Crafting", "ChanceForMaterialReturn", 0.15f, string.Empty, advanced: false, 0f, 1f);
		RefundIdolsFromCrafting = BindServerConfig("Crafting", "RefundIdolsFromCrafting", value: false, string.Empty);
		RefundForgeOfPotentialIdols = BindServerConfig("Crafting", "RefundForgeOfPotentialIdols", value: false, string.Empty);
		ScaleCraftedEquipmentQuality = BindServerConfig("Crafting", "ScaleCraftedEquipmentQuality", value: true, string.Empty);
		CraftingBonusesPastLevel100 = BindServerConfig("Crafting", "CraftingBonusesPastLevel100", value: false, PastLevel100Description("Crafting", "Can make crafting refunds hand back more materials than a craft costs."));
		EnableDodge = BindServerConfig("Dodge", "EnableDodge", value: true, string.Empty);
		DodgeBonusesPastLevel100 = BindServerConfig("Dodge", "DodgeBonusesPastLevel100", value: false, PastLevel100Description("Dodge"));
		EnableQualityIngredientScaling = BindServerConfig("Fishing", "EnableQualityIngredientScaling", value: true, string.Empty);
		QualityIngredientOutputMultiplier = BindServerConfig("Fishing", "QualityIngredientOutputMultiplier", 1f, string.Empty, advanced: false, 0f, 10f);
		RestrictQualityScalingToFish = BindServerConfig("Fishing", "RestrictQualityScalingToFish", value: true, string.Empty);
		ScaleNonStackingCraftOutputs = BindServerConfig("Fishing", "ScaleNonStackingCraftOutputs", value: true, string.Empty);
		FishingBonusesPastLevel100 = BindServerConfig("Fishing", "FishingBonusesPastLevel100", value: false, PastLevel100Description("Fishing"));
		EnableForging = BindServerConfig("Forging", "EnableForging", value: true, string.Empty);
		EnableStationBonusTier1 = BindServerConfig("Forging", "EnableStationBonusTier1", value: true, string.Empty);
		StationBonusTier1Level = BindServerConfig("Forging", "StationBonusTier1Level", 25, string.Empty, advanced: false, 0, 100);
		StationBonusTier1Stations = BindServerConfig("Forging", "StationBonusTier1Stations", "$piece_workbench,$piece_forge", string.Empty);
		StationBonusTier1Amount = BindServerConfig("Forging", "StationBonusTier1Amount", 1, string.Empty, advanced: false, 0, 10);
		EnableStationBonusTier2 = BindServerConfig("Forging", "EnableStationBonusTier2", value: true, string.Empty);
		StationBonusTier2Level = BindServerConfig("Forging", "StationBonusTier2Level", 50, string.Empty, advanced: false, 0, 100);
		StationBonusTier2Stations = BindServerConfig("Forging", "StationBonusTier2Stations", "$piece_blackforge,$piece_magetable", string.Empty);
		StationBonusTier2Amount = BindServerConfig("Forging", "StationBonusTier2Amount", 1, string.Empty, advanced: false, 0, 10);
		EnableRefinementBonus = BindServerConfig("Forging", "EnableRefinementBonus", value: true, string.Empty);
		RefinementBonusLevel = BindServerConfig("Forging", "RefinementBonusLevel", 0, string.Empty, advanced: false, 0, 100);
		RefineSuccessChanceBonus = BindServerConfig("Forging", "RefineSuccessChanceBonus", 0.2f, string.Empty, advanced: false, 0f, 1f);
		RefineBreakChanceReduction = BindServerConfig("Forging", "RefineBreakChanceReduction", 1f, string.Empty, advanced: false, 0f, 1f);
		RefineBreakRefundBonus = BindServerConfig("Forging", "RefineBreakRefundBonus", 0.35f, string.Empty, advanced: false, 0f, 1f);
		EnableRefinementDecay = BindServerConfig("Forging", "EnableRefinementDecay", value: true, string.Empty);
		RefineDecayStartLevel = BindServerConfig("Forging", "RefineDecayStartLevel", 10, string.Empty, advanced: false, 1, 200);
		RefineDecayRate = BindServerConfig("Forging", "RefineDecayRate", 0.05f, string.Empty, advanced: false, 0f, 1f);
		CapRefinedBreakRefund = BindServerConfig("Forging", "CapRefinedBreakRefund", value: true, string.Empty);
		RollRefinementsWhenAttempted = BindServerConfig("Forging", "RollRefinementsWhenAttempted", value: true, string.Empty);
		EnableMasterwork = BindServerConfig("Forging", "EnableMasterwork", value: true, string.Empty);
		MasterworkLevel = BindServerConfig("Forging", "MasterworkLevel", 75, string.Empty, advanced: false, 0, 100);
		MasterworkStatBonus = BindServerConfig("Forging", "MasterworkStatBonus", 0.1f, string.Empty, advanced: false, 0f, 2f);
		EnableLightweight = BindServerConfig("Forging", "EnableLightweight", value: true, string.Empty);
		LightweightLevel = BindServerConfig("Forging", "LightweightLevel", 90, string.Empty, advanced: false, 0, 100);
		LightweightWeightReduction = BindServerConfig("Forging", "LightweightWeightReduction", 0.9f, string.Empty, advanced: false, 0f, 1f);
		LightweightMovementPenaltyReduction = BindServerConfig("Forging", "LightweightMovementPenaltyReduction", 0.5f, string.Empty, advanced: false, 0f, 1f);
		LightweightNoPenaltyStatBonus = BindServerConfig("Forging", "LightweightNoPenaltyStatBonus", 0.05f, string.Empty, advanced: false, 0f, 2f);
		ForgingStationXPWeights = BindServerConfig("Forging", "ForgingStationXPWeights", "$piece_workbench:1,$piece_forge:1.5,$piece_blackforge:2,$piece_magetable:2", string.Empty);
		ForgingStationCraftXP = BindServerConfig("Forging", "ForgingStationCraftXP", 0.5f, string.Empty, advanced: false, 0f, 20f);
		ForgingEquipmentCraftXP = BindServerConfig("Forging", "ForgingEquipmentCraftXP", 1f, string.Empty, advanced: false, 0f, 20f);
		ForgingUpgradeXP = BindServerConfig("Forging", "ForgingUpgradeXP", 1f, string.Empty, advanced: false, 0f, 20f);
		ForgingRefineAttemptXP = BindServerConfig("Forging", "ForgingRefineAttemptXP", 2f, string.Empty, advanced: false, 0f, 20f);
		ForgingRefineSuccessXPMultiplier = BindServerConfig("Forging", "ForgingRefineSuccessXPMultiplier", 2f, string.Empty, advanced: false, 1f, 10f);
		ForgingNoXPItems = BindServerConfig("Forging", "ForgingNoXPItems", "SwordWood,THSwordWood,AxeWood,BattleaxeWood,MaceWood,SledgeWood,SpearWood,AtgeirWood,KnifeWood,Club,AxeStone,AxeFlint,KnifeFlint,SpearFlint,Bow,PickaxeAntler,Hammer,Hoe,Torch,ShieldWood,ShieldWoodTower,ArmorRagsChest,ArmorRagsLegs,ArmorLeatherChest,ArmorLeatherLegs,HelmetLeather,CapeDeerHide,ArrowWood,ArrowFlint,ArrowFire", string.Empty);
		ForgingMetalIngredients = BindServerConfig("Forging", "ForgingMetalIngredients", "Copper,CopperOre,CopperScrap,Tin,TinOre,Bronze,BronzeScrap,BronzeNails,Iron,IronOre,IronScrap,IronNails,Chain,Silver,SilverOre,BlackMetal,BlackMetalScrap,MechanicalSpring,Flametal,FlametalOre,FlametalNew,FlametalOreNew,Gold,GoldOre,AxeHead1,AxeHead2,Mold*", string.Empty);
		ForgingNonMetalXPMultiplier = BindServerConfig("Forging", "ForgingNonMetalXPMultiplier", 0.5f, string.Empty, advanced: false, 0f, 1f);
		ForgingBonusesPastLevel100 = BindServerConfig("Forging", "ForgingBonusesPastLevel100", value: false, PastLevel100Description("Forging", "Can keep forging's protection against breaking ahead of the refinement decay for many levels."));
		EnableGathering = BindServerConfig("Farming", "EnableGathering", value: true, string.Empty);
		EnableGatheringAOE = BindServerConfig("Farming", "EnableGatheringAOE", value: true, string.Empty);
		GatheringRangeFactor = BindServerConfig("Farming", "GatheringRangeFactor", 5f, string.Empty, advanced: false, 3f, 25f);
		ScytheHarvestRangeMultiplier = BindServerConfig("Farming", "ScytheHarvestRangeMultiplier", 3f, string.Empty, advanced: false, 0f, 10f);
		FarmingRangeRequiredLevel = BindServerConfig("Farming", "GatheringRangeRequiredLevel", 25, string.Empty, advanced: false, 0, 100);
		GatheringLuckLevels = BindServerConfig("Farming", "GatheringLuckLevels", "50,70,90", string.Empty);
		GatheringDisallowedItems = BindServerConfig("Farming", "GatheringDisallowedItems", Gathering.GetDefaultUnallowedPickablesString(), string.Empty);
		GatheringAllowedItems = BindServerConfig("Farming", "GatheringAllowedItems", "", string.Empty);
		EnableFarmingBiomeUnrestricted = BindServerConfig("Farming", "EnableFarmingBiomeUnrestricted", value: true, string.Empty);
		FarmingBiomeUnrestrictedLevel = BindServerConfig("Farming", "FarmingBiomeUnrestrictedLevel", 50, string.Empty, advanced: false, 0, 100);
		EnableFarmingGrowthTimeDisplay = BindClientConfig("Farming", "EnableFarmingGrowthTimeDisplay", value: true, string.Empty);
		FarmingGrowthTimeDisplayLevel = BindServerConfig("Farming", "FarmingGrowthTimeDisplayLevel", 12, string.Empty, advanced: false, 0, 100);
		EnableFarmingMultiPlant = BindServerConfig("Farming", "EnableFarmingMultiPlant", value: true, string.Empty);
		FarmingMultiplantRequiredLevel = BindServerConfig("Farming", "FarmingMultiplantRequiredLevel", 25, string.Empty, advanced: false, 0, 100);
		FarmingMultiplantMaxPlantedAtOnce = BindServerConfig("Farming", "FarmingMultiplantMaxPlantedAtOnce", 12, string.Empty);
		FarmingMultiplantCountIncrement = BindServerConfig("Farming", "FarmingMultiplantCountIncrement", 2, string.Empty, advanced: false, 1, 12);
		FarmingMultiplantColumnCount = BindServerConfig("Farming", "FarmingMultiplantColumnCount", 4, string.Empty, advanced: true, 1, 12);
		FarmingMultiPlantSnapToExisting = BindServerConfig("Farming", "FarmingMultiPlantSnapToExisting", value: true, string.Empty);
		FarmingMultiPlantDistanceBufferModifier = BindServerConfig("Farming", "FarmingMultiPlantDistanceBufferModifier", 1.1f, string.Empty);
		FarmingMultiPlantBufferSpace = BindServerConfig("Farming", "FarmingMultiPlantBufferSpace", 0.2f, string.Empty, advanced: true, 0f, 5f);
		PlantingCostStaminaReduction = BindServerConfig("Farming", "PlantingCostStaminaReduction", 1f, string.Empty, advanced: true, 0.5f, 1f);
		PlantingSnapDistance = BindServerConfig("Farming", "PlantingSnapDistance", 1f, string.Empty, advanced: true, 0f, 10f);
		PlantingAOEHarvestResetSafety = BindServerConfig("Farming", "PlantingAOEHarvestResetSafety", 10f, string.Empty);
		FarmingSnapStyle = BindServerConfig("Farming", "FarmingSnapStyle", "Grid", string.Empty, new AcceptableValueList<string>("Grid", "Legacy"), advanced: true);
		FarmingSnapPreferCardinal = BindServerConfig("Farming", "FarmingSnapPreferCardinal", value: true, string.Empty, null, advanced: true);
		EnableSnappingToOtherPlants = BindServerConfig("Farming", "EnableSnappingToOtherPlants", value: true, string.Empty);
		FarmingMultiPlantPersistOrientation = BindServerConfig("Farming", "FarmingMultiPlantPersistOrientation", value: true, string.Empty);
		FarmingMultiPlantRandomRotation = BindServerConfig("Farming", "FarmingMultiPlantRandomRotation", value: true, string.Empty);
		FarmingMultiPlantCenterRows = BindServerConfig("Farming", "FarmingMultiPlantCenterRows", value: true, string.Empty);
		FarmingMultiPlantCenterColumns = BindServerConfig("Farming", "FarmingMultiPlantCenterColumns", value: true, string.Empty);
		FarmingBonusesPastLevel100 = BindServerConfig("Farming", "FarmingBonusesPastLevel100", value: false, PastLevel100Description("Farming", "Can make multiplant grids larger than FarmingMultiplantMaxPlantedAtOnce."));
		EnableHauling = BindServerConfig("Hauling", "EnableHauling", value: true, string.Empty);
		EnableCarryWeightBonus = BindServerConfig("Hauling", "EnableCarryWeightBonus", value: true, string.Empty);
		HaulingMaxWeightBonus = BindServerConfig("Hauling", "HaulingMaxWeightBonus", 50f, string.Empty, advanced: false, 0f, 300f);
		EnableHaulingCartMassReduction = BindServerConfig("Hauling", "EnableHaulingCartMassReduction", value: true, string.Empty);
		HaulingCartMassReduction = BindServerConfig("Hauling", "HaulingCartMassReduction", 0.8f, string.Empty, advanced: false, 0.01f, 1f);
		HaulingXPRate = BindServerConfig("Hauling", "HaulingXPRate", 0.2f, string.Empty, advanced: false, 0.01f, 10f);
		HaulingXPCheckInterval = BindServerConfig("Hauling", "HaulingXPCheckInterval", 3, string.Empty, advanced: false, 1, 60);
		HaulingXPCheckInterval.SettingChanged += HaulingXPTracker.OnIntervalChanged;
		HaulingXPMinDistance = BindServerConfig("Hauling", "HaulingXPMinDistance", 1f, string.Empty, advanced: false, 0f, 50f);
		EnableHaulingCarryWeightXP = BindServerConfig("Hauling", "EnableHaulingCarryWeightXP", value: true, string.Empty);
		HaulingCarryWeightXPMinWeight = BindServerConfig("Hauling", "HaulingCarryWeightXPMinWeight", 275f, string.Empty, advanced: false, 0f, 2000f);
		HaulingCarryWeightXPRate = BindServerConfig("Hauling", "HaulingCarryWeightXPRate", 3f, string.Empty, advanced: false, 0.01f, 10f);
		HaulingMaxLoadRatio = BindServerConfig("Hauling", "HaulingMaxLoadRatio", 1.5f, string.Empty, advanced: true, 1f, 5f);
		HaulingBonusesPastLevel100 = BindServerConfig("Hauling", "HaulingBonusesPastLevel100", value: false, PastLevel100Description("Hauling"));
		EnableJump = BindServerConfig("Jump", "EnableJump", value: true, string.Empty);
		JumpHeightFactor = BindServerConfig("Jump", "JumpHeightFactor", 125f, string.Empty, advanced: false, 50f, 300f);
		JumpHeightRequiredLevel = BindServerConfig("Jump", "JumpHeightRequiredLevel", 10f, string.Empty, advanced: false, 0f, 100f);
		EnableFallDamageReduction = BindServerConfig("Jump", "EnableFallDamageReduction", value: true, string.Empty);
		FallDamageReductionFactor = BindServerConfig("Jump", "FallDamageReductionFactor", 0.5f, string.Empty, advanced: false, 0f, 1f);
		FallDamageReductionRequiredLevel = BindServerConfig("Jump", "FallDamageReductionRequiredLevel", 15f, string.Empty, advanced: false, 0f, 100f);
		EnableFallDamageHeightBonus = BindServerConfig("Jump", "EnableFallDamageHeightBonus", value: true, string.Empty);
		FallDamageHeightRequiredLevel = BindServerConfig("Jump", "FallDamageHeightRequiredLevel", 25f, string.Empty, advanced: false, 0f, 100f);
		FallDamageHeightBonus = BindServerConfig("Jump", "FallDamageHeightBonus", 3f, string.Empty, advanced: false, 0f, 50f);
		JumpBonusesPastLevel100 = BindServerConfig("Jump", "JumpBonusesPastLevel100", value: false, PastLevel100Description("Jump"));
		EnableMining = BindServerConfig("Mining", "EnableMining", value: true, string.Empty);
		MiningDmgMod = BindServerConfig("Mining", "MiningDmgMod", 1.2f, string.Empty);
		EnableMiningCritHit = BindServerConfig("Mining", "EnableMiningCritHit", value: true, string.Empty);
		RequiredLevelForMiningCrit = BindServerConfig("Mining", "RequiredLevelForMiningCrit", 25, string.Empty, advanced: false, 0, 100);
		ChanceForMiningCritHit = BindServerConfig("Mining", "ChanceForMiningCritHit", 0.1f, string.Empty, advanced: false, 0f, 1f);
		CriticalHitDmgMult = BindServerConfig("Mining", "CriticalHitDmgMult", 3f, string.Empty, advanced: false, 1f, 20f);
		MiningLootFactor = BindServerConfig("Mining", "MiningLootFactor", 2f, string.Empty, advanced: false, 1f, 10f);
		EnableMiningAOE = BindServerConfig("Mining", "EnableMiningAOE", value: true, string.Empty);
		ChanceForAOEOnHit = BindServerConfig("Mining", "ChanceForAOEOnHit", 0.3f, string.Empty, advanced: false, 0f, 1f);
		ChanceForAOEOnHitScalesWithSkill = BindServerConfig("Mining", "ChanceForAOEOnHitScalesWithSkill", value: true, string.Empty);
		MiningAOERange = BindServerConfig("Mining", "MiningAOERange", 2f, string.Empty, advanced: false, 0.5f, 10f);
		MiningAOELevel = BindServerConfig("Mining", "MiningAOELevel", 50f, string.Empty, advanced: false, 0f, 100f);
		EnableMiningRockBreaker = BindServerConfig("Mining", "EnableMiningRockBreaker", value: true, string.Empty);
		ProtectLeviathansWhenMined = BindServerConfig("Mining", "ProtectLeviathansWhenMined", value: true, string.Empty);
		RockBreakerMaxChance = BindServerConfig("Mining", "RockBreakerMaxChance", 0.05f, string.Empty, advanced: false, 0f, 1f);
		RockBreakerRequiredLevel = BindServerConfig("Mining", "RockBreakerRequiredLevel", 75, string.Empty, advanced: false, 0, 100);
		RockBreakerDamage = BindServerConfig("Mining", "RockBreakerDamage", 300f, string.Empty, advanced: false, 0f, 10000f);
		MinehitsPerInterval = BindServerConfig("Mining", "MinehitsPerInterval", 2, string.Empty, advanced: true, 1, 100);
		SkillLevelBonusEnabledForMiningDropChance = BindServerConfig("Mining", "SkillLevelBonusEnabledForMiningDropChance", value: false, string.Empty);
		SkipNonRockDropIncreases = BindServerConfig("Mining", "SkipNonRockDropIncreases", value: true, string.Empty);
		SkipNonRockDropPrefabs = BindServerConfig("Mining", "SkipNonRockDropPrefabs", "LeatherScraps,WitheredBone", string.Empty);
		ReducedChanceDropsForLowAmountDrops = BindServerConfig("Mining", "ReducedChanceDropsForLowAmountDrops", value: false, string.Empty);
		FractionalDropsAsChance = BindServerConfig("Mining", "FractionalDropsAsChance", value: true, string.Empty);
		DistanceMiningDropMultiplierChecks = BindServerConfig("Mining", "DistanceMiningDropMultiplierChecks", 20f, string.Empty, advanced: true, 10f, 100f);
		RockbreakerSafetyResetTimeout = BindServerConfig("Mining", "RockbreakerSafetyResetTimeout", 30f, string.Empty, advanced: true, 10f, 120f);
		MiningBonusesPastLevel100 = BindServerConfig("Mining", "MiningBonusesPastLevel100", value: false, PastLevel100Description("Pickaxes"));
		EnableRide = BindServerConfig("Ride", "EnableRide", value: true, string.Empty);
		RideBonusesPastLevel100 = BindServerConfig("Ride", "RideBonusesPastLevel100", value: false, PastLevel100Description("Ride"));
		EnableRun = BindServerConfig("Run", "EnableRun", value: true, string.Empty);
		RunSpeedFactor = BindServerConfig("Run", "RunSpeedFactor", 0.005f, string.Empty, advanced: false, 0.001f, 0.06f);
		RunBonusesPastLevel100 = BindServerConfig("Run", "RunBonusesPastLevel100", value: false, PastLevel100Description("Run"));
		EnableStealth = BindServerConfig("Sneak", "EnableStealth", value: true, string.Empty);
		SneakSpeedFactor = BindServerConfig("Sneak", "SneakSpeedFactor", 0.03f, string.Empty, advanced: false, 0.001f, 0.06f);
		SneakNoiseReductionLevel = BindServerConfig("Sneak", "SneakNoiseReductionLevel", 50f, string.Empty, advanced: false, 0f, 100f);
		SneakNoiseReductionFactor = BindServerConfig("Sneak", "SneakNoiseReductionFactor", 0.5f, string.Empty, advanced: false, 0.1f, 1f);
		EnableSneakBonusDamage = BindServerConfig("Sneak", "EnableSneakBonusDamage", value: true, string.Empty);
		SneakBackstabBonusLevel = BindServerConfig("Sneak", "SneakBackstabBonusLevel", 25, string.Empty, advanced: false, 0, 100);
		SneakBackstabBonusFactor = BindServerConfig("Sneak", "SneakBackstabBonusFactor", 2f, string.Empty, advanced: false, 0.1f, 10f);
		SneakBonusesPastLevel100 = BindServerConfig("Sneak", "SneakBonusesPastLevel100", value: false, PastLevel100Description("Sneak"));
		EnableSwimming = BindServerConfig("Swimming", "EnableSwimming", value: true, string.Empty);
		EnableSwimStaminaCostReduction = BindServerConfig("Swimming", "EnableSwimStaminaCostReduction", value: true, string.Empty);
		SwimSpeedRequiredLevel = BindServerConfig("Swimming", "SwimSpeedRequiredLevel", 25, string.Empty, advanced: false, 0, 100);
		SwimmingSpeedFactor = BindServerConfig("Swimming", "SwimmingSpeedFactor", 3f, string.Empty, advanced: false, 0.1f, 10f);
		SwimStaminaReductionLevel = BindServerConfig("Swimming", "SwimStaminaReductionLevel", 50, string.Empty, advanced: false, 0, 100);
		SwimStaminaCostReductionFactor = BindServerConfig("Swimming", "SwimStaminaCostReductionFactor", 0.5f, string.Empty, advanced: false, 0.1f, 1f);
		SwimmingBonusesPastLevel100 = BindServerConfig("Swimming", "SwimmingBonusesPastLevel100", value: false, PastLevel100Description("Swim"));
		EnableVoyager = BindServerConfig("Voyager", "EnableVoyager", value: true, string.Empty);
		VoyagerSkillXPCheckFrequency = BindServerConfig("Voyager", "VoyagerSkillXPCheckFrequency", 5, string.Empty, advanced: false, 5, 200);
		VoyagerReduceCuttingStart = BindServerConfig("Voyager", "VoyagerReduceCuttingStart", 50f, string.Empty, advanced: false, 0f, 100f);
		VoyagerCuttingMinAngle = BindServerConfig("Voyager", "VoyagerCuttingMinAngle", 15f, string.Empty, advanced: false, 0f, 41f);
		VoyagerSailingSpeedFactor = BindServerConfig("Voyager", "VoyagerSailingSpeedFactor", 1.5f, string.Empty, advanced: false, 0f, 20f);
		VoyagerIncreaseExplorationRadius = BindServerConfig("Voyager", "VoyagerIncreaseExplorationRadius", 3f, string.Empty, advanced: false, 0f, 20f);
		VoyagerPaddleSpeedBonus = BindServerConfig("Voyager", "VoyagerPaddleSpeedBonus", 2f, string.Empty, advanced: false, 0.01f, 5f);
		VoyagerPaddleSpeedBonusLevel = BindServerConfig("Voyager", "VoyagerPaddleSpeedBonusLevel", 25f, string.Empty, advanced: false, 0f, 100f);
		EnableFriendsRowSpeedBonus = BindServerConfig("Voyager", "EnableFriendsRowSpeedBonus", value: true, string.Empty);
		MaxFriendsRowSpeedBonus = BindServerConfig("Voyager", "MaxFriendsRowSpeedBonus", 0.25f, string.Empty, advanced: false, 0f, 2f);
		EnableBoatDamageReduction = BindServerConfig("Voyager", "EnableBoatDamageReduction", value: true, string.Empty);
		VoyagerDamageReductionAmount = BindServerConfig("Voyager", "VoyagerDamageReductionAmount", 0.9f, string.Empty, advanced: false, 0f, 1f);
		BoatDamageReductionLevel = BindServerConfig("Voyager", "BoatDamageReductionLevel", 35, string.Empty);
		VoyagerImpactResistance = BindServerConfig("Voyager", "VoyagerImpactResistance", value: true, string.Empty);
		VoyagerImpactResistanceLevel = BindServerConfig("Voyager", "VoyagerImpactResistanceLevel", 75, string.Empty);
		VoyagerBonusesPastLevel100 = BindServerConfig("Voyager", "VoyagerBonusesPastLevel100", value: false, PastLevel100Description("Voyager"));
		EnableWoodcutting = BindServerConfig("Woodcutting", "EnableWoodcutting", value: true, string.Empty);
		WoodCuttingDmgMod = BindServerConfig("Woodcutting", "WoodCuttingDmgMod", 1.2f, string.Empty);
		WoodCuttingLootFactor = BindServerConfig("Woodcutting", "WoodCuttingLootFactor", 3f, string.Empty, advanced: false, 1f, 10f);
		WoodcuttingBonusesPastLevel100 = BindServerConfig("Woodcutting", "WoodcuttingBonusesPastLevel100", value: false, PastLevel100Description("Woodcutting"));
		EnableWeaponSkill = BindServerConfig("WeaponSkills", "EnableWeaponSkill", value: true, string.Empty);
		WeaponSkillStaminaReduction = BindServerConfig("WeaponSkills", "WeaponSkillStaminaReduction", 0.5f, string.Empty, advanced: false, 0f, 1f);
		WeaponSkillParryBonus = BindServerConfig("WeaponSkills", "WeaponSkillParryBonus", 1f, string.Empty, advanced: false, 0f, 10f);
		WeaponSkillBowDrawStaminaCostReduction = BindServerConfig("WeaponSkills", "WeaponSkillBowDrawStaminaCostReduction", 0.5f, string.Empty, advanced: false, 0f, 1f);
		WeaponSkillEquipRequiredLevel = BindServerConfig("WeaponSkills", "WeaponSkillEquipRequiredLevel", 45, string.Empty, advanced: true, 0, 100);
		WeaponSkillEquipSpeedFactor = BindServerConfig("WeaponSkills", "WeaponSkillEquipSpeedFactor", 2f, string.Empty, advanced: true, 0f, 20f);
		EnableCrossbowReloadPause = BindServerConfig("WeaponSkills", "EnableCrossbowReloadPause", value: true, string.Empty);
		CrossbowReloadPauseLevel = BindServerConfig("WeaponSkills", "CrossbowReloadPauseLevel", 50, string.Empty, advanced: false, 0, 100);
		EnableMagicReloadPause = BindServerConfig("WeaponSkills", "EnableMagicReloadPause", value: true, string.Empty);
		MagicReloadPauseLevel = BindServerConfig("WeaponSkills", "MagicReloadPauseLevel", 50, string.Empty, advanced: false, 0, 100);
		EnableCrossbowDistanceXP = BindServerConfig("WeaponSkills", "EnableCrossbowDistanceXP", value: true, string.Empty);
		CrossbowDistanceXPMaxBonus = BindServerConfig("WeaponSkills", "CrossbowDistanceXPMaxBonus", 5f, string.Empty, advanced: false, 0f, 20f);
		CrossbowDistanceXPMaxDistance = BindServerConfig("WeaponSkills", "CrossbowDistanceXPMaxDistance", 150f, string.Empty, advanced: false, 10f, 500f);
		EnableBowDistanceXP = BindServerConfig("WeaponSkills", "EnableBowDistanceXP", value: true, string.Empty);
		BowDistanceXPMaxBonus = BindServerConfig("WeaponSkills", "BowDistanceXPMaxBonus", 8f, string.Empty, advanced: false, 0f, 20f);
		BowDistanceXPMinDistance = BindServerConfig("WeaponSkills", "BowDistanceXPMinDistance", 15f, string.Empty, advanced: false, 0f, 100f);
		BowDistanceXPMaxDistance = BindServerConfig("WeaponSkills", "BowDistanceXPMaxDistance", 100f, string.Empty, advanced: false, 10f, 500f);
		BowDistanceXPCurve = BindServerConfig("WeaponSkills", "BowDistanceXPCurve", 2f, string.Empty, advanced: false, 1f, 5f);
		WeaponSkillBonusesPastLevel100 = BindServerConfig("WeaponSkills", "WeaponSkillBonusesPastLevel100", value: false, PastLevel100Description("weapon skill"));
		EnableKnowledgeSharing = BindServerConfig("SkillRates", "EnableKnowledgeSharing", value: true, string.Empty);
		AnimalTamingSkillGainRate = BindServerConfig("SkillRates", "AnimalTamingSkillGainRate", 1f, string.Empty, advanced: false, 0f, 50f);
		VoyagerSkillGainRate = BindServerConfig("SkillRates", "VoyagerSkillGainRate", 4f, string.Empty, advanced: false, 0f, 50f);
		SharedKnowledgeSkillBonusRate = BindServerConfig("SkillRates", "SharedKnowledgeSkillBonusRate", 1.5f, string.Empty, advanced: false, 0f, 10f);
		SharedKnowledgeCap = BindServerConfig("SkillRates", "SharedKnowledgeCap", 5f, string.Empty, advanced: true, 0f, 50f);
		SharedKnowledgeIgnoreList = BindServerConfig("SkillRates", "SharedKnowledgeIgnoreList", "", string.Empty);
		SharedKnowledgeIgnoreList.SettingChanged += SharedKnowledge.UnallowedSharedXPSkillTypesChanged;
		EnableExtraStamina = BindServerConfig("Extra Stamina", "EnableExtraStamina", value: false, string.Empty);
		ExtraStaminaPerSkill = BindServerConfig("Extra Stamina", "ExtraStaminaPerSkill", 10f, string.Empty, advanced: false, 0f, 100f);
		EnableExtraStaminaSkills = BindServerConfig("Extra Stamina", "EnableExtraStaminaSkills", StatGains.AllStaminaSkills, string.Empty);
		EnableExtraEitr = BindServerConfig("Extra Eitr", "EnableExtraEitr", value: false, string.Empty);
		ExtraEitrPerSkill = BindServerConfig("Extra Eitr", "ExtraEitrPerSkill", 40f, string.Empty, advanced: false, 0f, 100f);
		EnableExtraEitrSkills = BindServerConfig("Extra Eitr", "EnableExtraEitrSkills", StatGains.AllEitrSkills, string.Empty);
		PreferOtherPlantGrid = BindServerConfig("Mod Compatibility", "PreferOtherPlantGrid", value: true, string.Empty);
	}

	private static string PastLevel100Description(string skill, string warning = null)
	{
		string text = "Lets " + skill + " bonuses keep growing past their level 100 values when gear, food or other mods boost the skill beyond 100. Off stops every bonus at its level 100 value, however far the skill is boosted. Level requirements always use the boosted level.";
		if (warning != null)
		{
			return text + " " + warning;
		}
		return text;
	}

	private sealed class BreedingState
	{
		internal ZDOID Id;
		internal long Pregnancy;
		internal bool Delivered;
	}

	private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ZDO, BreedingState> Breeding = new();

	internal static void ReportBreeding(Procreation animal, bool birth)
	{
		var net = ZNet.instance;
		var view = animal.GetComponent<ZNetView>();
		if (!net || !AllInOne.Settings.Ready || !view || !view.IsValid() || !view.IsOwner()) return;
		var id = view.GetZDO().m_uid;
		if (net.IsServer()) AwardBreeding(ZNet.GetUID(), id, birth);
		else if (net.GetServerPeer() is { } peer)
		{
			var request = new ZPackage();
			request.Write(id);
			request.Write(birth);
			SkillIncreaseXP.SendPackage(peer.m_uid, request);
		}
	}

	private static bool AwardBreeding(long sender, ZDOID id, bool birth)
	{
		var animal = ZDOMan.instance?.GetZDO(id);
		if (animal == null || !animal.IsValid() || animal.GetOwner() != sender ||
			!EnableAnimalWhisper.Value || !(AnimalBreedingXP.Value > 0) ||
			!animal.GetBool(ZDOVars.s_tamed) || !ZNetScene.instance.GetPrefab(animal.GetPrefab())?.GetComponent<Procreation>()) return true;
		long stamp = animal.GetLong(ZDOVars.s_pregnant);
		var state = Breeding.GetOrCreateValue(animal);
		if (state.Id != id)
		{
			state.Id = id;
			state.Pregnancy = 0;
			state.Delivered = false;
		}
		// Ownership and the pregnancy ZDO update can arrive after the intent.
		if (birth)
		{
			if (stamp > 0)
			{
				state.Pregnancy = stamp;
				return false;
			}
			if (state.Delivered || state.Pregnancy <= 0) return true;
			state.Delivered = true;
		}
		else
		{
			if (stamp <= 0) return false;
			if (stamp <= state.Pregnancy) return true;
			state.Pregnancy = stamp;
			state.Delivered = false;
		}
		var xp = new DataObjects.XPIncreaseRequest
		{
			Location = animal.GetPosition(), Skill = AnimalWhisper.AnimalHandling,
			Amount = AnimalBreedingXP.Value, Range = AnimalBreedingXPRange.Value
		};
		SendXPRequestToInRangePlayers(xp, xp.ToPackage());
		GrantLocalPlayerXP(xp);
		return true;
	}

	private static void GrantLocalPlayerXP(DataObjects.XPIncreaseRequest xpdetails)
	{
		if (!(Player.m_localPlayer == null) && Vector3.Distance(Player.m_localPlayer.transform.position, xpdetails.Location) <= xpdetails.Range)
		{
			Player.m_localPlayer.RaiseSkill(xpdetails.Skill, xpdetails.Amount);
		}
	}

	internal static IEnumerator OnServerReceiveXPRequest(long sender, ZPackage pkg)
	{
		var net = ZNet.instance;
		if (!net || !net.IsServer() || pkg == null || pkg.Size() != 13 || net.GetPeer(sender) == null) yield break;
		var id = pkg.ReadZDOID();
		bool birth = pkg.ReadBool();
		for (int i = 0; i < 8 && net && net == ZNet.instance && net.IsServer(); i++)
		{
			if (AwardBreeding(sender, id, birth)) yield break;
			yield return new WaitForSeconds(0.25f);
		}
	}

	private static void SendXPRequestToInRangePlayers(DataObjects.XPIncreaseRequest xpdetails, ZPackage pkg)
	{
		foreach (ZNetPeer item in Util.ServerGetPeersInArea(xpdetails.Location, xpdetails.Range))
		{
			SkillIncreaseXP.SendPackage(item.m_uid, pkg);
		}
	}

	internal static IEnumerator OnClientReceiveXPGrant(long sender, ZPackage pkg)
	{
		if (pkg != null && pkg.Size() == 24 && Player.m_localPlayer && AllInOne.Settings.Ready && ZNet.instance && !ZNet.instance.IsServer() && ZNet.instance.GetServerPeer()?.m_uid == sender)
		{
			DataObjects.XPIncreaseRequest xPIncreaseRequest = DataObjects.XPIncreaseRequest.FromPackage(pkg);
			if (EnableAnimalWhisper.Value && xPIncreaseRequest.Skill == AnimalWhisper.AnimalHandling && xPIncreaseRequest.Amount == AnimalBreedingXP.Value)
				GrantLocalPlayerXP(xPIncreaseRequest);
		}
		yield break;
	}

	public static ConfigEntry<KeyboardShortcut> BindClientConfig(string category, string key, KeyboardShortcut value, string description, bool advanced = false)
	{
		return AllInOne.ExtensionSettings.Bind("ImpactfulSkills", category, key, value, null, true);
	}

	public static ConfigEntry<bool> BindClientConfig(string category, string key, bool value, string description, AcceptableValueBase acceptableValues = null, bool advanced = false)
	{
		return AllInOne.ExtensionSettings.Bind("ImpactfulSkills", category, key, value, acceptableValues, true);
	}

	public static ConfigEntry<float> BindClientConfig(string category, string key, float value, string description, bool advanced = false, float valmin = 0f, float valmax = 150f)
	{
		return AllInOne.ExtensionSettings.Bind("ImpactfulSkills", category, key, value, new AcceptableValueRange<float>(valmin, valmax), true);
	}

	public static ConfigEntry<string> BindClientConfig(string category, string key, string value, string description, AcceptableValueList<string> acceptableValues = null, bool advanced = false)
	{
		return AllInOne.ExtensionSettings.Bind("ImpactfulSkills", category, key, value, acceptableValues, true);
	}

	public static ConfigEntry<T> BindClientConfig<T>(string category, string key, T value, string description, AcceptableValueBase acceptableValues = null, bool advanced = false) where T : Enum
	{
		return AllInOne.ExtensionSettings.Bind("ImpactfulSkills", category, key, value, acceptableValues, true);
	}

	public static ConfigEntry<T> BindServerConfig<T>(string category, string key, T value, string description, AcceptableValueBase acceptableValues = null, bool advanced = false) where T : Enum
	{
		return AllInOne.ExtensionSettings.Bind("ImpactfulSkills", category, key, value, acceptableValues, false);
	}

	public static ConfigEntry<bool> BindServerConfig(string category, string key, bool value, string description, AcceptableValueBase acceptableValues = null, bool advanced = false)
	{
		return AllInOne.ExtensionSettings.Bind("ImpactfulSkills", category, key, value, acceptableValues, false);
	}

	public static ConfigEntry<int> BindServerConfig(string category, string key, int value, string description, bool advanced = false, int valmin = 0, int valmax = 150)
	{
		return AllInOne.ExtensionSettings.Bind("ImpactfulSkills", category, key, value, new AcceptableValueRange<int>(valmin, valmax), false);
	}

	public static ConfigEntry<float> BindServerConfig(string category, string key, float value, string description, bool advanced = false, float valmin = 0f, float valmax = 150f)
	{
		return AllInOne.ExtensionSettings.Bind("ImpactfulSkills", category, key, value, new AcceptableValueRange<float>(valmin, valmax), false);
	}

	public static ConfigEntry<string> BindServerConfig(string category, string key, string value, string description, AcceptableValueList<string> acceptableValues = null, bool advanced = false)
	{
		return AllInOne.ExtensionSettings.Bind("ImpactfulSkills", category, key, value, acceptableValues, false);
	}
}
