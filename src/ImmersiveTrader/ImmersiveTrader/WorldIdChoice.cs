using System;
using System.Collections.Generic;
using System.Linq;

namespace ImmersiveTrader;

internal static class WorldIdChoice
{
	internal static string Choose(string raw, string? stored, IReadOnlyDictionary<string, int> counts, out string how)
	{
		if (stored == null)
		{
			if (counts.ContainsKey(raw) || counts.Count == 0)
			{
				how = "first seen: this uid is remembered";
				return raw;
			}
			string key = counts.OrderByDescending((KeyValuePair<string, int> c) => c.Value).ThenBy((KeyValuePair<string, int> c) => c.Key, StringComparer.Ordinal).First()
				.Key;
			how = "recovered from the state files";
			return key;
		}
		if (stored != raw)
		{
			counts.TryGetValue(stored, out var value);
			counts.TryGetValue(raw, out var value2);
			if (value == 0 && value2 > 0)
			{
				how = "corrected";
				return raw;
			}
		}
		how = "remembered";
		return stored;
	}
}
