using System;
using System.Collections.Generic;

namespace AllInOne;

// Compile once per setting change. The original syntax treats a leading star
// as a suffix rule, even when the pattern also ends in a star.
internal sealed class CompassFilter
{
	private enum Match { Exact, Prefix, Suffix }
	private (Match Kind, string Text)[] patterns = Array.Empty<(Match, string)>();

	internal void Load(string value)
	{
		var parts = value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
		var result = new (Match, string)[parts.Length];
		for (int i = 0; i < parts.Length; ++i)
		{
			string key = parts[i].Trim();
			result[i] = key.StartsWith("*", StringComparison.Ordinal) ? (Match.Suffix, key.Substring(1)) :
				key.EndsWith("*", StringComparison.Ordinal) ? (Match.Prefix, key.Substring(0, key.Length - 1)) :
				(Match.Exact, key);
		}
		patterns = result;
	}

	internal bool Matches(string text)
	{
		if (string.IsNullOrEmpty(text)) return false;
		foreach (var pattern in patterns)
		{
			const StringComparison ignoreCase = StringComparison.OrdinalIgnoreCase;
			bool matched = pattern.Kind switch
			{
				Match.Prefix => text.StartsWith(pattern.Text, ignoreCase),
				Match.Suffix => text.EndsWith(pattern.Text, ignoreCase),
				_ => text.Equals(pattern.Text, ignoreCase)
			};
			if (matched) return true;
		}
		return false;
	}
}

internal static class CompassPins
{
	// Preserve enum names for filters. Never grow the table with IDs from other mods.
	private static readonly Dictionary<int, string> TypeNames = new();

	static CompassPins()
	{
		foreach (Minimap.PinType type in Enum.GetValues(typeof(Minimap.PinType)))
			TypeNames[(int)type] = type.ToString();
	}

	internal static string TypeName(Minimap.PinType type) =>
		TypeNames.TryGetValue((int)type, out string name) ? name : type.ToString();

	// Minimap.AddPin also adds players, locations, shouts and pings to m_pins.
	// Keep secondary lists for mod-only pins, but visit a shared reference once.
	private static readonly HashSet<Minimap.PinData> Seen = new();
	internal static bool FirstVisit(Minimap.PinData pin) => Seen.Add(pin);
	internal static void EndScan() => Seen.Clear();
	internal static void Reset()
	{
		Seen.Clear();
		Seen.TrimExcess();
	}
}
