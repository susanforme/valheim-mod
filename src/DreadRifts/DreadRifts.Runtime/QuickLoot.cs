using System.Collections.Generic;
using System.Linq;

namespace DreadRifts.Runtime;

internal static class QuickLoot
{
	public static bool Eligible(Player player, Inventory inventory, ItemDrop.ItemData item)
	{
		if (!player || inventory == null || item?.m_shared == null || !item.m_dropPrefab || item.m_stack <= 0 || item.m_equipped || item.m_shared.m_questItem || RiftAssets.IsGateKey(item))
		{
			return false;
		}
		if (inventory == player.GetInventory() && item.m_gridPos.y == 0)
		{
			return false;
		}
		if (item.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Material)
		{
			return item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy;
		}
		return true;
	}

	public static LootStack[] Candidates(Player player)
	{
		if (!player)
		{
			return new LootStack[0];
		}
		HashSet<ItemDrop.ItemData> seen = new HashSet<ItemDrop.ItemData>();
		return InventoryCompatibility.GetInventories(player).SelectMany((Inventory inventory) => from item in inventory.GetAllItems()
			where Eligible(player, inventory, item) && seen.Add(item)
			select new LootStack
			{
				Inventory = inventory,
				Item = item
			}).ToArray();
	}
}
