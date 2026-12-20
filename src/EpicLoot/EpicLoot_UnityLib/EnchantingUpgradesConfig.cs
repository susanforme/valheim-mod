using System;
using System.Collections.Generic;

namespace EpicLoot_UnityLib;

[Serializable]
public class EnchantingUpgradesConfig
{
	public Dictionary<EnchantingFeature, int> DefaultFeatureLevels;

	public Dictionary<EnchantingFeature, int> MaximumFeatureLevels;

	public EnchantingUpgradeCosts UpgradeCosts;

	public EnchantingFeatureValues UpgradeValues;
}
