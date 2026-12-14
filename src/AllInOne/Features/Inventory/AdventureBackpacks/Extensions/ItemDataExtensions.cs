using AdventureBackpacks.Assets;
using AdventureBackpacks.Assets.Factories;
using AdventureBackpacks.Components;

namespace AdventureBackpacks.Extensions;

public static class ItemDataExtensions
{
	public static bool IsBackpack(this ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return false;
		}
		if (item.m_shared != null && item.m_shared.m_name != null && Backpacks.IsBackpackType(item.m_shared.m_name))
		{
			return true;
		}
		if (item.m_dropPrefab != null && BackpackFactory.IsBackpackPrefab(item.m_dropPrefab))
		{
			return true;
		}
		if (item.m_customData != null && (item.m_customData.ContainsKey(AllInOne.SaveKeys.Bag) || item.m_customData.ContainsKey(AllInOne.SaveKeys.LegacyBag) || item.m_customData.ContainsKey(AllInOne.SaveKeys.AssemblyBag) || item.m_customData.ContainsKey(AllInOne.SaveKeys.JotunnBag)))
		{
			return true;
		}
		return false;
	}
}
