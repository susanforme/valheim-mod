using SlotSettings = ExtraSlots.ExtraSlots;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AllInOne.InventoryFeatures;

internal static class TombstoneUtilityConflictGuard
{
	internal static bool ShareConfiguredUniqueGroup(ItemDrop.ItemData first, ItemDrop.ItemData second)
	{
		if (first?.m_shared == null || second?.m_shared == null)
		{
			return false;
		}
		string name = first.m_shared.m_name;
		string name2 = second.m_shared.m_name;
		string[] array = SlotSettings.preventUniqueUtilityItemsEquip.Value.Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries);
		foreach (string text in array)
		{
			HashSet<string> hashSet = new HashSet<string>(from input in text.Split(new char[1] { ':' }, StringSplitOptions.RemoveEmptyEntries)
				select input.GetItemName());
			if (hashSet.Contains(name) && hashSet.Contains(name2))
			{
				return true;
			}
		}
		return false;
	}
}
