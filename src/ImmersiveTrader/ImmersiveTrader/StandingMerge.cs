using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ImmersiveTrader;

internal static class StandingMerge
{
	internal const string EpochTag = "@e";

	internal static string Line(string key, int points)
	{
		return key + "\t" + points.ToString(CultureInfo.InvariantCulture);
	}

	internal static string EpochLine(string key, int epoch)
	{
		return "@e\t" + key + "\t" + epoch.ToString(CultureInfo.InvariantCulture);
	}

	private static Standing Get(Dictionary<string, Standing> map, string key)
	{
		if (!map.TryGetValue(key, out Standing value))
		{
			value = (map[key] = new Standing());
		}
		return value;
	}

	internal static Dictionary<string, Standing> Parse(IEnumerable<string> lines, int maximum, ICollection<string>? unknown = null)
	{
		Dictionary<string, Standing> dictionary = new Dictionary<string, Standing>(StringComparer.Ordinal);
		foreach (string line in lines)
		{
			if (string.IsNullOrEmpty(line))
			{
				continue;
			}
			if (line[0] == '@')
			{
				string[] array = line.Split('\t');
				if (array.Length == 3 && array[0] == "@e" && array[1].Length > 0 && int.TryParse(array[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) && result >= 0)
				{
					Standing standing = Get(dictionary, array[1]);
					if (result > standing.Epoch)
					{
						standing.Epoch = result;
					}
				}
				else
				{
					unknown?.Add(line);
				}
			}
			else
			{
				int num = line.IndexOf('\t');
				if (num > 0 && int.TryParse(line.Substring(num + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2))
				{
					Get(dictionary, line.Substring(0, num)).Points = Math.Clamp(result2, 0, maximum);
				}
			}
		}
		return dictionary;
	}

	internal static bool Raise(Dictionary<string, Standing> into, string key, int epoch, int points, int maximum)
	{
		points = Math.Clamp(points, 0, maximum);
		if (epoch < 0)
		{
			return false;
		}
		if (!into.TryGetValue(key, out Standing value))
		{
			into[key] = new Standing
			{
				Epoch = epoch,
				Points = points
			};
			return true;
		}
		if (epoch > value.Epoch)
		{
			value.Epoch = epoch;
			value.Points = points;
			return true;
		}
		if (epoch == value.Epoch && points > value.Points)
		{
			value.Points = points;
			return true;
		}
		return false;
	}

	internal static bool Merge(Dictionary<string, Standing> into, Dictionary<string, Standing> other, int maximum)
	{
		bool result = false;
		foreach (KeyValuePair<string, Standing> item in other)
		{
			if (Raise(into, item.Key, item.Value.Epoch, item.Value.Points, maximum))
			{
				result = true;
			}
		}
		return result;
	}

	internal static List<string> ToLines(Dictionary<string, Standing> map, IEnumerable<string>? unknown = null)
	{
		List<string> list = new List<string>();
		foreach (KeyValuePair<string, Standing> item in map.OrderBy((KeyValuePair<string, Standing> p) => p.Key, StringComparer.Ordinal))
		{
			if (item.Value.Epoch > 0)
			{
				list.Add(EpochLine(item.Key, item.Value.Epoch));
			}
			list.Add(Line(item.Key, item.Value.Points));
		}
		if (unknown != null)
		{
			foreach (string item2 in unknown.Distinct(StringComparer.Ordinal).OrderBy((string l) => l, StringComparer.Ordinal))
			{
				list.Add(item2);
			}
		}
		return list;
	}

	internal static bool Same(string[]? lines, List<string> canonical)
	{
		if (lines != null && lines.Length == canonical.Count)
		{
			return lines.SequenceEqual(canonical, StringComparer.Ordinal);
		}
		return false;
	}
}
