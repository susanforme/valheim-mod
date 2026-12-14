using Vapok.ItemManager;

namespace AllInOne.InventoryFeatures.Items;

internal interface IAssetItem
{
	string PrefabName { get; }

	string ItemName { get; }

	Item Item { get; }
}
