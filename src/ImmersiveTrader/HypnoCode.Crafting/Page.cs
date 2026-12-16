using System;
using UnityEngine;

namespace HypnoCode.Crafting;

internal sealed class Page
{
	internal Func<string> Topic = () => "";

	internal Func<string> Text = () => "";

	internal Func<Sprite> Icon;

	internal bool AsIs;

	internal Func<Recipe, bool> Has = (Recipe recipe) => true;

	internal static bool IsArmor(Recipe recipe)
	{
		ItemDrop.ItemData.ItemType itemType = ((!(recipe.m_item != null)) ? ItemDrop.ItemData.ItemType.Material : recipe.m_item.m_itemData.m_shared.m_itemType);
		if (itemType != ItemDrop.ItemData.ItemType.Helmet && itemType != ItemDrop.ItemData.ItemType.Chest && itemType != ItemDrop.ItemData.ItemType.Legs)
		{
			return itemType == ItemDrop.ItemData.ItemType.Shoulder;
		}
		return true;
	}
}
