namespace EpicLoot_UnityLib;

public class StashEntry : IListElement
{
	public string PrefabName;

	public ItemDrop.ItemData Item;

	public string GetEnchantName()
	{
		return string.Empty;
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
