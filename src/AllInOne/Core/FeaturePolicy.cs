// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Globalization;

namespace AllInOne;

internal static class FeaturePolicy
{
	internal static HashSet<string> ReadSet(string raw)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		string[] array = (raw ?? "").Split(new char[1] { ',' });
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length > 0)
			{
				hashSet.Add(text);
			}
		}
		return hashSet;
	}

	internal static string WriteSet(HashSet<string> values)
	{
		List<string> list = new List<string>(values);
		list.Sort(StringComparer.Ordinal);
		return string.Join(",", list.ToArray());
	}

	internal static Dictionary<string, int> ReadRows(string raw)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.Ordinal);
		string[] array = (raw ?? "").Split(new char[1] { ',' });
		foreach (string text in array)
		{
			int num = text.IndexOf('=');
			if (num > 0)
			{
				string text2 = text.Substring(0, num).Trim();
				if (text2.Length > 0 && int.TryParse(text.Substring(num + 1).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) && result >= 0 && result <= 20)
				{
					dictionary[text2] = result;
				}
			}
		}
		return dictionary;
	}

	internal static string WriteRows(Dictionary<string, int> values)
	{
		List<string> list = new List<string>(values.Keys);
		list.Sort(StringComparer.Ordinal);
		List<string> list2 = new List<string>();
		foreach (string item in list)
		{
			if (values[item] > 0)
			{
				list2.Add(item + "=" + values[item].ToString(CultureInfo.InvariantCulture));
			}
		}
		return string.Join(",", list2.ToArray());
	}

	internal static int ChestHeight(int vanilla, int requested, int occupied)
	{
		return Math.Max(Math.Max(1, occupied), (requested > 0) ? Math.Min(20, requested) : vanilla);
	}

	internal static int ChestBaseline(int native, int current, int occupied)
	{
		return Math.Max(1, (current == Math.Max(native, occupied)) ? native : current);
	}

	internal static int DepositChunk(int left, int stackSize, int unit)
	{
		if (left <= 0 || stackSize <= 0 || unit <= 0)
		{
			return 0;
		}
		int num = Math.Min(left, stackSize);
		return num - num % unit;
	}
}
