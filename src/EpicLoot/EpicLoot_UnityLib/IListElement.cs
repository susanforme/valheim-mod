namespace EpicLoot_UnityLib;

public interface IListElement
{
	ItemDrop.ItemData GetItem();

	string GetEnchantName();

	int GetMax();

	string GetDisplayNameSuffix();
}
