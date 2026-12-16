using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ImmersiveTrader;

internal static class PassportBook
{
	internal const string KeyPrefix = "IT_passport|";

	internal const int MaxPerWorld = 3;

	internal const int MaxTotal = 24;

	internal static List<string> All(IDictionary<string, string> data)
	{
		return (from p in data
			where p.Key.StartsWith("IT_passport|", StringComparison.Ordinal)
			select p.Value).ToList();
	}

	internal static bool Dominates(PassportData a, PassportData b)
	{
		foreach (PassportEntry entry in b.Entries)
		{
			bool flag = false;
			foreach (PassportEntry entry2 in a.Entries)
			{
				if (entry2.Trader == entry.Trader && (entry2.Epoch > entry.Epoch || (entry2.Epoch == entry.Epoch && entry2.Points >= entry.Points)))
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				return false;
			}
		}
		return true;
	}

	internal static bool Store(IDictionary<string, string> data, long playerId, string blob)
	{
		if (!PassportCodec.TryParse(blob, out PassportData data2) || data2.PlayerId != playerId)
		{
			return false;
		}
		string key = "IT_passport|" + data2.Tag + "|" + data2.Issued.ToString(CultureInfo.InvariantCulture);
		data[key] = blob;
		Prune(data);
		return data.ContainsKey(key);
	}

	internal static void Prune(IDictionary<string, string> data)
	{
		List<(string, PassportData)> list = new List<(string, PassportData)>();
		foreach (KeyValuePair<string, string> item in data.Where((KeyValuePair<string, string> p) => p.Key.StartsWith("IT_passport|", StringComparison.Ordinal)).ToList())
		{
			if (PassportCodec.TryParse(item.Value, out PassportData data2))
			{
				list.Add((item.Key, data2));
			}
		}
		HashSet<string> drop = new HashSet<string>();
		foreach (IGrouping<string, (string, PassportData)> item2 in list.GroupBy(((string Key, PassportData Data) p) => p.Data.Tag))
		{
			List<(string, PassportData)> list2 = new List<(string, PassportData)>();
			foreach (var candidate in item2.OrderByDescending(((string Key, PassportData Data) p) => p.Data.Issued).ThenBy(((string Key, PassportData Data) p) => p.Key, StringComparer.Ordinal))
			{
				if (list2.Any(((string Key, PassportData Data) k) => Dominates(k.Data, candidate.Item2)))
				{
					drop.Add(candidate.Item1);
					continue;
				}
				foreach (var item3 in list2.Where(((string Key, PassportData Data) k) => Dominates(candidate.Item2, k.Data)).ToList())
				{
					list2.Remove(item3);
					drop.Add(item3.Item1);
				}
				list2.Add(candidate);
			}
			foreach (var item4 in list2.OrderByDescending(((string Key, PassportData Data) p) => p.Data.Issued).Skip(3))
			{
				drop.Add(item4.Item1);
			}
		}
		foreach (var item5 in list.Where(((string Key, PassportData Data) p) => !drop.Contains(p.Key)).OrderByDescending(((string Key, PassportData Data) p) => p.Data.Issued).ToList()
			.Skip(24))
		{
			drop.Add(item5.Item1);
		}
		foreach (string item6 in drop)
		{
			data.Remove(item6);
		}
	}
}
