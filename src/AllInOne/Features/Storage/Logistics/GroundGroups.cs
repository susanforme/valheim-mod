using System;
using System.Collections.Generic;
using UnityEngine;
using Item = ItemDrop.ItemData;
using Kind = ItemDrop.ItemData.ItemType;

namespace AllInOne.Logistics;

// Derive groups from game data, never from translated item names.
internal static class GroundGroups
{
	private static readonly Dictionary<string, HashSet<string>> materials = new();
	private static ZNetScene scene;

	internal static void Reset()
	{
		scene = null;
		materials.Clear();
	}

	internal static bool Contains(string group, Item item)
	{
		var shared = item.m_shared;
		var type = shared.m_itemType;
		bool weapon = type is Kind.OneHandedWeapon or Kind.TwoHandedWeapon or Kind.TwoHandedWeaponLeft or Kind.Bow;
		bool armor = type is Kind.Chest or Kind.Legs or Kind.Shoulder or Kind.Helmet;
		switch (group)
		{
			case "Food": return shared.m_food > 0 && shared.m_foodStamina > 0;
			case "Potion":
				var effect = shared.m_consumeStatusEffect;
				return effect && (shared.m_food > 0 && shared.m_foodStamina == 0 ||
					Has(effect.name, "potion") || Has(effect.m_name, "potion") ||
					Has(effect.m_category, "potion") || Has(shared.m_ammoType, "mead"));
			case "Fish": return type == Kind.Fish;
			case "Weapons": return weapon;
			case "Armor": return armor;
			case "Equipment": return weapon || armor || type is Kind.Torch or Kind.Utility or Kind.Shield or Kind.Tool;
			case "Round Shield": return type == Kind.Shield && shared.m_timedBlockBonus > 0;
			case "Tower Shield": return type == Kind.Shield && shared.m_timedBlockBonus <= 0;
			case "Arrows": return type == Kind.Ammo && shared.m_ammoType == "$ammo_arrows";
			case "Bolts": return type == Kind.Ammo && shared.m_ammoType == "$ammo_bolts";
			case "Boss Trophy":
			case "Trophy":
				return type == Kind.Trophy && (group == "Boss Trophy") == IsBoss(shared.m_name);
			case "Crops": case "Seeds": case "Woods": case "Metals": case "Ores":
				if (type != Kind.Material) return false;
				if (scene != ZNetScene.instance) BuildMaterials();
				return materials.TryGetValue(group, out var contents) && contents.Contains(shared.m_name);
			default: return type.ToString() == group || weapon && shared.m_skillType.ToString() == group;
		}
	}

	private static bool Has(string text, string part) => text?.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;

	private static readonly string[] bosses = { "eikthyr", "elder", "bonemass", "dragonqueen", "goblinking", "seekerqueen", "fader" };
	private static bool IsBoss(string name) => Array.Exists(bosses, suffix => name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));

	private static void BuildMaterials()
	{
		Reset();
		scene = ZNetScene.instance;
		if (!scene || !ObjectDB.instance) return;
		void Add(string group, string name)
		{
			if (!materials.TryGetValue(group, out var entries)) materials.Add(group, entries = new HashSet<string>());
			entries.Add(name);
		}
		Add("Woods", "$item_elderbark");
		foreach (var station in new[] { "smelter", "blastfurnace", "charcoal_kiln" })
		{
			var root = scene.GetPrefab(station);
			if (!root || !root.TryGetComponent<Smelter>(out var smelter)) continue;
			foreach (var conversion in smelter.m_conversion)
			{
				if (conversion.m_from) Add(station == "charcoal_kiln" ? "Woods" : "Ores", conversion.m_from.m_itemData.m_shared.m_name);
				if (station != "charcoal_kiln" && conversion.m_to) Add("Metals", conversion.m_to.m_itemData.m_shared.m_name);
			}
		}
		var cultivator = ObjectDB.instance.GetItemPrefab("Cultivator");
		if (!cultivator || !cultivator.TryGetComponent<ItemDrop>(out var drop)) return;
		var table = drop.m_itemData.m_shared.m_buildPieces;
		if (!table) return;
		foreach (var piece in table.m_pieces)
		{
			if (!piece || !piece.TryGetComponent<Piece>(out var build) || build.m_resources?.Length != 1 ||
				!build.m_resources[0].m_resItem || !piece.TryGetComponent<Plant>(out var plant) ||
				plant.m_grownPrefabs is not { Length: > 0 } || !plant.m_grownPrefabs[0]) continue;
			bool crop = plant.m_grownPrefabs[0].TryGetComponent<Pickable>(out var harvest) && harvest.m_amount > 1;
			Add(crop ? "Crops" : "Seeds", build.m_resources[0].m_resItem.m_itemData.m_shared.m_name);
		}
	}
}
