using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot;

public static class ContainerCapacity
{
	private const int MaxRows = 8;

	public static void AddItems(Container container, List<ItemDrop.ItemData> items, int reservedSlots = 0)
	{
		if (container == null || container.m_inventory == null || items == null || items.Count == 0)
		{
			return;
		}
		Inventory inventory = container.m_inventory;
		int num = Mathf.Max(1, inventory.GetWidth());
		int num2 = inventory.NrOfItems() + items.Count + Mathf.Max(0, reservedSlots);
		int num3 = Mathf.Min(8, Mathf.CeilToInt((float)num2 / (float)num));
		if (num3 > inventory.GetHeight())
		{
			EpicLoot.Log($"Growing {container.m_name} from {inventory.GetHeight()} to {num3} rows " + $"to fit {items.Count} rolled items.");
			inventory.SetHeight(num3);
		}
		bool loading = container.m_loading;
		container.m_loading = true;
		try
		{
			foreach (ItemDrop.ItemData item in items)
			{
				if (!inventory.AddItem(item))
				{
					EpicLoot.LogWarning(container.m_name + " is full; dropping " + item.m_shared.m_name + " beside it.");
					ItemDrop.DropItem(item, item.m_stack, container.transform.position + Vector3.up, Quaternion.identity);
				}
			}
		}
		finally
		{
			container.m_loading = loading;
		}
		if (!loading && container.IsOwner())
		{
			container.Save();
		}
	}
}
