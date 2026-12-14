using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AllInOne.Domestication;
using Newtonsoft.Json;
using YamlDotNet.Serialization;

namespace AllInOne;

// LetMeTameYou 0.1.1 applied group_Default, then the named groups left to right,
// then per-prefab fields. Flatten once so clients receive the same validated JSON.
internal static class LegacyTameList
{
	internal static string Read(string directory)
	{
		var paths = Directory.GetFiles(directory, "LetMeTameYou_*.yml");
		if (paths.Length == 0) return null;
		var parser = new DeserializerBuilder().WithDuplicateKeyChecking().Build();
		var rows = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
		foreach (string path in paths.OrderBy(path => path, StringComparer.Ordinal))
		{
			using var stream = File.OpenText(path);
			var entries = parser.Deserialize<Dictionary<string, Dictionary<string, string>>>(stream);
			if (entries == null) throw new InvalidDataException(Path.GetFileName(path));
			foreach (var entry in entries) rows.Add(entry.Key, entry.Value ?? new());
		}

		var result = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
		var seen = new HashSet<string>(StringComparer.Ordinal);
		foreach (var row in rows)
		{
			if (row.Key.StartsWith("group_", StringComparison.Ordinal)) continue;
			var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			if (rows.TryGetValue("group_Default", out var common)) Apply(common);
			if (row.Value.TryGetValue("groups", out string groups))
				foreach (var name in Split(groups)) Apply(rows["group_" + name]);
			Apply(row.Value);
			// Keep shared rows compact on disk and on the wire. Overlapping rows
			// are ambiguous even when their comma-separated keys differ.
			var ids = Split(row.Key).ToArray();
			if (ids.Length == 0 || ids.Any(id => !seen.Add(id))) throw new InvalidDataException();
			result.Add(string.Join(",", ids), fields);

			void Apply(Dictionary<string, string> values)
			{
				foreach (var pair in values)
					if (pair.Key != "groups") fields[pair.Key] = pair.Value ?? "";
			}
		}
		if (result.Count == 0) throw new InvalidDataException();
		string json = JsonConvert.SerializeObject(result);
		TameRules.Parse(json);
		return json;
	}

	private static IEnumerable<string> Split(string list) =>
		(list ?? "").Split(',').Select(value => value.Trim()).Where(value => value.Length != 0);
}
