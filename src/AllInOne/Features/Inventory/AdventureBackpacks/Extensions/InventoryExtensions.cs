namespace AdventureBackpacks.Extensions;

public static class InventoryExtensions
{
	public static bool IsBackPackInventory(this Inventory inventory)
	{
		if (inventory != null && !string.IsNullOrEmpty(inventory.m_name))
		{
			return inventory.m_name.Contains("$vapok_mod_level");
		}
		return false;
	}

	public static bool ContainsBackpack(this Inventory inventory, ItemDrop.ItemData backpackItem)
	{
		if (inventory == null || backpackItem == null || inventory.m_width <= 0 || inventory.m_height <= 0)
		{
			return false;
		}
		return IsBackpackItemAt(inventory.m_width - 1, inventory.m_height - 1);
		bool IsBackpackItemAt(int x, int y)
		{
			if (x < 0)
			{
				x = inventory.m_width - 1;
				y--;
			}
			if (y < 0)
			{
				return false;
			}
			ItemDrop.ItemData itemAt = inventory.GetItemAt(x, y);
			if (itemAt != null && itemAt == backpackItem)
			{
				return true;
			}
			return IsBackpackItemAt(x - 1, y);
		}
	}

	public static bool HasEmptySlot(this Inventory inventory)
	{
		if (inventory == null || inventory.m_width <= 0 || inventory.m_height <= 0)
		{
			return false;
		}
		return IsBackpackItemAt(inventory.m_width - 1, inventory.m_height - 1);
		bool IsBackpackItemAt(int x, int y)
		{
			if (x < 0)
			{
				x = inventory.m_width - 1;
				y--;
			}
			if (y < 0)
			{
				return false;
			}
			if (inventory.GetItemAt(x, y) == null)
			{
				return true;
			}
			return IsBackpackItemAt(x - 1, y);
		}
	}

	public static ItemDrop.ItemData FindNonBackpackItem(this Inventory inventory)
	{
		if (inventory == null || inventory.m_width <= 0 || inventory.m_height <= 0)
		{
			return null;
		}
		return GetNonBackpackItem(inventory.m_width - 1, inventory.m_height - 1);
		ItemDrop.ItemData GetNonBackpackItem(int x, int y)
		{
			if (x < 0)
			{
				x = inventory.m_width - 1;
				y--;
			}
			if (y < 0)
			{
				return null;
			}
			ItemDrop.ItemData itemData = inventory.GetItemAt(x, y);
			if (itemData != null && itemData.IsBackpack())
			{
				itemData = GetNonBackpackItem(x - 1, y);
			}
			return itemData;
		}
	}

	public static bool SafeHaveItem(this Inventory inventory, string name)
	{
		if (inventory?.m_inventory == null || string.IsNullOrEmpty(name))
		{
			return false;
		}
		foreach (ItemDrop.ItemData item in inventory.m_inventory)
		{
			if (item != null && item.m_shared != null && item.m_shared.m_name == name)
			{
				return true;
			}
		}
		return false;
	}

	public static int SafeFindFreeStackSpace(this Inventory inventory, string name, float worldLevel)
	{
		if (inventory?.m_inventory == null || string.IsNullOrEmpty(name))
		{
			return 0;
		}
		int num = 0;
		foreach (ItemDrop.ItemData item in inventory.m_inventory)
		{
			if (item != null && item.m_shared != null && item.m_shared.m_name == name && item.m_stack < item.m_shared.m_maxStackSize && (float)item.m_worldLevel == worldLevel)
			{
				num += item.m_shared.m_maxStackSize - item.m_stack;
			}
		}
		return num;
	}
}
