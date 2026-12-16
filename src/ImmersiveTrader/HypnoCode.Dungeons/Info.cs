using System;
using System.Collections.Generic;
using System.Globalization;

namespace HypnoCode.Dungeons;

internal static class Info
{
	internal static Dictionary<string, string> Parse(string info)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		if (string.IsNullOrEmpty(info))
		{
			return dictionary;
		}
		string[] array = info.Split(',');
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length != 0)
			{
				int num = text.IndexOf('=');
				if (num < 0)
				{
					dictionary[text] = "";
				}
				else
				{
					dictionary[text.Substring(0, num).Trim()] = text.Substring(num + 1).Trim();
				}
			}
		}
		return dictionary;
	}

	internal static string Str(Dictionary<string, string> d, string key, string fallback = "")
	{
		if (!d.TryGetValue(key, out var value))
		{
			return fallback;
		}
		return value;
	}

	internal static float Num(Dictionary<string, string> d, string key, float fallback = 0f)
	{
		if (!d.TryGetValue(key, out var value) || !float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return fallback;
		}
		return result;
	}
}
