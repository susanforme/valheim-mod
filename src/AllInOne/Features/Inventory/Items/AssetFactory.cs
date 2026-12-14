using AdventureBackpacks.Assets.Factories;
using Vapok.Common.Abstractions;
using Vapok.Common.Managers.Configuration;

namespace AllInOne.InventoryFeatures.Items;

internal abstract class AssetFactory : FactoryBase
{
	internal AssetFactory(ILogIt logger, ConfigSyncBase configs)
		: base(logger, configs)
	{
	}

	internal abstract void CreateAssets();
}
