using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Warrior_Glory;

internal static class ContentDisableSystem
{
	internal static void RegisterGroups(Func<string, string, Warrior_GloryPlugin.Toggle, string, ConfigEntry<Warrior_GloryPlugin.Toggle>> bind)
	{
		ConfigEntry<Warrior_GloryPlugin.Toggle> CrusaderSet = bind("Content - Armor", "Enable Crusader Set", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => CrusaderSet.Value == Warrior_GloryPlugin.Toggle.On, new string[6] { "ArmorCrusaderChest_DO", "ArmorCrusaderLegs_DO", "ArmorCrusaderHelmet_DO", "ArmorCrusaderCape_DO", "ArmorCrusaderBelt_DO", "ArmorCrusaderTrinket_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> ShogunSet = bind("Content - Armor", "Enable Shogun Set", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => ShogunSet.Value == Warrior_GloryPlugin.Toggle.On, new string[4] { "ArmorShogunChest_DO", "ArmorShogunLegs_DO", "ArmorShogunHelmet_DO", "ArmorShogunCape_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> WukongSet = bind("Content - Armor", "Enable Wukong Set", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => WukongSet.Value == Warrior_GloryPlugin.Toggle.On, new string[4] { "ArmorWukongChest_DO", "ArmorWukongLegs_DO", "ArmorWukongHelmet_DO", "ArmorWukongCape_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> EmirSet = bind("Content - Armor", "Enable Emir Set", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => EmirSet.Value == Warrior_GloryPlugin.Toggle.On, new string[4] { "ArmorEmirChest_DO", "ArmorEmirLegs_DO", "ArmorEmirHelmet_DO", "ArmorEmirCape_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> OniSet = bind("Content - Armor", "Enable Oni Set", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => OniSet.Value == Warrior_GloryPlugin.Toggle.On, new string[3] { "ArmorOniChest_DO", "ArmorOniLegs_DO", "ArmorOniHelmet_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> CaptainSet = bind("Content - Armor", "Enable Captain Set", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => CaptainSet.Value == Warrior_GloryPlugin.Toggle.On, new string[5] { "ArmorCaptainChest_DO", "ArmorCaptainLegs_DO", "ArmorCaptainHelmet_DO", "ArmorCaptainCape_DO", "ArmorCaptainBelt_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> SilentThornSet = bind("Content - Armor", "Enable Silent Thorn Set", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => SilentThornSet.Value == Warrior_GloryPlugin.Toggle.On, new string[3] { "ArmorSilentThornChest_DO", "ArmorSilentThornLegs_DO", "ArmorSilentThornHelmet_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> BogCultistSet = bind("Content - Armor", "Enable Bog Cultist Set", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => BogCultistSet.Value == Warrior_GloryPlugin.Toggle.On, new string[5] { "ArmorBogCultistChest_DO", "ArmorBogCultistLegs_DO", "ArmorBogCultistHelmet_DO", "ArmorBogCultistCape_DO", "ArmorBogCultistBelt_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> SnowTalonSet = bind("Content - Armor", "Enable Snow Talon Set", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => SnowTalonSet.Value == Warrior_GloryPlugin.Toggle.On, new string[4] { "ArmorSnowTalonChest_DO", "ArmorSnowTalonLegs_DO", "ArmorSnowTalonHelmet_DO", "ArmorSnowTalonCape_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> NocturneBladeSet = bind("Content - Armor", "Enable Nocturne Blade Set", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => NocturneBladeSet.Value == Warrior_GloryPlugin.Toggle.On, new string[4] { "ArmorNocturneBladeChest_DO", "ArmorNocturneBladeLegs_DO", "ArmorNocturneBladeHelmet_DO", "ArmorNocturneBladeCape_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> Spears = bind("Content - Weapons", "Enable Spears", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => Spears.Value == Warrior_GloryPlugin.Toggle.On, new string[6] { "SpearStone_DO", "SpearBronze_DO", "SpearSilver_DO", "SpearBlackmetal_DO", "SpearMist_DO", "SpearFlametal_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> Chakrams = bind("Content - Weapons", "Enable Chakrams", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => Chakrams.Value == Warrior_GloryPlugin.Toggle.On, new string[4] { "ChakramBronze_DO", "ChakramIron_DO", "ChakramBlackmetal_DO", "ChakramFlametal_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> Katanas = bind("Content - Weapons", "Enable Katanas", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => Katanas.Value == Warrior_GloryPlugin.Toggle.On, new string[5] { "KatanaHeavyBronze_DO", "KatanaHeavySilver_DO", "KatanaHeavyBlackmetal_DO", "KatanaHeavyFlametal_DO", "KatanaHeavyPetal_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> Greatclubs = bind("Content - Weapons", "Enable Greatclubs", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => Greatclubs.Value == Warrior_GloryPlugin.Toggle.On, new string[5] { "ClubHeavyBoneDO", "ClubHeavyIronDO", "ClubHeavySilverDO", "ClubHeavyWukongDO", "ClubHeavyFlametalDO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> Scythes = bind("Content - Weapons", "Enable Scythes", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => Scythes.Value == Warrior_GloryPlugin.Toggle.On, new string[4] { "ScytheHeavyBronze_DO", "ScytheHeavyIron_DO", "ScytheHeavyBlackmetal_DO", "ScytheHeavyFlametal_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> TwinDaggers = bind("Content - Weapons", "Enable Twin Daggers", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => TwinDaggers.Value == Warrior_GloryPlugin.Toggle.On, new string[5] { "DaggerDualBone_DO", "DaggerDualBronze_DO", "DaggerDualIron_DO", "DaggerDualBlackmetal_DO", "DaggerDualFlametal_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> Claws = bind("Content - Weapons", "Enable Claws", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => Claws.Value == Warrior_GloryPlugin.Toggle.On, new string[5] { "ClawDualBoneDO", "ClawDualIronDO", "ClawDualSilverDO", "ClawDualBlackmetalDO", "ClawDualFlametalDO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> ThrowingWeapons = bind("Content - Weapons", "Enable Throwing Weapons", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => ThrowingWeapons.Value == Warrior_GloryPlugin.Toggle.On, new string[6] { "OffhandThrowingKnifeFlint_DO", "OffhandThrowingKnifeBronze_DO", "OffhandThrowingKnifeSilver_DO", "OffhandThrowingShurikenIron_DO", "OffhandThrowingShurikenBlackmetal_DO", "OffhandThrowingShurikenFlametal_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> CraftingMaterials = bind("Content - Items", "Enable Crafting Materials", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => CraftingMaterials.Value == Warrior_GloryPlugin.Toggle.On, new string[5] { "FittingsBronze_DO", "FittingsIron_DO", "FittingsSilver_DO", "FittingsBlackmetal_DO", "FittingsFlametal_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> WarriorForge = bind("Content - Building", "Enable Warrior Forge", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => WarriorForge.Value == Warrior_GloryPlugin.Toggle.On, null, new string[1] { "WarriorForge_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> WarriorForgeExtensions = bind("Content - Building", "Enable Warrior Forge Extensions", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => WarriorForgeExtensions.Value == Warrior_GloryPlugin.Toggle.On, null, new string[3] { "WarriorForgeExt1_DO", "WarriorForgeExt2_DO", "WarriorForgeExt3_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> Javelins = bind("Content - Weapons", "Enable Javelins", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => Javelins.Value == Warrior_GloryPlugin.Toggle.On, new string[6] { "OffhandThrowingJavelinWood_DO", "OffhandThrowingJavelinIron_DO", "OffhandThrowingJavelinSilver_DO", "OffhandThrowingJavelinBlackmetal_DO", "OffhandThrowingJavelinFlametal_DO", "OffhandThrowingJavelinBloodgold_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> Gladius = bind("Content - Weapons", "Enable Gladius", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => Gladius.Value == Warrior_GloryPlugin.Toggle.On, new string[7] { "GladiusBronze_DO", "GladiusIron_DO", "GladiusSilver_DO", "GladiusBlackmetal_DO", "GladiusMist_DO", "GladiusFlametal_DO", "GladiusBloodgold_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> LegionarySet = bind("Content - Armor", "Enable Legionary Set", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => LegionarySet.Value == Warrior_GloryPlugin.Toggle.On, new string[4] { "ArmorLegionaryChest_DO", "ArmorLegionaryLegs_DO", "ArmorLegionaryHelmet_DO", "ArmorLegionaryBelt_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> BlackJuggernautSet = bind("Content - Armor", "Enable Black Juggernaut Set", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => BlackJuggernautSet.Value == Warrior_GloryPlugin.Toggle.On, new string[4] { "ArmorBlackJuggernautChest_DO", "ArmorBlackJuggernautLegs_DO", "ArmorBlackJuggernautHelmet_DO", "ArmorBlackJuggernautCape_DO" });
		ConfigEntry<Warrior_GloryPlugin.Toggle> CharredWarlordSet = bind("Content - Armor", "Enable Charred Warlord Set", Warrior_GloryPlugin.Toggle.On, "Controls crafting availability for this content group.");
		ValheimCommon.ContentRules.Register(Warrior_GloryPlugin.ConfigSync, () => CharredWarlordSet.Value == Warrior_GloryPlugin.Toggle.On, new string[4] { "ArmorCharredWarlordChest_DO", "ArmorCharredWarlordLegs_DO", "ArmorCharredWarlordHelmet_DO", "ArmorCharredWarlordCape_DO" });
	}

}
