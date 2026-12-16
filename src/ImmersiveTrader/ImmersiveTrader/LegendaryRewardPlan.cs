using System;
using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Models;

namespace ImmersiveTrader;

internal static class LegendaryRewardPlan
{
	internal sealed record Route(TraderDefinition Trader, RewardDefinition Reward, int Multiplier);

	internal static IReadOnlyList<Route> Select(IReadOnlyList<TraderDefinition> traders, IReadOnlyList<RewardDefinition> rewards, string treasureId, string sourceTrader)
	{
		TraderDefinition source = traders.FirstOrDefault((TraderDefinition x) => x.Id == sourceTrader && !x.IsLegendary);
		if (source == null)
		{
			return Array.Empty<Route>();
		}
		int adjacentTier = ((source.BiomeTier == 6) ? 4 : (source.BiomeTier + 1));
		List<TraderDefinition> list = traders.Where((TraderDefinition x) => !x.IsLegendary && ((x.BiomeTier == source.BiomeTier && x.Id != sourceTrader) || x.BiomeTier == adjacentTier)).ToList();
		if (list.Count != 3)
		{
			return Array.Empty<Route>();
		}
		List<Route> list2 = new List<Route>();
		foreach (TraderDefinition trader in list)
		{
			RewardDefinition rewardDefinition = rewards.FirstOrDefault((RewardDefinition x) => x.TraderId == trader.Id && x.TreasureId == treasureId);
			if (rewardDefinition == null)
			{
				return Array.Empty<Route>();
			}
			list2.Add(new Route(trader, rewardDefinition, (source.BiomeTier != 6 || trader.BiomeTier != 6) ? 1 : 2));
		}
		return list2;
	}
}
