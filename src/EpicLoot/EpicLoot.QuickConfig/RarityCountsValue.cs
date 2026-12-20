using System;
using System.Collections.Generic;

namespace EpicLoot.QuickConfig;

internal sealed class RarityCountsValue
{
	internal readonly Dictionary<string, List<WeightEntry>> Effects = new Dictionary<string, List<WeightEntry>>(StringComparer.Ordinal);

	internal readonly Dictionary<string, List<WeightEntry>> Sockets = new Dictionary<string, List<WeightEntry>>(StringComparer.Ordinal);

	internal static List<WeightEntry> Get(Dictionary<string, List<WeightEntry>> tables, string rarity)
	{
		if (rarity == null)
		{
			return null;
		}
		if (!tables.TryGetValue(rarity, out var value))
		{
			value = (tables[rarity] = new List<WeightEntry>());
		}
		return value;
	}

	internal RarityCountsValue Clone()
	{
		RarityCountsValue rarityCountsValue = new RarityCountsValue();
		foreach (KeyValuePair<string, List<WeightEntry>> effect in Effects)
		{
			rarityCountsValue.Effects[effect.Key] = WeightTable.Clone(effect.Value);
		}
		foreach (KeyValuePair<string, List<WeightEntry>> socket in Sockets)
		{
			rarityCountsValue.Sockets[socket.Key] = WeightTable.Clone(socket.Value);
		}
		return rarityCountsValue;
	}

	internal static bool Same(RarityCountsValue a, RarityCountsValue b)
	{
		if (a == b)
		{
			return true;
		}
		if (a == null || b == null)
		{
			return false;
		}
		if (SameTables(a.Effects, b.Effects))
		{
			return SameTables(a.Sockets, b.Sockets);
		}
		return false;
	}

	internal static bool SameTables(Dictionary<string, List<WeightEntry>> a, Dictionary<string, List<WeightEntry>> b)
	{
		if (a.Count != b.Count)
		{
			return false;
		}
		foreach (KeyValuePair<string, List<WeightEntry>> item in a)
		{
			if (!b.TryGetValue(item.Key, out var value) || !WeightTable.Same(item.Value, value))
			{
				return false;
			}
		}
		return true;
	}
}
