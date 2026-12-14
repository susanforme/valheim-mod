using Vapok.ItemManager;

namespace AdventureBackpacks.Assets.Items;

internal interface IAssetItem
{
	string PrefabName { get; }

	string ItemName { get; }

	Item Item { get; }
}
