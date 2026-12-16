using System;
using System.Collections.Generic;

namespace ImmersiveTrader;

public static class TraderCooldown
{
	private static readonly Dictionary<(long Player, string Trader), int> LastIssueDay = new Dictionary<(long, string), int>();

	public static int CurrentWorldDay()
	{
		if (ZNet.instance == null)
		{
			return 0;
		}
		return Math.Max(0, (int)(ZNet.instance.GetTimeSeconds() / 1800.0));
	}

	public static bool CanIssue(Player player, string traderId, out int daysRemaining)
	{
		daysRemaining = 0;
		if (!LastIssueDay.TryGetValue((player.GetPlayerID(), traderId), out var value))
		{
			return true;
		}
		int num = CurrentWorldDay() - value;
		daysRemaining = Math.Max(0, 3 - num);
		return daysRemaining <= 0;
	}

	public static void MarkIssued(Player player, string traderId)
	{
		MultiplayerAuthority.RequireServer("trader issue cooldown mutation");
		LastIssueDay[(player.GetPlayerID(), traderId)] = CurrentWorldDay();
	}
}
