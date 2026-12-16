using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Components;
using ImmersiveTrader.Models;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

public static class TreasureRegistry
{
	public static readonly IReadOnlyList<TreasureDefinition> Treasures = new List<TreasureDefinition>
	{
		new TreasureDefinition("midka_field_medicine", Tr.T("Field Medicine Crate"), "YmirRemains", 45f),
		new TreasureDefinition("midka_healing_honey", Tr.T("Healing Honey Barrel"), "BarleyWineBase", 55f),
		new TreasureDefinition("midka_bandages", Tr.T("Bandage Bundle"), "YmirRemains", 40f),
		new TreasureDefinition("midka_dried_herbs", Tr.T("Dried Berries and Herbs"), "YmirRemains", 50f),
		new TreasureDefinition("midka_medical_resin", Tr.T("Medicinal Resin Crate"), "YmirRemains", 60f),
		new TreasureDefinition("troldad_corewood", Tr.T("Core Wood Bundle"), "YmirRemains", 70f),
		new TreasureDefinition("troldad_troll_hides", Tr.T("Troll Hide Crate"), "YmirRemains", 65f),
		new TreasureDefinition("troldad_meat", Tr.T("Meat Barrel"), "BarleyWineBase", 60f),
		new TreasureDefinition("troldad_wood", Tr.T("Timber Bundle"), "YmirRemains", 80f),
		new TreasureDefinition("troldad_amber", Tr.T("Amber Crate"), "YmirRemains", 45f),
		new TreasureDefinition("grimvald_copper", Tr.T("Copper Crate"), "YmirRemains", 80f),
		new TreasureDefinition("grimvald_tin", Tr.T("Tin Crate"), "YmirRemains", 70f),
		new TreasureDefinition("grimvald_amber", Tr.T("Amber Sack"), "YmirRemains", 45f),
		new TreasureDefinition("grimvald_cores", Tr.T("Surtling Core Bundle"), "YmirRemains", 50f),
		new TreasureDefinition("grimvald_resin", Tr.T("Resin Barrel"), "BarleyWineBase", 60f),
		new TreasureDefinition("rudy_arrows", Tr.T("Arrow Bundle"), "YmirRemains", 45f),
		new TreasureDefinition("rudy_deer_hides", Tr.T("Deer Hide Crate"), "YmirRemains", 55f),
		new TreasureDefinition("rudy_honey", Tr.T("Honey Barrel"), "BarleyWineBase", 60f),
		new TreasureDefinition("rudy_corewood", Tr.T("Core Wood Bundle"), "YmirRemains", 75f),
		new TreasureDefinition("rudy_rubies", Tr.T("Ruby Crate"), "YmirRemains", 40f),
		new TreasureDefinition("mokra_thistle", Tr.T("Thistle Basket"), "YmirRemains", 45f),
		new TreasureDefinition("mokra_entrails", Tr.T("Entrails Barrel"), "BarleyWineBase", 65f),
		new TreasureDefinition("mokra_scrap_iron", Tr.T("Scrap Iron Crate"), "YmirRemains", 80f),
		new TreasureDefinition("mokra_roots", Tr.T("Root Bundle"), "YmirRemains", 60f),
		new TreasureDefinition("mokra_bloodbags", Tr.T("Bloodbag Crate"), "YmirRemains", 55f),
		new TreasureDefinition("encek_iron", Tr.T("Iron Crate"), "YmirRemains", 80f),
		new TreasureDefinition("encek_guck", Tr.T("Guck Barrel"), "BarleyWineBase", 65f),
		new TreasureDefinition("encek_chains", Tr.T("Chain Bundle"), "YmirRemains", 55f),
		new TreasureDefinition("encek_sausages", Tr.T("Sausage Barrel"), "BarleyWineBase", 60f),
		new TreasureDefinition("encek_bark", Tr.T("Ancient Bark Crate"), "YmirRemains", 75f),
		new TreasureDefinition("hrothgar_obsidian", Tr.T("Obsidian Crate"), "YmirRemains", 75f),
		new TreasureDefinition("hrothgar_silver", Tr.T("Silver Bundle"), "YmirRemains", 80f),
		new TreasureDefinition("hrothgar_wolf_meat", Tr.T("Wolf Meat Barrel"), "BarleyWineBase", 60f),
		new TreasureDefinition("hrothgar_crystal", Tr.T("Crystal Crate"), "YmirRemains", 55f),
		new TreasureDefinition("hrothgar_wolf_pelts", Tr.T("Wolf Pelt Bundle"), "YmirRemains", 50f),
		new TreasureDefinition("ylva_onions", Tr.T("Onion Crate"), "YmirRemains", 50f),
		new TreasureDefinition("ylva_onion_seeds", Tr.T("Onion Seed Bundle"), "YmirRemains", 40f),
		new TreasureDefinition("ylva_frost_mead", Tr.T("Frost Resistance Mead Barrel"), "BarleyWineBase", 55f),
		new TreasureDefinition("ylva_silver", Tr.T("Silver Crate"), "YmirRemains", 80f),
		new TreasureDefinition("ylva_crystal", Tr.T("Crystal Bundle"), "YmirRemains", 60f),
		new TreasureDefinition("bjarki_barley", Tr.T("Barley Barrel"), "BarleyWineBase", 70f),
		new TreasureDefinition("bjarki_flax", Tr.T("Flax Crate"), "YmirRemains", 65f),
		new TreasureDefinition("bjarki_cloudberries", Tr.T("Cloudberry Basket"), "YmirRemains", 50f),
		new TreasureDefinition("bjarki_blackmetal", Tr.T("Black Metal Bundle"), "YmirRemains", 80f),
		new TreasureDefinition("bjarki_coins", Tr.T("Coin Crate"), "YmirRemains", 45f),
		new TreasureDefinition("ragnar_barley", Tr.T("Barley Barrel"), "BarleyWineBase", 75f),
		new TreasureDefinition("ragnar_flour", Tr.T("Barley Flour Crate"), "YmirRemains", 60f),
		new TreasureDefinition("ragnar_flax", Tr.T("Flax Bundle"), "YmirRemains", 65f),
		new TreasureDefinition("ragnar_blackmetal", Tr.T("Black Metal Crate"), "YmirRemains", 80f),
		new TreasureDefinition("ragnar_lox_meat", Tr.T("Lox Meat Barrel"), "BarleyWineBase", 70f),
		new TreasureDefinition("cmok_puffs", Tr.T("Jotun Puff Basket"), "YmirRemains", 50f),
		new TreasureDefinition("cmok_softtissue", Tr.T("Soft Tissue Crate"), "YmirRemains", 60f),
		new TreasureDefinition("cmok_yggwood", Tr.T("Yggdrasil Wood Bundle"), "YmirRemains", 75f),
		new TreasureDefinition("cmok_marble", Tr.T("Black Marble Crate"), "YmirRemains", 80f),
		new TreasureDefinition("cmok_sap", Tr.T("Sap Container"), "BarleyWineBase", 65f),
		new TreasureDefinition("grelka_magecaps", Tr.T("Magecap Basket"), "YmirRemains", 50f),
		new TreasureDefinition("grelka_eitr", Tr.T("Refined Eitr Crate"), "YmirRemains", 55f),
		new TreasureDefinition("grelka_marble", Tr.T("Black Marble Bundle"), "YmirRemains", 80f),
		new TreasureDefinition("grelka_sap", Tr.T("Sap Barrel"), "BarleyWineBase", 70f),
		new TreasureDefinition("grelka_jelly", Tr.T("Royal Jelly Crate"), "YmirRemains", 45f),
		new TreasureDefinition("zenek_grausten", Tr.T("Grausten Crate"), "YmirRemains", 80f),
		new TreasureDefinition("zenek_ashwood", Tr.T("Ashwood Bundle"), "YmirRemains", 75f),
		new TreasureDefinition("zenek_flametal", Tr.T("Flametal Crate"), "YmirRemains", 80f),
		new TreasureDefinition("zenek_smoke", Tr.T("Smoke Bomb Bundle"), "YmirRemains", 45f),
		new TreasureDefinition("zenek_spicy_food", Tr.T("Spiced Provisions Barrel"), "BarleyWineBase", 60f),
		new TreasureDefinition("skjold_flametal", Tr.T("Flametal Crate"), "YmirRemains", 80f),
		new TreasureDefinition("skjold_ashwood", Tr.T("Ashwood Bundle"), "YmirRemains", 75f),
		new TreasureDefinition("skjold_grausten", Tr.T("Grausten Crate"), "YmirRemains", 80f),
		new TreasureDefinition("skjold_fortification", Tr.T("Fortification Supplies Bundle"), "YmirRemains", 70f),
		new TreasureDefinition("skjold_fire_medicine", Tr.T("Fire Resistance Supplies Crate"), "YmirRemains", 50f)
	};

	public static void Register()
	{
		int num = 0;
		foreach (TreasureDefinition def in Treasures)
		{
			if (PrefabManager.Instance.GetPrefab(def.BasePrefabName) == null)
			{
				Plugin.Log.LogWarning("Cargo package base prefab missing: " + def.BasePrefabName + " (" + def.Id + ")");
				continue;
			}
			CustomItem customItem = new CustomItem("ImmersiveTrader_" + def.Id, def.BasePrefabName);
			ItemDrop.ItemData.SharedData shared = customItem.ItemDrop.m_itemData.m_shared;
			Sprite sprite = CargoPresentation.IconFor(def.Id, def.DisplayName);
			if (sprite != null)
			{
				shared.m_icons = new Sprite[1] { sprite };
			}
			shared.m_name = def.DisplayName;
			TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == GetOwnerTraderId(def.Id));
			shared.m_description = Tr.F("Sealed shipment. Deliver it to another trader. Cannot pass through portals.\nOrigin: <color=yellow>{0}</color>", Tr.T(traderDefinition?.Name ?? GetOwnerTraderId(def.Id)));
			shared.m_weight = Mathf.Clamp(15f + (def.Weight - 40f) * 0.5f, 15f, 35f);
			shared.m_teleportable = false;
			shared.m_maxStackSize = 1;
			shared.m_consumeStatusEffect = null;
			shared.m_equipStatusEffect = null;
			shared.m_setStatusEffect = null;
			shared.m_attackStatusEffect = null;
			shared.m_damageModifiers?.Clear();
			shared.m_food = 0f;
			shared.m_foodStamina = 0f;
			shared.m_foodEitr = 0f;
			shared.m_foodRegen = 0f;
			CargoPresentation.AttachWorldCrate(customItem.ItemPrefab, def.Id);
			customItem.ItemDrop.m_autoDestroy = false;
			customItem.ItemPrefab.AddComponent<GroundContractExpiry>();
			ItemManager.Instance.AddItem(customItem);
			num++;
		}
		Plugin.Log.LogDebug($"Cargo items registered: {num}/{Treasures.Count}");
	}

	public static string GetOwnerTraderId(string treasureId)
	{
		if (treasureId.StartsWith("rudy_"))
		{
			return "rudy_warg";
		}
		if (treasureId.StartsWith("mokra_"))
		{
			return "mokra_dzika";
		}
		if (treasureId.StartsWith("ylva_"))
		{
			return "ylva_frost";
		}
		if (treasureId.StartsWith("bjarki_"))
		{
			return "bjarki_goldtooth";
		}
		if (treasureId.StartsWith("ragnar_"))
		{
			return "ragnar_turnipson";
		}
		if (treasureId.StartsWith("zenek_"))
		{
			return "spalony_zenek";
		}
		if (treasureId.StartsWith("skjold_"))
		{
			return "skjold_cinderborn";
		}
		int num = treasureId.IndexOf('_');
		if (num <= 0)
		{
			return string.Empty;
		}
		return treasureId.Substring(0, num);
	}

	public static IEnumerable<TreasureDefinition> GetForTrader(string traderId)
	{
		return Treasures.Where((TreasureDefinition x) => GetOwnerTraderId(x.Id) == traderId);
	}
}
