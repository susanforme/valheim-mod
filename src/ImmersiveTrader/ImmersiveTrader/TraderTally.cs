using System.Globalization;

namespace ImmersiveTrader;

internal static class TraderTally
{
	internal const string Contracts = "contract";

	internal const string Cargo = "cargo";

	internal const string ContractDone = "contractdone";

	internal const string NewContracts = "newcontract";

	internal const string CargoRoute = "cargoroute";

	internal static void AddRoute(Player player, string treasureId, string targetId)
	{
		Add(player, "cargoroute", treasureId + ">" + targetId);
	}

	internal static int GetRoute(Player player, string treasureId, string targetId)
	{
		return Get(player, "cargoroute", treasureId + ">" + targetId);
	}

	private static string Key(string kind, string trader)
	{
		return "IT_tally_" + kind + "_" + trader;
	}

	internal static void Add(Player player, string kind, string trader)
	{
		if (!(player == null) && !(player != Player.m_localPlayer) && !string.IsNullOrEmpty(trader))
		{
			CharacterScope.SetData(player, Key(kind, trader), (Get(player, kind, trader) + 1).ToString(CultureInfo.InvariantCulture));
		}
	}

	internal static int Get(Player player, string kind, string trader)
	{
		if (!(player != null) || !CharacterScope.TryData(player, Key(kind, trader), out string value) || !int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return 0;
		}
		return result;
	}
}
