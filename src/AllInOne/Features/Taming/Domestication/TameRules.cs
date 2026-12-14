// Tame list format and defaults from Meldurson's LetMeTameYou 0.1.1.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;

namespace AllInOne.Domestication;

internal sealed partial class TameRules
{
	public string PrefabName { get; set; }
	public bool commandable { get; set; } = true;
	public float tamingTime { get; set; } = 180;
	public float fedDuration { get; set; } = 600;
	public float consumeRange { get; set; } = 2;
	public float consumeSearchInterval { get; set; } = 10;
	public float consumeSearchRange { get; set; } = 10;
	public string consumeItems { get; set; } = "RawMeat";
	public bool hostileToSelf { get; set; }
	public bool procreation { get; set; } = true;
	public bool offspringOverwrite { get; set; }
	public int maxCreatures { get; set; } = 5;
	public float pregnancyChance { get; set; } = 0.5f;
	public float pregnancyDuration { get; set; } = 60;
	public float growTime { get; set; } = 3000;
	public float size { get; set; } = 1;
	public float followDistMulti { get; set; } = 1;
	public string specialGroup { get; set; } = "";
	public string egg { get; set; } = "";
	public string offspringName { get; set; } = "";
	public string offspringPrefab { get; set; } = "";
	public string requiredWorldKeys { get; set; } = "";
	public string trade { get; set; } = "";
	public bool removeTameable { get; set; }

	internal IEnumerable<string> Foods => Split(consumeItems);
	internal IEnumerable<string> Keys => Split(requiredWorldKeys.Replace(':', ','));
	internal Dictionary<string,int> Trades { get; private set; }

	private static IEnumerable<string> Split(string csv) =>
		(csv ?? "").Split(',').Select(x => x.Trim()).Where(x => x.Length > 0);

	internal static Dictionary<string,TameRules> Parse(string overrides)
	{
		var result = Defaults();
		var entries = JsonConvert.DeserializeObject<Dictionary<string,Dictionary<string,string>>>(overrides)
			?? throw new InvalidDataException(Loc.T("TameRules.Taming_rules_must_be_a_JSON_object"));
		if (entries.TryGetValue("*", out var common))
			foreach (var rule in result.Values) rule.Apply(common);
		foreach (var pair in entries)
		{
			if (pair.Key == "*") continue;
			foreach (string name in Split(pair.Key))
			{
				if (!result.TryGetValue(name, out var rule))
				{
					result[name] = rule = new TameRules { PrefabName = name, tamingTime = 180 };
					if (common != null) rule.Apply(common);
				}
				rule.Apply(pair.Value);
			}
		}
		foreach (var rule in result.Values)
		{
			rule.Trades = new Dictionary<string,int>(StringComparer.Ordinal);
			foreach (string offer in Split(rule.trade))
			{
				var parts = offer.Split(':');
				if (parts.Length != 2 || !int.TryParse(parts[1], out int count) || count < 1)
					throw new InvalidDataException(rule.PrefabName + Loc.T("TameRules.Invalid_recruitment_count"));
				rule.Trades.Add(parts[0].Trim(), count);
			}
			if (rule.egg.Length > 0) ValidateEgg(rule.egg);
			if (rule.size <= 0 || rule.consumeSearchInterval <= 0 || rule.maxCreatures < 0 || rule.pregnancyChance > 100)
				throw new InvalidDataException(rule.PrefabName + Loc.T("TameRules.Invalid_taming_parameters"));
		}
		return result;
	}

	private static void ValidateEgg(string egg)
	{
		if (!egg.Contains("(")) return;
		var parts = egg.TrimEnd(')').Split('(');
		if (parts.Length != 2 || !egg.EndsWith(")")) throw new InvalidDataException(Loc.T("TameRules.Invalid_egg_format") + egg);
		var options = parts[1].Split(':');
		static bool Positive(string input) => float.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture,
			out float value) && value > 0 && !float.IsInfinity(value);
		if (options.Length > 3 || !Positive(options[0]) || (options.Length == 3 && !Positive(options[2])))
			throw new InvalidDataException(Loc.T("TameRules.Invalid_hatch_time_or_egg_size") + egg);
	}

	private void Apply(Dictionary<string,string> fields)
	{
		foreach (var field in fields)
		{
			var prop = typeof(TameRules).GetProperty(field.Key, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
			if (prop == null || prop.Name == nameof(PrefabName)) throw new InvalidDataException(Loc.T("TameRules.Unknown_taming_parameter") + field.Key);
			var value = Convert.ChangeType(field.Value?.Trim() ?? "", prop.PropertyType, CultureInfo.InvariantCulture);
			if (value is float n && (float.IsNaN(n) || float.IsInfinity(n) || n < 0))
				throw new InvalidDataException(field.Key + Loc.T("TameRules.Invalid_value"));
			prop.SetValue(this, value);
		}
	}
}
