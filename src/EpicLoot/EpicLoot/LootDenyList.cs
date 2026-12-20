using System;
using System.Collections.Generic;
using EpicLoot.GatedItemType;
using EpicLoot.Magic;

namespace EpicLoot;

public static class LootDenyList
{
	private static readonly HashSet<string> DeniedPrefabs = new HashSet<string>(StringComparer.Ordinal)
	{
		"SledgeCheat", "SwordCheat", "ShieldKnight", "DvergerArbalest_shoot", "DvergerArbalest_shootAshlands", "DvergerArbalest_shootDeepNorth", "DvergerArbalest", "FW_ArmorBronzeChest", "FW_ArmorBronzeLegs", "FW_ArmorFenringChest",
		"FW_ArmorFenringLegs", "FW_ArmorMageChest", "FW_ArmorMageChest_Ashlands", "FW_ArmorMageLegs", "FW_ArmorMageLegs_Ashlands", "FW_ArmorPaddedCuirass", "FW_ArmorPaddedGreaves", "FW_ArmorTrollLeatherChest", "FW_ArmorTrollLeatherLegs", "FW_AxeBronze",
		"FW_BattleaxeCrystal", "FW_BowDraugrFang", "FW_CapeLinen", "FW_CapeTrollHide", "FW_CapeWolf", "FW_HelmetBronze", "FW_KnifeSilver", "FW_KnifeSkollAndHati", "FW_ShieldBlackmetalTower", "FW_StaffFireball",
		"FW_StaffLightning", "FW_SwordBlackmetal", "SP_ArmorBronzeChest", "SP_ArmorBronzeLegs", "SP_ArmorDress1", "SP_ArmorFenringChest", "SP_ArmorFenringLegs", "SP_ArmorLeatherLegs", "SP_ArmorMageChest", "SP_ArmorMageChest_Ashlands",
		"SP_ArmorMageLegs", "SP_ArmorMageLegs_Ashlands", "SP_ArmorPaddedCuirass", "SP_ArmorPaddedGreaves", "SP_ArmorTrollLeatherChest", "SP_ArmorTrollLeatherLegs", "SP_ArmorTunic5", "SP_AxeBronze", "SP_BattleaxeCrystal", "SP_BowDraugrFang",
		"SP_CapeLinen", "SP_CapeTrollHide", "SP_CapeWolf", "SP_HelmetBronze", "SP_KnifeSilver", "SP_KnifeSkollAndHati", "SP_ShieldBlackmetalTower", "SP_StaffFireball", "SP_StaffLightning", "SP_SwordBlackmetal"
	};

	// Only random generation uses this rule. Tools remain in iteminfo for
	// manual enchanting, effect eligibility and existing enchanted inventories.
	internal static bool IsToolCategory(string type) => type is "Tools" or "Pickaxes" or "Torches";

	internal static bool ManualOnly(string name)
	{
		if (string.IsNullOrEmpty(name)) return false;
		if (IsToolCategory(name) || PackEquipment.ManualOnly(name)) return true;
		if (name.StartsWith("Tier", StringComparison.Ordinal) && name.Length > 5 &&
			char.IsDigit(name[4]) && IsToolCategory(name.Substring(5))) return true;
		if (GatedItemTypeHelper.AllItemsWithDetails.TryGetValue(name, out var info)) return IsToolCategory(info.Type);
		if (!ObjectDB.instance) return false;
		var prefab = ObjectDB.instance.GetItemPrefab(name);
		if (!prefab || !prefab.TryGetComponent<ItemDrop>(out var item)) return false;
		var data = item.m_itemData?.m_shared;
		return data != null && (data.m_itemType is ItemDrop.ItemData.ItemType.Tool or ItemDrop.ItemData.ItemType.Torch ||
			data.m_skillType == Skills.SkillType.Pickaxes ||
			data.m_animationState == ItemDrop.ItemData.AnimationState.FishingRod);
	}

	internal static bool RandomCandidate(LootDrop drop) => drop != null && !ManualOnly(drop.Item);

	public static bool IsDenied(string prefabName)
	{
		if (!string.IsNullOrEmpty(prefabName))
		{
			return DeniedPrefabs.Contains(prefabName);
		}
		return false;
	}
}
