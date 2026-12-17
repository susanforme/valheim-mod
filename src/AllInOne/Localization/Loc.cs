global using Loc = AllInOne.Loc;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using HarmonyLib;
using Newtonsoft.Json;

namespace AllInOne;

// Valheim tokens keep their original names for prefabs, asset bundles and other mods.
[HarmonyPatch(typeof(Localization), "SetupLanguage")]
internal static class Loc
{
	private const string TokenPrefix = "token.";
	private static readonly Dictionary<string, string> English = Read("en");
	private static readonly Dictionary<string, string> Chinese = Read("zh");
	private static Dictionary<string, string> current = English;
	private static Localization installed;
	private static float nextLanguageCheck;
	internal static string CurrentLanguage { get; private set; } = "English";
	internal static int Revision { get; private set; }
	internal static event Action Changed;

	private static Dictionary<string, string> Read(string code)
	{
		using var stream = typeof(Loc).Assembly.GetManifestResourceStream($"AllInOne.Localization.{code}.json")
			?? throw new MissingMemberException($"AllInOne.Localization.{code}.json");
		using var reader = new StreamReader(stream);
		return JsonConvert.DeserializeObject<Dictionary<string, string>>(reader.ReadToEnd());
	}

	// Original English skill aliases are also accepted by old skill console commands.
	internal static string EnglishId(string key, string fallback) => English.TryGetValue(key, out var value) ? value : fallback;

	internal static string GameText(string token)
	{
		string key = TokenPrefix + token.TrimStart('$');
		return English.ContainsKey(key) ? T(key) : global::Localization.instance?.Localize(token) ?? token;
	}

	internal static string T(string key) =>
		current.TryGetValue(key, out var value) ? value :
		English.TryGetValue(key, out var fallback) ? fallback : key;

	internal static string T(string key, params object[] args)
	{
		try { return string.Format(T(key), args); }
		catch (FormatException)
		{
			AllInOnePlugin.Log?.LogWarning(string.Format("Invalid translation format: {0}", key));
			if (English.TryGetValue(key, out var fallback))
				try { return string.Format(fallback, args); } catch (FormatException) { }
			return key;
		}
	}

	// Use only embedded single-line comments when generating a gameplay YAML file.
	internal static string Comment(string key) => (CurrentLanguage == "Chinese" ? Chinese : English)[key]
		.Replace('\r', ' ').Replace('\n', ' ');

	// Local dropdowns in older configs stored display text. Keep the selected option
	// when switching languages, without touching synchronized settings.
	internal static string TranslateChoice(string saved, string[] choices)
	{
		foreach (var pair in English)
			if ((pair.Value == saved || Chinese[pair.Key] == saved) && Array.IndexOf(choices, T(pair.Key)) >= 0)
				return T(pair.Key);
		return saved;
	}

	internal static string PieceName(string token) =>
		string.IsNullOrEmpty(token) ? "" : token[0] == '$' ? T(TokenPrefix + token.Substring(1)) : token;

	// Called before the first configuration binding. Headless startup never accesses client preferences.
	internal static void Init(bool dedicated)
	{
		// Do not construct Valheim's CSV loader before game startup.
		if (!dedicated) Apply(null, UnityEngine.PlayerPrefs.GetString("language", "English"));
	}

	private static string Normalize(string language) => language is "Chinese" or "Chinese_Trad" ? "Chinese" : "English";

	internal static void Poll()
	{
		var game = Localization.instance;
		if (game == null || (game == installed && UnityEngine.Time.unscaledTime < nextLanguageCheck)) return;
		nextLanguageCheck = UnityEngine.Time.unscaledTime + 1f;
		var selected = game.GetSelectedLanguage();
		if (game != installed || Normalize(selected) != CurrentLanguage) Apply(game, selected);
	}

	internal static void Reload()
	{
		var game = Localization.instance;
		Apply(game, game?.GetSelectedLanguage() ?? UnityEngine.PlayerPrefs.GetString("language", "English"));
	}

	[HarmonyPostfix, HarmonyPriority(Priority.Last)]
	private static void Setup(Localization __instance, Localization ___m_instance, string __0)
	{
		if (__instance == ___m_instance) Apply(__instance, __0);
	}

	// Some UI paths let Valheim or the calling module perform the final substitution.
	private static IEnumerable<string> Placeholders(string text) =>
		Regex.Matches(text, @"\{\d+[^}]*\}|\$\d+|\$[A-Za-z][A-Za-z0-9_]*").Cast<Match>()
			.Select(match => match.Value).Distinct().OrderBy(value => value, StringComparer.Ordinal);

	private static void Apply(Localization game, string language)
	{
		CurrentLanguage = Normalize(language);
		bool chinese = CurrentLanguage == "Chinese";
		current = chinese ? Chinese : English;
		string path = DataPaths.LanguageFile(chinese ? "zh" : "en");
		try
		{
			if (File.Exists(path))
			{
				var overrides = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(path));
				if (overrides != null)
				{
					current = new Dictionary<string, string>(current, StringComparer.Ordinal);
					foreach (var entry in overrides)
					{
						if (!English.TryGetValue(entry.Key, out string original) || string.IsNullOrWhiteSpace(entry.Value)) continue;
						if (Placeholders(original).SequenceEqual(Placeholders(entry.Value)))
							current[entry.Key] = entry.Value;
						else
							AllInOnePlugin.Log?.LogWarning(string.Format("Invalid translation format: {0}", entry.Key));
					}
				}
			}
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
		{
			AllInOnePlugin.Log?.LogWarning(string.Format("Could not read language file: {0}", e.Message));
		}

		installed = game;
		Revision++;
		if (game == null) return;
		foreach (string key in English.Keys)
			if (key.StartsWith(TokenPrefix, StringComparison.Ordinal))
				game.AddWord(key.Substring(TokenPrefix.Length), T(key));
		Changed?.Invoke();
	}
}

// Attribute arguments must be constants. Resolve the label when ConfigurationManager reads it.
internal sealed class LocalizedDescriptionAttribute(string key) : DescriptionAttribute
{
	public override string Description => Loc.T(key);
}
