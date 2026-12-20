namespace EpicLoot_UnityLib;

public class InventoryItemListElement : IListElement
{
	public ItemDrop.ItemData Item;

	public string EnchantName;

	public string BlockedReason;

	public string GetEnchantName()
	{
		return EnchantName ?? string.Empty;
	}

	public ItemDrop.ItemData GetItem()
	{
		return Item;
	}

	public int GetMax()
	{
		return Item?.m_stack ?? 0;
	}

	public string GetDisplayNameSuffix()
	{
		return string.Empty;
	}
}
