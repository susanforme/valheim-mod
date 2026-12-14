using System;
using System.Collections.Generic;

namespace AllInOne.InventoryFeatures;

[Serializable]
public class HumanoidExtraUtilitySlots
{
	public ItemDrop.ItemData utility1;

	public ItemDrop.ItemData utility2;

	public ItemDrop.ItemData utility3;

	public ItemDrop.ItemData utility4;

	[NonSerialized]
	public List<ItemDrop.ItemData> equippedItemsCache;

	[NonSerialized]
	public bool equippedItemsDirty = true;

	[NonSerialized]
	public int equippedItemsCachedActiveSlots = -1;
}
