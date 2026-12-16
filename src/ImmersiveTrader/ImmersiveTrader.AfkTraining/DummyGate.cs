using System.Linq;
using ImmersiveTrader.Components;
using ImmersiveTrader.Models;

namespace ImmersiveTrader.AfkTraining;

internal static class DummyGate
{
	internal static string TraderIdOf(DummyUse dummy)
	{
		string traderId = dummy.TraderId;
		if (!string.IsNullOrEmpty(traderId))
		{
			return traderId;
		}
		return TraderLocationAnchor.NearestTraderId(dummy.transform.position, 70f);
	}

	internal static bool Allowed(Player player, DummyUse dummy, out string why)
	{
		why = "";
		string id = TraderIdOf(dummy);
		if (string.IsNullOrEmpty(id) || player == null)
		{
			return true;
		}
		int value = DummyConfig.MinReputation.Value;
		int level = TraderReputation.GetLevel(player, id);
		if (level >= value)
		{
			return true;
		}
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == id);
		why = Tr.F("Reputation level {0} with {1} is needed (yours: {2}).", value, (traderDefinition != null) ? traderDefinition.Name : id, level);
		return false;
	}
}
