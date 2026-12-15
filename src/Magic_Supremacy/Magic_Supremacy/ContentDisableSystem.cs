using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Magic_Supremacy;

internal static class ContentDisableSystem
{
	[HarmonyPatch(typeof(Container), "AddDefaultItems")]
	private static class RikoContainerAddDefaultItemsPatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(0)]
		private static void Prefix(Container __instance)
		{
			FilterRikoContainerLoot(__instance);
		}
	}

	private static readonly HashSet<string> RikoContainerPrefabs = new HashSet<string>(StringComparer.Ordinal) { "EncounterCreatureRikoBlackforest_DO", "EncounterCreatureRikoSwamp_DO", "EncounterCreatureRikoMountain_DO", "EncounterCreatureRikoPlains_DO", "EncounterCreatureRikoMistlands_DO", "EncounterCreatureRikoAshlands_DO" };
	internal static void RegisterGroups(Func<string, string, Magic_SupremacyPlugin.Toggle, string, ConfigEntry<Magic_SupremacyPlugin.Toggle>> bind)
	{
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group1 = bind("Content - Armor", "Enable Totemcaller Set", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group1.Value == Magic_SupremacyPlugin.Toggle.On, new string[5] { "ArmorTotemcallerChest_DO", "ArmorTotemcallerLegs_DO", "ArmorTotemcallerHelmet_DO", "ArmorTotemcallerCape_DO", "ArmorTotemcallerUtility_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group2 = bind("Content - Armor", "Enable Mushroomcaller Set", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group2.Value == Magic_SupremacyPlugin.Toggle.On, new string[5] { "ArmorMushroomcallerChest_DO", "ArmorMushroomcallerLegs_DO", "ArmorMushroomcallerHelmet_DO", "ArmorMushroomcallerCape_DO", "ArmorMushroomcallerTome_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group3 = bind("Content - Armor", "Enable Deathcaller Set", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group3.Value == Magic_SupremacyPlugin.Toggle.On, new string[5] { "ArmorDeathcallerChest_DO", "ArmorDeathcallerLegs_DO", "ArmorDeathcallerHelmet_DO", "ArmorDeathcallerCape_DO", "ArmorDeathcallerTome_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group4 = bind("Content - Armor", "Enable Frostcaller Set", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group4.Value == Magic_SupremacyPlugin.Toggle.On, new string[5] { "ArmorFrostcallerChest_DO", "ArmorFrostcallerLegs_DO", "ArmorFrostcallerHelmet_DO", "ArmorFrostcallerCape_DO", "ArmorFrostcallerTome_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group5 = bind("Content - Armor", "Enable Firecaller Set", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group5.Value == Magic_SupremacyPlugin.Toggle.On, new string[5] { "ArmorFirecallerChest_DO", "ArmorFirecallerLegs_DO", "ArmorFirecallerHelmet_DO", "ArmorFirecallerCape_DO", "ArmorFirecallerTome_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group6 = bind("Content - Armor", "Enable Stonecaller Set", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group6.Value == Magic_SupremacyPlugin.Toggle.On, new string[5] { "ArmorStonecallerChest_DO", "ArmorStonecallerLegs_DO", "ArmorStonecallerHelmet_DO", "ArmorStonecallerCape_DO", "ArmorStonecallerTome_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group7 = bind("Content - Armor", "Enable Windcaller Set", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group7.Value == Magic_SupremacyPlugin.Toggle.On, new string[5] { "ArmorWindcallerChest_DO", "ArmorWindcallerLegs_DO", "ArmorWindcallerHelmet_DO", "ArmorWindcallerCape_DO", "ArmorWindcallerUtility_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group8 = bind("Content - Armor", "Enable Lightcaller Set", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group8.Value == Magic_SupremacyPlugin.Toggle.On, new string[5] { "ArmorLightcallerChest_DO", "ArmorLightcallerLegs_DO", "ArmorLightcallerHelmet_DO", "ArmorLightcallerCape_DO", "ArmorLightcallerTome_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group9 = bind("Content - Armor", "Enable Stormcaller Set", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group9.Value == Magic_SupremacyPlugin.Toggle.On, new string[5] { "ArmorStormcallerChest_DO", "ArmorStormcallerLegs_DO", "ArmorStormcallerHelmet_DO", "ArmorStormcallerCape_DO", "ArmorStormcallerTome_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group10 = bind("Content - Armor", "Enable Bloodcaller Set", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group10.Value == Magic_SupremacyPlugin.Toggle.On, new string[5] { "ArmorBloodcallerChest_DO", "ArmorBloodcallerLegs_DO", "ArmorBloodcallerHelmet_DO", "ArmorBloodcallerCape_DO", "ArmorBloodcallerTrinket_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group11 = bind("Content - Weapons", "Enable Mushroom Branch", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group11.Value == Magic_SupremacyPlugin.Toggle.On, new string[1] { "StaffMushroomcallerMushroom_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group12 = bind("Content - Weapons", "Enable Totemaku", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group12.Value == Magic_SupremacyPlugin.Toggle.On, new string[1] { "StaffTotemcallerTotem_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group13 = bind("Content - Weapons", "Enable Totemic Boomerang", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group13.Value == Magic_SupremacyPlugin.Toggle.On, new string[1] { "StaffTotemcallerBoomerang_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group14 = bind("Content - Weapons", "Enable Graveblight", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group14.Value == Magic_SupremacyPlugin.Toggle.On, new string[1] { "StaffDeathcallerBlaster_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group15 = bind("Content - Weapons", "Enable Frostspike", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group15.Value == Magic_SupremacyPlugin.Toggle.On, new string[1] { "StaffFrostcallerShotgun_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group16 = bind("Content - Weapons", "Enable Crystaldraw", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group16.Value == Magic_SupremacyPlugin.Toggle.On, new string[1] { "BowFrostcallerIce_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group17 = bind("Content - Weapons", "Enable Incinerator", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group17.Value == Magic_SupremacyPlugin.Toggle.On, new string[1] { "StaffFirecallerBlaster_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group18 = bind("Content - Weapons", "Enable Orbit of Embers", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group18.Value == Magic_SupremacyPlugin.Toggle.On, new string[1] { "StaffFirecallerRing_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group19 = bind("Content - Weapons", "Enable Prime Monolith", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group19.Value == Magic_SupremacyPlugin.Toggle.On, new string[1] { "StaffStonecallerBurst_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group20 = bind("Content - Weapons", "Enable Candle of Vital Light", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group20.Value == Magic_SupremacyPlugin.Toggle.On, new string[1] { "StaffLightcallerHeal_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group21 = bind("Content - Weapons", "Enable Luminaris", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group21.Value == Magic_SupremacyPlugin.Toggle.On, new string[1] { "StaffLightcallerSphere_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group22 = bind("Content - Weapons", "Enable Springbloom Parasol", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group22.Value == Magic_SupremacyPlugin.Toggle.On, new string[1] { "StaffWindcallerBuff_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group23 = bind("Content - Weapons", "Enable Thundersurge", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group23.Value == Magic_SupremacyPlugin.Toggle.On, new string[1] { "StaffStormcallerShocker_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group24 = bind("Content - Weapons", "Enable Tempest Eye", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group24.Value == Magic_SupremacyPlugin.Toggle.On, new string[1] { "StaffStormcallerSphere_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group25 = bind("Content - Weapons", "Enable Sanguine Concord", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group25.Value == Magic_SupremacyPlugin.Toggle.On, new string[1] { "StaffBloodcallerHeal_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group26 = bind("Content - Weapons", "Enable Blood Requiem", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group26.Value == Magic_SupremacyPlugin.Toggle.On, new string[1] { "StaffBloodcallerShotgun_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group27 = bind("Content - Building", "Enable Magic Weaver", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group27.Value == Magic_SupremacyPlugin.Toggle.On, null, new string[1] { "MagicWeaver_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group28 = bind("Content - Building", "Enable Essence Cauldron", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group28.Value == Magic_SupremacyPlugin.Toggle.On, null, new string[1] { "EssenceCauldron_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group29 = bind("Content - Building", "Enable Magic Weaver Extensions", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group29.Value == Magic_SupremacyPlugin.Toggle.On, null, new string[3] { "MagicWeaverExt1_DO", "MagicWeaverExt2_DO", "MagicWeaverExt3_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group30 = bind("Content - Inspiration", "Enable Inspiration Gear", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group30.Value == Magic_SupremacyPlugin.Toggle.On, new string[6] { "ArmorInspirationTrinketBlackforest_DO", "ArmorInspirationTrinketSwamp_DO", "ArmorInspirationTrinketMountain_DO", "ArmorInspirationTrinketPlains_DO", "ArmorInspirationTrinketMistlands_DO", "ArmorInspirationTrinketAshlands_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group31 = bind("Content - Consumables", "Enable Food", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		var foods = new string[8] { "FoodEitrBlackForestDessert_DO", "FoodEitrBlackForestDrink_DO", "FoodEitrSwampDessert_DO", "FoodEitrSwampDrink_DO", "FoodEitrMountainDessert_DO", "FoodEitrMountainDrink_DO", "FoodEitrPlainsDessert_DO", "FoodEitrPlainsDrink_DO" };
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group31.Value == Magic_SupremacyPlugin.Toggle.On, foods, foods);
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group32 = bind("Content - Consumables", "Enable Potions", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group32.Value == Magic_SupremacyPlugin.Toggle.On, new string[4] { "PotionEitrBlackForest_DO", "PotionEitrSwamp_DO", "PotionEitrMountain_DO", "PotionEitrPlains_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group33 = bind("Content - Consumables", "Enable Riko Cookies", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		var cookies = new string[8] { "FoodEitrBlackforestCookieRiko_DO", "FoodEitrSwampCookieRiko_DO", "FoodEitrMountainCookieRiko_DO", "FoodEitrPlainsCookieRiko_DO", "FoodEitrMistlandsCookieRiko_DO", "FoodEitrAshlandsCookieRiko_DO", "FoodEitrMoonCookieRiko_DO", "FoodEitrSunCookieRiko_DO" };
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group33.Value == Magic_SupremacyPlugin.Toggle.On, cookies, cookies);
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group34 = bind("Content - Resources", "Enable Spirits", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group34.Value == Magic_SupremacyPlugin.Toggle.On, new string[10] { "SpiritTotem_DO", "SpiritMushroom_DO", "SpiritDeath_DO", "SpiritFrost_DO", "SpiritFire_DO", "SpiritStone_DO", "SpiritWind_DO", "SpiritLight_DO", "SpiritStorm_DO", "SpiritBlood_DO" });
		ConfigEntry<Magic_SupremacyPlugin.Toggle> group35 = bind("Content - Resources", "Enable Core Items", Magic_SupremacyPlugin.Toggle.On, "Controls availability of this content group. Requires game restart.");
		ValheimCommon.ContentRules.Register(Magic_SupremacyPlugin.ConfigSync, () => group35.Value == Magic_SupremacyPlugin.Toggle.On, new string[5] { "DimEitr_DO", "DimEitrRemnant_DO", "CrystalRoseheart_DO", "PageArcane_DO", "SpoonMouse_DO" });
	}

	private static void FilterRikoContainerLoot(Container container)
	{
		if (container == null || ZNet.instance == null || !ZNet.instance.IsServer())
		{
			return;
		}
		ZNetView component = container.GetComponent<ZNetView>();
		if (component == null || !component.IsValid() || !component.IsOwner())
		{
			return;
		}
		string prefabName = Utils.GetPrefabName(component.gameObject.name);
		if (!RikoContainerPrefabs.Contains(prefabName))
		{
			return;
		}
		DropTable defaultItems = container.m_defaultItems;
		if (defaultItems?.m_drops != null)
		{
			int num = defaultItems.m_drops.RemoveAll((DropTable.DropData drop) => drop.m_item != null && ValheimCommon.ContentRules.IsItemDisabled(Utils.GetPrefabName(drop.m_item)));
			if (num > 0)
			{
				Log($"Filtered {num} disabled Riko loot entries from {prefabName}");
			}
		}
	}

	private static void Log(string message)
	{
	}
}
