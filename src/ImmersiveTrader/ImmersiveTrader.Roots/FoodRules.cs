using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace ImmersiveTrader.Roots;

internal static class FoodRules
{
	internal static float ExtraSeconds(int tier)
	{
		return (float)(4 + Math.Max(1, Math.Min(3, tier))) * 60f;
	}

	internal static float Percent(int tier)
	{
		if (tier > 1)
		{
			return 0.02f;
		}
		return 0.01f;
	}

	internal static int HealthTick(int tier)
	{
		return Math.Max(1, Math.Min(3, tier));
	}

	internal static string TierLabel(int tier)
	{
		if (tier > 1)
		{
			if (tier != 2)
			{
				return Tr.N("Best");
			}
			return Tr.N("Fine");
		}
		return Tr.N("Poor");
	}

	internal static float Percent(IEnumerable<KeyValuePair<string, int>> sourceTiers)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		foreach (KeyValuePair<string, int> sourceTier in sourceTiers)
		{
			if (!dictionary.TryGetValue(sourceTier.Key, out var value) || sourceTier.Value > value)
			{
				dictionary[sourceTier.Key] = sourceTier.Value;
			}
		}
		return dictionary.Values.OrderByDescending((int t) => t).Take(3).Sum((int t) => Percent(t));
	}

	internal static float Reduce(float current, float basis, float percent)
	{
		return Math.Max(0f, current - basis * Math.Max(0f, percent));
	}

	internal static float Multiplier(float percent, bool increase = false)
	{
		return 1f + (increase ? 1f : (-1f)) * Math.Max(0f, percent);
	}

	internal static string Attribute(string attribute, int tier)
	{
		return Regex.Replace(Tr.T(attribute), "1%", Math.Round(Percent(tier) * 100f) + "%");
	}

	internal static string Tooltip(string text, string duration, string attribute, int tier = 1)
	{
		string mark = "<color=#FF0000>+" + (4 + Math.Max(1, Math.Min(3, tier))) + "min</color>";
		if (text.Contains(mark))
		{
			return text;
		}
		return Regex.Replace(text, "(\\$item_food_duration:\\s*<color=orange>)[^<]*(</color>)", (Match m) => m.Groups[1].Value + duration + m.Groups[2].Value + " " + mark + "\n<color=#FF0000>" + Attribute(attribute, tier) + "</color>");
	}
}
