using System.Collections.Generic;
using HarmonyLib;
using JetBrains.Annotations;

namespace ValheimCommon;

[PublicAPI]
public class LocalizeKey
{
	private static readonly List<LocalizeKey> keys = new List<LocalizeKey>();
	public readonly string Key;
	public readonly Dictionary<string, string> Localizations = new Dictionary<string, string>();
	public LocalizeKey(string key)
	{
		Key = key.Replace("$", "");
		keys.Add(this);
	}

	public void Alias(string alias)
	{
		Localizations.Clear();
		if (!alias.Contains("$"))
		{
			alias = "$" + alias;
		}
		Localizations["alias"] = alias;
		Localization.instance.AddWord(Key, Localization.instance.Localize(alias));
	}

	public LocalizeKey English(string key)
	{
		return addForLang("English", key);
	}

	public LocalizeKey Chinese(string key)
	{
		return addForLang("Chinese", key);
	}

	private LocalizeKey addForLang(string lang, string value)
	{
		Localizations[lang] = value;
		if ((Language.Chinese ? "Chinese" : "English") == lang)
		{
			Localization.instance.AddWord(Key, value);
		}
		else if (lang == "English" && !Localization.instance.m_translations.ContainsKey(Key))
		{
			Localization.instance.AddWord(Key, value);
		}
		return this;
	}

	[HarmonyPriority(300)]
	internal static void AddLocalizedKeys(Localization __instance, string language)
	{
		language = Language.IsChinese(language) ? "Chinese" : "English";
		foreach (LocalizeKey key in keys)
		{
			string value2;
			if (key.Localizations.TryGetValue(language, out var value) || key.Localizations.TryGetValue("English", out value))
			{
				__instance.AddWord(key.Key, value);
			}
			else if (key.Localizations.TryGetValue("alias", out value2))
			{
				__instance.AddWord(key.Key, __instance.Localize(value2));
			}
		}
	}
}
