using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace EpicLoot.QuickConfig;

internal static class WeightTable
{
	internal const float Target = 100f;

	private const float Epsilon = 0.001f;

	internal static List<WeightEntry> FromRows(float[][] rows)
	{
		List<WeightEntry> list = new List<WeightEntry>();
		if (rows == null)
		{
			return list;
		}
		foreach (float[] array in rows)
		{
			if (array != null && array.Length >= 2)
			{
				list.Add(new WeightEntry
				{
					Count = (int)Math.Round(array[0]),
					Weight = array[1]
				});
			}
		}
		return list;
	}

	internal static List<WeightEntry> FromWeights(float[] weights, int length)
	{
		List<WeightEntry> list = new List<WeightEntry>();
		for (int i = 0; i < length; i++)
		{
			list.Add(new WeightEntry
			{
				Count = i,
				Weight = ((weights != null && i < weights.Length) ? weights[i] : 0f)
			});
		}
		return list;
	}

	internal static float[][] ToRows(List<WeightEntry> entries)
	{
		return (from entry in entries
			where entry.Weight > 0f
			orderby entry.Count
			select new float[2] { entry.Count, entry.Weight }).ToArray();
	}

	internal static float[] ToWeights(List<WeightEntry> entries, int length)
	{
		float[] array = new float[length];
		foreach (WeightEntry entry in entries)
		{
			if (entry.Count >= 0 && entry.Count < length)
			{
				array[entry.Count] = entry.Weight;
			}
		}
		return array;
	}

	internal static float Total(List<WeightEntry> entries)
	{
		return entries?.Sum((WeightEntry entry) => entry.Weight) ?? 0f;
	}

	internal static bool IsBalanced(List<WeightEntry> entries)
	{
		return Math.Abs(Total(entries) - 100f) < 0.001f;
	}

	internal static string TotalWarning(List<WeightEntry> entries)
	{
		if (entries == null || entries.Count == 0 || IsBalanced(entries))
		{
			return null;
		}
		return Common.EpicText.Format("mod_epicloot_quick_total", Total(entries).ToString("0.#", CultureInfo.InvariantCulture));
	}

	internal static List<WeightEntry> Clone(List<WeightEntry> entries)
	{
		return entries?.Select((WeightEntry entry) => entry.Clone()).ToList();
	}

	internal static bool Same(List<WeightEntry> a, List<WeightEntry> b)
	{
		if (a == b)
		{
			return true;
		}
		if ((a == null || a.Count == 0) && (b == null || b.Count == 0))
		{
			return true;
		}
		if (a == null || b == null || a.Count != b.Count)
		{
			return false;
		}
		for (int i = 0; i < a.Count; i++)
		{
			if (a[i].Count != b[i].Count || Math.Abs(a[i].Weight - b[i].Weight) > 0.001f)
			{
				return false;
			}
		}
		return true;
	}

	internal static List<WeightEntry> Rebalance(List<WeightEntry> current, List<WeightEntry> baseline)
	{
		List<WeightEntry> list = Clone(current) ?? new List<WeightEntry>();
		if (Total(list) <= 0f || IsBalanced(list))
		{
			return list;
		}
		Dictionary<int, float> before = new Dictionary<int, float>();
		foreach (WeightEntry item in baseline ?? new List<WeightEntry>())
		{
			if (!before.ContainsKey(item.Count))
			{
				before[item.Count] = item.Weight;
			}
		}
		List<WeightEntry> changed = list.Where((WeightEntry entry) => !before.TryGetValue(entry.Count, out var value) || Math.Abs(value - entry.Weight) > 0.001f).ToList();
		List<WeightEntry> list2 = list.Where((WeightEntry entry) => !changed.Contains(entry)).ToList();
		float num = Total(changed);
		float num2 = Total(list2);
		if (num >= 99.999f)
		{
			foreach (WeightEntry item2 in list2)
			{
				item2.Weight = 0f;
			}
			Scale(changed, 100f);
		}
		else if (num2 > 0f)
		{
			Scale(list2, 100f - num);
			RoundInto(list);
		}
		else
		{
			Scale(changed, 100f);
		}
		return list;
	}

	private static void Scale(List<WeightEntry> entries, float target)
	{
		float total = Total(entries);
		if (entries.Count == 0 || total <= 0f)
		{
			return;
		}
		int whole = (int)Math.Round(target);
		double[] exact = entries.Select((WeightEntry entry) => (double)entry.Weight * (double)whole / (double)total).ToArray();
		int[] floors = exact.Select((double value) => (int)Math.Floor(value)).ToArray();
		int val = whole - floors.Sum();
		foreach (int item in (from i in Enumerable.Range(0, entries.Count)
			orderby exact[i] - (double)floors[i] descending
			select i).Take(Math.Max(0, val)))
		{
			floors[item]++;
		}
		for (int num = 0; num < entries.Count; num++)
		{
			entries[num].Weight = floors[num];
		}
	}

	private static void RoundInto(List<WeightEntry> entries)
	{
		if (!entries.All((WeightEntry entry) => Math.Abs((double)entry.Weight - Math.Round(entry.Weight)) < 0.0010000000474974513) || !IsBalanced(entries))
		{
			Scale(entries, 100f);
		}
	}

	internal static string Validate(List<WeightEntry> entries, int minCount, int maxCount, string what)
	{
		if (entries == null || entries.Count == 0 || Total(entries) <= 0f)
		{
			return what + ": at least one weight must be above 0.";
		}
		HashSet<int> hashSet = new HashSet<int>();
		foreach (WeightEntry entry in entries)
		{
			if (entry.Count < minCount || entry.Count > maxCount)
			{
				return (maxCount == int.MaxValue) ? $"{what}: count {entry.Count} must be {minCount} or more." : $"{what}: count {entry.Count} must be between {minCount} and {maxCount}.";
			}
			if (!hashSet.Add(entry.Count))
			{
				return $"{what}: count {entry.Count} is listed twice.";
			}
			if (entry.Weight < 0f)
			{
				return what + ": weights must be 0 or more.";
			}
		}
		return null;
	}

	internal static int NextFreeCount(List<WeightEntry> entries, int minCount, int maxCount)
	{
		HashSet<int> hashSet = new HashSet<int>(entries.Select((WeightEntry entry) => entry.Count));
		for (int num = minCount; num <= maxCount && num - minCount < 1000; num++)
		{
			if (!hashSet.Contains(num))
			{
				return num;
			}
		}
		return -1;
	}
}
