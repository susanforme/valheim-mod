using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using YamlDotNet.Serialization;

namespace AllInOne.Logistics;

// Original Azumatt.AzuAutoStore.yml schema. Only field names are case-insensitive.
// An override names an individual prefab and wins over both group and direct exclusions.
internal sealed class GroundRules
{
	internal static bool DelayElapsed(long spawn, long now, float seconds, bool playerDrop) =>
		spawn > 0 && now >= spawn &&
		now - spawn >= TimeSpan.TicksPerSecond * (double)seconds * (playerDrop ? 10 : 1);

	private sealed class Rule
	{
		internal float? Range;
		internal readonly HashSet<string> Exclude = new(StringComparer.Ordinal);
		internal readonly HashSet<string> Overrides = new(StringComparer.Ordinal);
	}

	private readonly Dictionary<string, Rule> boxes = new(StringComparer.Ordinal);
	private readonly Dictionary<string, HashSet<string>> groups = new(StringComparer.Ordinal);
	internal float MaxRange { get; private set; }

	// Synchronize validated rules only. Comments, paths and malformed server
	// configuration must never be broadcast to other players.
	internal static string Snapshot(string yaml)
	{
		Parse(yaml, out var data);
		string result = new SerializerBuilder().Build().Serialize(data);
		if (result.Length > 262144) throw new InvalidDataException();
		return result;
	}

	internal static GroundRules Parse(string yaml) => Parse(yaml, out _);

	private static GroundRules Parse(string yaml, out Dictionary<object, object> data)
	{
		if (string.IsNullOrWhiteSpace(yaml) || yaml.Length > 262144) throw new InvalidDataException();
		data = new DeserializerBuilder().WithDuplicateKeyChecking().Build().Deserialize<Dictionary<object, object>>(yaml);
		if (data == null) throw new InvalidDataException();
		var result = new GroundRules();
		foreach (var pair in data)
		{
			string name = Key(pair.Key);
			if (pair.Value is not Dictionary<object, object> fields) throw new InvalidDataException(name);
			if (name == "groups")
			{
				foreach (var group in fields)
				{
					var members = new HashSet<string>(StringComparer.Ordinal);
					ReadList(group.Value, members);
					result.groups.Add(Key(group.Key), members);
				}
				continue;
			}
			var rule = new Rule();
			var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (var field in fields)
			{
				string key = Key(field.Key);
				if (!seen.Add(key)) throw new InvalidDataException(name);
				switch (key.ToLowerInvariant())
				{
					case "range":
						if (field.Value is not string raw || !float.TryParse(raw, NumberStyles.Float,
							CultureInfo.InvariantCulture, out var radius) || !(radius >= 0 && radius <= 50))
							throw new InvalidDataException(name);
						rule.Range = radius;
						result.MaxRange = Math.Max(result.MaxRange, radius);
						break;
					case "exclude": ReadList(field.Value, rule.Exclude); break;
					case "includeoverride": ReadList(field.Value, rule.Overrides); break;
					default: throw new InvalidDataException(key);
				}
			}
			result.boxes.Add(name, rule);
		}
		return result;
	}

	private static string Key(object value) =>
		value is string text && !string.IsNullOrWhiteSpace(text) ? text : throw new InvalidDataException();

	private static void ReadList(object value, HashSet<string> items)
	{
		if (value is not List<object> list) throw new InvalidDataException();
		foreach (var item in list) items.Add(Key(item));
	}

	internal float Range(string box, float fallback) =>
		boxes.TryGetValue(box, out var rule) ? rule.Range ?? fallback : fallback;

	internal bool Allows(string box, string prefab, Func<string, bool> builtin)
	{
		if (!boxes.TryGetValue(box, out var rule) || rule.Overrides.Contains(prefab)) return true;
		if (rule.Exclude.Contains("All") || rule.Exclude.Contains(prefab)) return false;
		foreach (var name in rule.Exclude)
			if (groups.TryGetValue(name, out var members) ? members.Contains(prefab) : builtin(name)) return false;
		return true;
	}
}
