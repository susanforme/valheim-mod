using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Hunter_Legacy;

internal static class ContentDisableSystem
{
	internal static void RegisterGroups(Func<string, string, Hunter_LegacyPlugin.Toggle, string, ConfigEntry<Hunter_LegacyPlugin.Toggle>> bind)
	{
		ConfigEntry<Hunter_LegacyPlugin.Toggle> ForestSentinelSet = bind("Content - Armor", "Enable Forest Sentinel Set", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => ForestSentinelSet.Value == Hunter_LegacyPlugin.Toggle.On, new string[6] { "ArmorForestSentinelChest_DO", "ArmorForestSentinelLegs_DO", "ArmorForestSentinelHelmet_DO", "ArmorForestSentinelCape_DO", "ArmorForestSentinelBelt_DO", "ArmorForestSentinelQuiver_DO" });
		ConfigEntry<Hunter_LegacyPlugin.Toggle> FrostpeakHarrierSet = bind("Content - Armor", "Enable Frostpeak Harrier Set", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => FrostpeakHarrierSet.Value == Hunter_LegacyPlugin.Toggle.On, new string[5] { "ArmorFrostpeakHarrierChest_DO", "ArmorFrostpeakHarrierLegs_DO", "ArmorFrostpeakHarrierHelmet_DO", "ArmorFrostpeakHarrierQuiver_DO", "ArmorFrostpeakHarrierTrinket_DO" });
		ConfigEntry<Hunter_LegacyPlugin.Toggle> GoldenStriderSet = bind("Content - Armor", "Enable Golden Strider Set", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => GoldenStriderSet.Value == Hunter_LegacyPlugin.Toggle.On, new string[4] { "ArmorGoldenStriderChest_DO", "ArmorGoldenStriderLegs_DO", "ArmorGoldenStriderHelmet_DO", "ArmorGoldenStriderQuiver_DO" });
		ConfigEntry<Hunter_LegacyPlugin.Toggle> SapphireFalconSet = bind("Content - Armor", "Enable Sapphire Falcon Set", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => SapphireFalconSet.Value == Hunter_LegacyPlugin.Toggle.On, new string[5] { "ArmorSapphireFalconChest_DO", "ArmorSapphireFalconLegs_DO", "ArmorSapphireFalconHelmet_DO", "ArmorSapphireFalconQuiver_DO", "ArmorSapphireFalconUtility_DO" });
		ConfigEntry<Hunter_LegacyPlugin.Toggle> NocturneArrowSet = bind("Content - Armor", "Enable Nocturne Arrow Set", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => NocturneArrowSet.Value == Hunter_LegacyPlugin.Toggle.On, new string[5] { "ArmorNocturneArrowChest_DO", "ArmorNocturneArrowLegs_DO", "ArmorNocturneArrowHelmet_DO", "ArmorNocturneArrowCape_DO", "ArmorNocturneArrowQuiver_DO" });
		ConfigEntry<Hunter_LegacyPlugin.Toggle> AshenExileSet = bind("Content - Armor", "Enable Ashen Exile Set", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => AshenExileSet.Value == Hunter_LegacyPlugin.Toggle.On, new string[5] { "ArmorAshenExileChest_DO", "ArmorAshenExileLegs_DO", "ArmorAshenExileHelmet_DO", "ArmorAshenExileQuiver_DO", "ArmorAshenExileTrinket_DO" });
		ConfigEntry<Hunter_LegacyPlugin.Toggle> GraveMercenarySet = bind("Content - Armor", "Enable Grave Mercenary Set", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => GraveMercenarySet.Value == Hunter_LegacyPlugin.Toggle.On, new string[5] { "ArmorGraveMercenaryChest_DO", "ArmorGraveMercenaryLegs_DO", "ArmorGraveMercenaryHelmet_DO", "ArmorGraveMercenaryBag_DO", "ArmorGraveMercenaryQuiver_DO" });
		ConfigEntry<Hunter_LegacyPlugin.Toggle> DreadRenegadeSet = bind("Content - Armor", "Enable Dread Renegade Set", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => DreadRenegadeSet.Value == Hunter_LegacyPlugin.Toggle.On, new string[4] { "ArmorDreadRenegadeChest_DO", "ArmorDreadRenegadeLegs_DO", "ArmorDreadRenegadeHelmet_DO", "ArmorDreadRenegadeQuiver_DO" });
		ConfigEntry<Hunter_LegacyPlugin.Toggle> DemonHunterSet = bind("Content - Armor", "Enable Demon Hunter Set", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => DemonHunterSet.Value == Hunter_LegacyPlugin.Toggle.On, new string[5] { "ArmorDemonHunterChest_DO", "ArmorDemonHunterLegs_DO", "ArmorDemonHunterHelmet_DO", "ArmorDemonHunterQuiver_DO", "ArmorDemonHunterTrinket_DO" });
		ConfigEntry<Hunter_LegacyPlugin.Toggle> Slingshots = bind("Content - Weapons", "Enable Slingshots", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => Slingshots.Value == Hunter_LegacyPlugin.Toggle.On, new[]
		{
			"SlingshotWood_DO", "SlingshotCorewood_DO", "SlingshotElderbark_DO", "SlingshotBlackmetal_DO", "SlingshotFlametal_DO",
			"SlingshotMeadows_DO", "SlingshotBlackforest_DO", "SlingshotSwamp_DO", "SlingshotPlains_DO", "SlingshotAshlands_DO",
			"PelletStone_DO", "PelletObsidian_DO", "PelletMarble_DO", "PelletGrausten_DO"
		});
		ConfigEntry<Hunter_LegacyPlugin.Toggle> EvoBows = bind("Content - Weapons", "Enable EVO Bows", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => EvoBows.Value == Hunter_LegacyPlugin.Toggle.On, new string[9] { "BowEvoCoreAshlandsBlood_DO", "BowEvoCoreAshlandsNature_DO", "BowEvoCoreAshlandsLightning_DO", "BowEvoCoreMistlands_DO", "BowEvoCorePlains_DO", "BowEvoCoreMountain_DO", "BowEvoCoreSwamp_DO", "BowEvoCoreBlackforest_DO", "EternalBowstring_DO" });
		ConfigEntry<Hunter_LegacyPlugin.Toggle> EvoCrossbows = bind("Content - Weapons", "Enable EVO Crossbows", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => EvoCrossbows.Value == Hunter_LegacyPlugin.Toggle.On, new string[16]
		{
			"CrossbowEvoCoreAshlandsBlood_DO", "CrossbowEvoCoreAshlandsNature_DO", "CrossbowEvoCoreAshlandsLightning_DO", "CrossbowEvoCoreMistlands_DO", "CrossbowEvoCorePlains_DO", "CrossbowEvoCoreMountain_DO", "CrossbowEvoCoreSwamp_DO", "CrossbowEvoCoreBlackforest_DO", "CrossbowEvoRenegadeAshlandsSpirit_DO", "CrossbowEvoRenegadeAshlandsFrost_DO",
			"CrossbowEvoRenegadeMistlands_DO", "CrossbowEvoRenegadePlains_DO", "CrossbowEvoRenegadeMountain_DO", "CrossbowEvoRenegadeSwamp_DO", "CrossbowEvoRenegadeBlackforest_DO", "DrawLever_DO"
		});
		ConfigEntry<Hunter_LegacyPlugin.Toggle> LightBows = bind("Content - Weapons", "Enable Light Bows", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => LightBows.Value == Hunter_LegacyPlugin.Toggle.On, new string[3] { "BowForestSentinel_DO", "BowFrostpeakHarrier_DO", "BowNocturneArrow_DO" });
		ConfigEntry<Hunter_LegacyPlugin.Toggle> HeavyBows = bind("Content - Weapons", "Enable Heavy Bows", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => HeavyBows.Value == Hunter_LegacyPlugin.Toggle.On, new string[3] { "BowGoldenStrider_DO", "BowSapphireFalcon_DO", "BowAshenExile_DO" });
		ConfigEntry<Hunter_LegacyPlugin.Toggle> StandaloneCrossbows = bind("Content - Weapons", "Enable Standalone Crossbows", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => StandaloneCrossbows.Value == Hunter_LegacyPlugin.Toggle.On, new string[1] { "CrossbowDemonHunter_DO" });
		ConfigEntry<Hunter_LegacyPlugin.Toggle> WristCrossbows = bind("Content - Weapons", "Enable Wrist Crossbows", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => WristCrossbows.Value == Hunter_LegacyPlugin.Toggle.On, new[]
		{
			"OffhandCrossbowBronze_DO", "OffhandCrossbowSilver_DO", "OffhandCrossbowRepeating_DO", "OffhandCrossbowDualshot_DO",
			"OffhandCrossbowBlackforest_DO", "OffhandCrossbowMountain_DO", "OffhandCrossbowMistlands_DO", "OffhandCrossbowAshlands_DO"
		});
		ConfigEntry<Hunter_LegacyPlugin.Toggle> CustomAmmunition = bind("Content - Weapons", "Enable Custom Ammunition", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => CustomAmmunition.Value == Hunter_LegacyPlugin.Toggle.On, new string[11]
		{
			"BoltFlint_DO", "BoltStone_DO", "BoltObsidian_DO", "BoltCrystal_DO", "BoltMarble_DO", "BoltGrausten_DO", "BoltSyringePoison_DO", "ArrowStone_DO", "ArrowCrystal_DO", "ArrowMarble_DO",
			"ArrowGrausten_DO"
		});
		ConfigEntry<Hunter_LegacyPlugin.Toggle> CraftingMaterials = bind("Content - Items", "Enable Crafting Materials", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => CraftingMaterials.Value == Hunter_LegacyPlugin.Toggle.On, new string[7] { "CoarseThread_DO", "LeatherCharred_DO", "LeatherFrosted_DO", "LeatherGreased_DO", "LeatherResined_DO", "LeatherSapped_DO", "LeatherTarred_DO" });
		ConfigEntry<Hunter_LegacyPlugin.Toggle> Gemstones = bind("Content - Items", "Enable Gemstones", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => Gemstones.Value == Hunter_LegacyPlugin.Toggle.On, new string[2] { "GemstoneCelestine_DO", "GemstoneCryolite_DO" });
		ConfigEntry<Hunter_LegacyPlugin.Toggle> HunterTable = bind("Content - Building", "Enable Hunter Table", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => HunterTable.Value == Hunter_LegacyPlugin.Toggle.On, null, new string[1] { "HunterTable_DO" });
		ConfigEntry<Hunter_LegacyPlugin.Toggle> MunitionsBench = bind("Content - Building", "Enable Munitions Bench", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => MunitionsBench.Value == Hunter_LegacyPlugin.Toggle.On, null, new string[1] { "MunitionsBench_DO" });
		ConfigEntry<Hunter_LegacyPlugin.Toggle> HunterTableExtensions = bind("Content - Building", "Enable Hunter Table Extensions", Hunter_LegacyPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Hunter_LegacyPlugin.ConfigSync, () => HunterTableExtensions.Value == Hunter_LegacyPlugin.Toggle.On, null, new string[3] { "HunterTableExt1_DO", "HunterTableExt2_DO", "HunterTableExt3_DO" });
	}

}
