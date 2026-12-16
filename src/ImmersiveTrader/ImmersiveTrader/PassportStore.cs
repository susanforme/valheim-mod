using System.Collections.Generic;

namespace ImmersiveTrader;

internal static class PassportStore
{
	internal static List<string> All(Player player)
	{
		return PassportBook.All(player.m_customData);
	}

	internal static void Store(Player player, string blob)
	{
		PassportBook.Store(player.m_customData, player.GetPlayerID(), blob);
	}
}
