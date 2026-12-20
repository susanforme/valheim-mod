using System;

namespace EpicLoot_UnityLib;

public class EnchantingFeatureUpgradeRequest
{
	public ZDOID TableZDO;

	public EnchantingFeature Feature;

	public int ToLevel;

	public Action<bool> ResponseCallback;
}
