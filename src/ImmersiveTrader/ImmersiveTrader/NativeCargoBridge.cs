using System.Collections.Generic;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

public static class NativeCargoBridge
{
	private sealed record CargoSale(TraderDefinition Source, Vector3 Position, string TreasureId);

	private static readonly Dictionary<Trader.TradeItem, CargoSale> Sales = new Dictionary<Trader.TradeItem, CargoSale>();

	public static void Clear()
	{
		Sales.Clear();
	}

	public static bool IsCargo(Trader.TradeItem item)
	{
		return Sales.ContainsKey(item);
	}

	public static void Register(Trader.TradeItem item, TraderDefinition source, Vector3 position, string treasureId)
	{
		Sales[item] = new CargoSale(source, position, treasureId);
	}

	public static bool TryHandle(Player player, Trader.TradeItem item)
	{
		if (!Sales.TryGetValue(item, out CargoSale value))
		{
			return false;
		}
		return QuestIssuing.TryBuyTreasure(player, value.Source, value.Position, value.TreasureId, 10);
	}
}
