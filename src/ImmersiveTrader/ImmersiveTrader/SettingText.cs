using BepInEx.Configuration;
using HarmonyLib;

namespace ImmersiveTrader;

// Display labels only. ConfigDefinition and the values passed to Jotunn stay in English.
[HarmonyPatch(typeof(Localization), "SetupLanguage")]
internal static class SettingText
{
	private static string Localized(string key, string fallback)
	{
		if (!Tr.Chinese) return fallback;
		string value = Tr.T(key);
		return value == key ? Tr.T(fallback) : value;
	}

	internal static string Section(string title) => Localized("section::" + title, title);

	private static string Key(ConfigEntryBase entry) => "config::" + entry.Definition.Section + "::" + entry.Definition.Key;

	internal static string Name(ConfigEntryBase entry) => Localized(Key(entry), entry.Definition.Key);
	internal static string Value(ConfigEntryBase entry, string value) => Localized(Key(entry) + "::" + value, value);

	private static void Postfix()
	{
		if (Plugin.SettingsFile != null) Refresh(Plugin.SettingsFile);
	}

	internal static void Refresh(ConfigFile config)
	{
		foreach (var pair in config)
		{
			var entry = pair.Value;
			foreach (var tag in entry.Description?.Tags ?? System.Array.Empty<object>())
			{
				if (tag is not ConfigurationManagerAttributes label) continue;
				if (label.Category != string.Empty)
					label.Category = Section(pair.Key.Section == "Config manager headers" ? pair.Key.Key : pair.Key.Section);
				label.DispName = Name(entry);
				label.Description = Tr.T(entry.Description.Description);
			}
		}
	}
}
