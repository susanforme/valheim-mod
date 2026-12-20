namespace EpicLoot.Adventure.Feature;

public class SecretStashItemInfo
{
	public ItemDrop.ItemData Item;

	public Currencies Cost;

	public string ItemID;

	public bool IsGamble;

	public bool GuaranteedRarity;

	public ItemRarity Rarity;

	public SecretStashItemInfo(string itemId, ItemDrop.ItemData item, Currencies cost, bool isGamble = false)
	{
		ItemID = itemId;
		Item = item;
		Cost = cost;
		IsGamble = isGamble;
	}
}
