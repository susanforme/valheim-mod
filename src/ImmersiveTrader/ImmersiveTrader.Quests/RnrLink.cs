using ImmersiveTrader.Roots;

namespace ImmersiveTrader.Quests;

internal static class RnrLink
{
	internal static bool IsRnrItem(string prefab)
	{
		return RootsModule.Own(prefab);
	}

	internal static bool QuestRewardsEnabled()
	{
		return RootsModule.QuestRewards;
	}
}
