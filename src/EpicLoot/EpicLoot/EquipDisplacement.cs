namespace EpicLoot;

public static class EquipDisplacement
{
	public readonly struct Displaced(ItemDrop.ItemData first, ItemDrop.ItemData second = null)
	{
		public readonly ItemDrop.ItemData First = first;

		public readonly ItemDrop.ItemData Second = second;

		public bool Contains(ItemDrop.ItemData item)
		{
			if (item != null)
			{
				if (item != First)
				{
					return item == Second;
				}
				return true;
			}
			return false;
		}
	}

	public static Displaced Predict(Humanoid humanoid, ItemDrop.ItemData incoming)
	{
		if (humanoid == null || incoming == null || incoming.m_shared == null || humanoid.IsItemEquiped(incoming))
		{
			return default;
		}
		ItemDrop.ItemData rightItem = humanoid.m_rightItem;
		ItemDrop.ItemData leftItem = humanoid.m_leftItem;
		switch (incoming.m_shared.m_itemType)
		{
		case ItemDrop.ItemData.ItemType.Tool:
			return new Displaced(rightItem, leftItem);
		case ItemDrop.ItemData.ItemType.Torch:
			if (rightItem != null && leftItem == null && IsType(rightItem, ItemDrop.ItemData.ItemType.OneHandedWeapon))
			{
				return default;
			}
			return new Displaced(rightItem, IsType(leftItem, ItemDrop.ItemData.ItemType.Shield) ? null : leftItem);
		case ItemDrop.ItemData.ItemType.OneHandedWeapon:
			if (rightItem != null && leftItem == null && IsType(rightItem, ItemDrop.ItemData.ItemType.Torch))
			{
				return default;
			}
			return new Displaced(rightItem, (IsType(leftItem, ItemDrop.ItemData.ItemType.Shield) || IsType(leftItem, ItemDrop.ItemData.ItemType.Torch)) ? null : leftItem);
		case ItemDrop.ItemData.ItemType.Shield:
			return new Displaced(leftItem, (IsType(rightItem, ItemDrop.ItemData.ItemType.OneHandedWeapon) || IsType(rightItem, ItemDrop.ItemData.ItemType.Torch)) ? null : rightItem);
		case ItemDrop.ItemData.ItemType.Bow:
		case ItemDrop.ItemData.ItemType.TwoHandedWeapon:
		case ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft:
			return new Displaced(leftItem, rightItem);
		case ItemDrop.ItemData.ItemType.Chest:
			return new Displaced(humanoid.m_chestItem);
		case ItemDrop.ItemData.ItemType.Legs:
			return new Displaced(humanoid.m_legItem);
		case ItemDrop.ItemData.ItemType.Helmet:
			return new Displaced(humanoid.m_helmetItem);
		case ItemDrop.ItemData.ItemType.Shoulder:
			return new Displaced(humanoid.m_shoulderItem);
		case ItemDrop.ItemData.ItemType.Utility:
			return new Displaced(humanoid.m_utilityItem);
		case ItemDrop.ItemData.ItemType.Trinket:
			return new Displaced(humanoid.m_trinketItem);
		case ItemDrop.ItemData.ItemType.Ammo:
		case ItemDrop.ItemData.ItemType.AmmoNonEquipable:
			return new Displaced(humanoid.m_ammoItem);
		default:
			return default;
		}
	}

	private static bool IsType(ItemDrop.ItemData item, ItemDrop.ItemData.ItemType type)
	{
		if (item != null && item.m_shared != null)
		{
			return item.m_shared.m_itemType == type;
		}
		return false;
	}
}
