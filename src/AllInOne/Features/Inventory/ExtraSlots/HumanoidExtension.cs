using System.Runtime.CompilerServices;
using ExtraSlots.Compatibility;

namespace ExtraSlots;

public static class HumanoidExtension
{
	private static readonly ConditionalWeakTable<Humanoid, HumanoidExtraUtilitySlots> data = new ConditionalWeakTable<Humanoid, HumanoidExtraUtilitySlots>();

	public static HumanoidExtraUtilitySlots GetExtraUtilityData(this Humanoid humanoid)
	{
		return data.GetOrCreateValue(humanoid);
	}

	public static ItemDrop.ItemData GetExtraUtility(this Humanoid humanoid, int index)
	{
		ItemDrop.ItemData result = index switch
		{
			0 => humanoid.GetExtraUtilityData().utility1,
			1 => humanoid.GetExtraUtilityData().utility2,
			2 => humanoid.GetExtraUtilityData().utility3,
			3 => humanoid.GetExtraUtilityData().utility4,
			_ => null,
		};
		return result;
	}

	public static ItemDrop.ItemData SetExtraUtility(this Humanoid humanoid, int index, ItemDrop.ItemData item)
	{
		if (humanoid == null || (item != null && item.m_shared == null))
		{
			return null;
		}
		if (index < 0 || index > 3)
		{
			return null;
		}
		HumanoidExtraUtilitySlots extraUtilityData = humanoid.GetExtraUtilityData();
		ItemDrop.ItemData itemData = index switch
		{
			0 => extraUtilityData.utility1,
			1 => extraUtilityData.utility2,
			2 => extraUtilityData.utility3,
			3 => extraUtilityData.utility4,
			_ => null,
		};
		ItemDrop.ItemData itemData2 = itemData;
		if (itemData2 == item)
		{
			return item;
		}
		switch (index)
		{
		case 0:
			extraUtilityData.utility1 = item;
			break;
		case 1:
			extraUtilityData.utility2 = item;
			break;
		case 2:
			extraUtilityData.utility3 = item;
			break;
		case 3:
			extraUtilityData.utility4 = item;
			break;
		}
		extraUtilityData.equippedItemsDirty = true;
		EpicLootCompat.InvalidatePlayerEffectCache(humanoid as Player);
		return item;
	}
}
