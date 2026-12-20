using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ValheimCommon;

namespace Common;

internal static class EpicText
{
	private static readonly Dictionary<string, string> Labels =
		EmbeddedFiles.ReadWords(typeof(EpicText).Assembly, "ConfigLabels.zh.yml");
	private static readonly Dictionary<string, string> Names = new();
	private static readonly List<Action<bool>> Updates = new();

	internal static string Word(string key) => Localization.instance?.Localize("$" + key) ?? "$" + key;
	internal static string Format(string key, params object[] values) => string.Format(Word(key), values);

	internal static string Display(string source)
	{
		if (string.IsNullOrEmpty(source) || !Language.Chinese) return source;
		if (Names.TryGetValue(source, out var name)) return name;
		return Labels.TryGetValue("UI::" + source, out var text) ? text : source;
	}

	// Jötunn keeps the admin lock and the custom drawer on this same tag.
	// Only its display fields may change with the local player's language.
	internal static void Register(ConfigFile config)
	{
		foreach (var pair in config)
		{
			var definition = pair.Key;
			var tag = ConfigDrawHelpers.GetAttributes(pair.Value);
			if (tag == null) continue;
			var key = definition.Section + "::" + definition.Key;
			if (!Labels.TryGetValue(key, out var name)) continue;
			Names[definition.Key] = name;
			var original = (tag.Category, tag.DispName, tag.Description);
			Labels.TryGetValue(tag.Category ?? definition.Section, out var category);
			Labels.TryGetValue(key + ".Description", out var description);
			Updates.Add(zh =>
			{
				tag.Category = zh ? category ?? original.Category : original.Category;
				tag.DispName = zh ? name : original.DispName;
				tag.Description = zh ? description ?? original.Description : original.Description;
			});
		}
		Localization.OnLanguageChange += Refresh;
		Refresh();
	}

	private static void Refresh()
	{
		bool chinese = Language.Chinese;
		foreach (var update in Updates) update(chinese);
	}

	internal static void Unregister()
	{
		Localization.OnLanguageChange -= Refresh;
		Updates.Clear();
		Names.Clear();
	}
}
