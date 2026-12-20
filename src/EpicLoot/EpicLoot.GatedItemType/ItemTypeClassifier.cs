namespace EpicLoot.GatedItemType;

public static class ItemTypeClassifier
{
	public const string Unknown = "Unknown";

	public static bool TryGetConfiguredType(ItemDrop.ItemData item, out string type)
	{
		type = null;
		string text = item?.m_dropPrefab?.name;
		if (string.IsNullOrEmpty(text) || !GatedItemTypeHelper.AllItemsWithDetails.TryGetValue(text, out var value) || string.IsNullOrEmpty(value.Type))
		{
			return false;
		}
		type = value.Type;
		return true;
	}

	public static string GetItemInfoType(ItemDrop.ItemData item)
	{
		if (!TryGetConfiguredType(item, out var type))
		{
			return ClassifyFromFields(item);
		}
		return type;
	}

	public static string ClassifyFromFields(ItemDrop.ItemData item)
	{
		ItemDrop.ItemData.ItemType itemType = item.m_shared.m_itemType;
		switch (itemType)
		{
		case ItemDrop.ItemData.ItemType.OneHandedWeapon:
		case ItemDrop.ItemData.ItemType.TwoHandedWeapon:
		case ItemDrop.ItemData.ItemType.Attach_Atgeir:
		case ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft:
			switch (item.m_shared.m_skillType)
			{
			case Skills.SkillType.Spears:
				return "Spears";
			case Skills.SkillType.Swords:
				return "Swords";
			case Skills.SkillType.Clubs:
				if (itemType != ItemDrop.ItemData.ItemType.OneHandedWeapon)
				{
					return "Sledges";
				}
				return "Clubs";
			case Skills.SkillType.Axes:
				if (itemType != ItemDrop.ItemData.ItemType.OneHandedWeapon)
				{
					return "TwoHandAxes";
				}
				return "Axes";
			case Skills.SkillType.Knives:
				return "Knives";
			case Skills.SkillType.Unarmed:
				return "Fists";
			case Skills.SkillType.ElementalMagic:
			case Skills.SkillType.BloodMagic:
				return "Staffs";
			case Skills.SkillType.Polearms:
				return "Polearms";
			case Skills.SkillType.Pickaxes:
				return "Pickaxes";
			case Skills.SkillType.Sneak:
				return "Torches";
			case Skills.SkillType.Bows:
			case Skills.SkillType.Crossbows:
				return "Bows";
			}
			break;
		case ItemDrop.ItemData.ItemType.Shield:
			if (item.m_shared.m_timedBlockBonus > 0f)
			{
				if (!(item.m_shared.m_timedBlockBonus >= 2.5f))
				{
					return "RoundShields";
				}
				return "Bucklers";
			}
			return "TowerShields";
		case ItemDrop.ItemData.ItemType.Bow:
			if (item.m_shared.m_skillType != Skills.SkillType.None)
			{
				return "Bows";
			}
			return "Tools";
		case ItemDrop.ItemData.ItemType.Helmet:
			return "HeadArmor";
		case ItemDrop.ItemData.ItemType.Chest:
			return "ChestArmor";
		case ItemDrop.ItemData.ItemType.Legs:
			return "LegsArmor";
		case ItemDrop.ItemData.ItemType.Shoulder:
			return "ShouldersArmor";
		case ItemDrop.ItemData.ItemType.Torch:
			return "Torches";
		case ItemDrop.ItemData.ItemType.Tool:
			return "Tools";
		case ItemDrop.ItemData.ItemType.Trinket:
			return "Trinket";
		case ItemDrop.ItemData.ItemType.Misc:
		case ItemDrop.ItemData.ItemType.Utility:
			return "Utility";
		}
		switch (item.m_shared.m_animationState)
		{
		case ItemDrop.ItemData.AnimationState.OneHanded:
			return "Axes";
		case ItemDrop.ItemData.AnimationState.DualAxes:
			return "TwoHandAxes";
		case ItemDrop.ItemData.AnimationState.Unarmed:
			if (item.m_shared.m_skillType != Skills.SkillType.None)
			{
				return "Fists";
			}
			break;
		case ItemDrop.ItemData.AnimationState.MagicItem:
			return "Staffs";
		case ItemDrop.ItemData.AnimationState.Atgeir:
		case ItemDrop.ItemData.AnimationState.Scythe:
			return "Polearms";
		case ItemDrop.ItemData.AnimationState.Bow:
		case ItemDrop.ItemData.AnimationState.Crossbow:
			return "Bows";
		case ItemDrop.ItemData.AnimationState.FishingRod:
		case ItemDrop.ItemData.AnimationState.Feaster:
			return "Tools";
		case ItemDrop.ItemData.AnimationState.Torch:
		case ItemDrop.ItemData.AnimationState.LeftTorch:
			return "Torches";
		case ItemDrop.ItemData.AnimationState.Greatsword:
			return "Swords";
		case ItemDrop.ItemData.AnimationState.TwoHandedClub:
			return "Sledges";
		}
		EpicLoot.Log($"Unknown item type for item {item.m_shared.m_name}: {itemType}");
		return "Unknown";
	}
}
