using Newtonsoft.Json.Linq;

namespace EpicLoot.QuickConfig;

internal sealed class BountyEntry
{
	internal string TargetID = "";

	internal int RewardIron;

	internal int RewardGold;

	internal int RewardCoins;

	internal JObject Extra;

	internal BountyEntry Clone()
	{
		return new BountyEntry
		{
			TargetID = TargetID,
			RewardIron = RewardIron,
			RewardGold = RewardGold,
			RewardCoins = RewardCoins,
			Extra = (Extra?.DeepClone() as JObject)
		};
	}

	internal static bool Same(BountyEntry a, BountyEntry b)
	{
		if (a.TargetID == b.TargetID && a.RewardIron == b.RewardIron && a.RewardGold == b.RewardGold && a.RewardCoins == b.RewardCoins)
		{
			return JToken.DeepEquals(a.Extra, b.Extra);
		}
		return false;
	}
}
