using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;
using YamlDotNet.Serialization;

namespace LocalizationManager;

[PublicAPI]
public class Localizer
{
	private static readonly Dictionary<string, Dictionary<string, Func<string>>> PlaceholderProcessors;
	private static readonly Dictionary<string, Dictionary<string, string>> loadedTexts;
	private static readonly ConditionalWeakTable<Localization, string> localizationLanguage;
	private static readonly List<WeakReference<Localization>> localizationObjects;
	private static readonly List<BaseUnityPlugin> Plugins = new();
	private static readonly string[] fileExtensions;
	private static void UpdatePlaceholderText(Localization localization, string key)
	{
		if (!localizationLanguage.TryGetValue(localization, out var value) || !loadedTexts.TryGetValue(value, out var value2) || !value2.TryGetValue(key, out var value3))
		{
			return;
		}
		if (PlaceholderProcessors.TryGetValue(key, out var value4))
		{
			value3 = value4.Aggregate(value3, (string current, KeyValuePair<string, Func<string>> kv) => current.Replace("{" + kv.Key + "}", kv.Value()));
		}
		localization.AddWord(key, value3);
	}

	public static void AddPlaceholder<T>(string key, string placeholder, ConfigEntry<T> config, Func<T, string> convertConfigValue = null)
	{
		if (convertConfigValue == null)
		{
			convertConfigValue = (T val) => val.ToString();
		}
		if (!PlaceholderProcessors.ContainsKey(key))
		{
			PlaceholderProcessors[key] = new Dictionary<string, Func<string>>();
		}
		config.SettingChanged += (object _, EventArgs _) =>
		{
			UpdatePlaceholder();
		};
		if (loadedTexts.ContainsKey(Localization.instance.GetSelectedLanguage()))
		{
			UpdatePlaceholder();
		}
		void UpdatePlaceholder()
		{
			PlaceholderProcessors[key][placeholder] = () => convertConfigValue(config.Value);
			UpdatePlaceholderText(Localization.instance, key);
		}
	}

	public static void AddText(string key, string text)
	{
		List<WeakReference<Localization>> list = new List<WeakReference<Localization>>();
		foreach (WeakReference<Localization> localizationObject in localizationObjects)
		{
			if (localizationObject.TryGetTarget(out var target))
			{
				if (localizationLanguage.TryGetValue(target, out var value) && loadedTexts.TryGetValue(value, out var value2) && !target.m_translations.ContainsKey(key))
				{
					value2[key] = text;
					target.AddWord(key, text);
				}
			}
			else
			{
				list.Add(localizationObject);
			}
		}
		foreach (WeakReference<Localization> item in list)
		{
			localizationObjects.Remove(item);
		}
	}

	public static void Load(BaseUnityPlugin owner)
	{
		if (!Plugins.Contains(owner)) Plugins.Add(owner);
		ValheimCommon_LoadLocalization(Localization.instance, Localization.instance.GetSelectedLanguage());
	}

	private static void MergeTranslation(Dictionary<string, string> destination, string data, string source)
	{
		try
		{
			Dictionary<string, string> dictionary = new DeserializerBuilder().IgnoreFields().Build().Deserialize<Dictionary<string, string>>(data);
			if (dictionary == null)
			{
				return;
			}
			foreach (KeyValuePair<string, string> item in dictionary)
			{
				destination[item.Key] = item.Value;
			}
		}
		catch (Exception arg)
		{
			Debug.LogError($"Localization failed to parse {source}: {arg}");
		}
	}

	private static string ReadEmbeddedTranslation(Assembly executingAssembly, string name)
	{
		string[] manifestResourceNames = executingAssembly.GetManifestResourceNames();
		string[] array = fileExtensions;
		foreach (string text in array)
		{
			string suffix = "." + name + text;
			string[] array2 = manifestResourceNames.Where((string resource) => resource.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) && (resource.IndexOf(".translations.", StringComparison.OrdinalIgnoreCase) >= 0 || resource.StartsWith("translations.", StringComparison.OrdinalIgnoreCase))).ToArray();
			if (array2.Length > 1)
			{
				Debug.LogWarning("Multiple embedded localization resources for " + name + text + ": " + string.Join(", ", array2));
			}
			if (array2.Length == 0)
			{
				continue;
			}
			using Stream stream = ValheimCommon.EmbeddedFiles.Open(executingAssembly, array2[0]);
			if (stream == null)
			{
				continue;
			}
			using StreamReader streamReader = new StreamReader(stream, Encoding.UTF8);
			return streamReader.ReadToEnd();
		}
		return null;
	}

	private static Dictionary<string, string> FindExternalTranslations(BaseUnityPlugin plugin)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		string text = plugin.Info.Metadata.Name + ".";
		foreach (string item in from f in Directory.GetFiles(Path.GetDirectoryName(Paths.PluginPath), plugin.Info.Metadata.Name + ".*", SearchOption.AllDirectories)
			where fileExtensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase)
			select f)
		{
			string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(item);
			if (!fileNameWithoutExtension.StartsWith(text, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			string text2 = fileNameWithoutExtension.Substring(text.Length);
			if (!string.IsNullOrWhiteSpace(text2))
			{
				if (!dictionary.ContainsKey(text2))
				{
					dictionary.Add(text2, item);
					continue;
				}
				Debug.LogWarning("Duplicate localization for " + plugin.Info.Metadata.Name + ", " + text2 + ": " + item);
			}
		}
		return dictionary;
	}

	[HarmonyPostfix]
	private static void ValheimCommon_LoadLocalization(Localization __instance, string language)
	{
		if (!localizationLanguage.Remove(__instance))
		{
			localizationObjects.Add(new WeakReference<Localization>(__instance));
		}
		localizationLanguage.Add(__instance, language);
		Dictionary<string, string> texts = new Dictionary<string, string>();
		MergeTranslation(texts, ReadEmbeddedTranslation(typeof(Localizer).Assembly, "English.Shared"), "English.Shared");
		if (ValheimCommon.Language.IsChinese(language))
			MergeTranslation(texts, ReadEmbeddedTranslation(typeof(Localizer).Assembly, "Chinese.Shared"), "Chinese.Shared");
		foreach (var owner in Plugins)
			MergePlugin(owner, language, texts);
		loadedTexts[language] = texts;
		foreach (string key in texts.Keys)
		{
			UpdatePlaceholderText(__instance, key);
		}
		// LoadCSV runs inside the Localization constructor. Calling the lazy
		// instance getter here can recursively construct another singleton.
		if (__instance == Localization.m_instance) ValheimCommon.ConfigLabels.Apply(language);
	}

	private static void MergePlugin(BaseUnityPlugin plugin, string language, Dictionary<string, string> texts)
	{
		MergeEmbedded("English", required: true);
		if (ValheimCommon.Language.IsChinese(language)) MergeEmbedded("Chinese", required: true);
		Dictionary<string, string> dictionary = FindExternalTranslations(plugin);
		string value2;
		if (dictionary.TryGetValue(ValheimCommon.Language.IsChinese(language) ? "Chinese" : "English", out var value))
		{
			MergeTranslation(texts, File.ReadAllText(value), value);
		}
		else if (dictionary.TryGetValue("English", out value2))
		{
			MergeTranslation(texts, File.ReadAllText(value2), value2);
		}
		void MergeEmbedded(string name, bool required = false)
		{
			string text = ReadEmbeddedTranslation(plugin.GetType().Assembly, name);
			if (text != null)
			{
				MergeTranslation(texts, text, "embedded " + name);
			}
			else if (required)
			{
				throw new Exception("Missing required embedded localization translations." + name + ".yml (or .json) in " + plugin.Info.Metadata.Name);
			}
		}
	}

	static Localizer()
	{
		PlaceholderProcessors = new Dictionary<string, Dictionary<string, Func<string>>>();
		loadedTexts = new Dictionary<string, Dictionary<string, string>>();
		localizationLanguage = new ConditionalWeakTable<Localization, string>();
		localizationObjects = new List<WeakReference<Localization>>();
		fileExtensions = new string[2] { ".json", ".yml" };
		new Harmony("org.bepinex.helpers.LocalizationManager").Patch(AccessTools.DeclaredMethod(typeof(Localization), "LoadCSV"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Localizer), nameof(ValheimCommon_LoadLocalization))));
	}

	public static byte[] ReadEmbeddedFileBytes(string resourceFileName, Assembly containingAssembly = null)
	{
		using MemoryStream memoryStream = new MemoryStream();
		if ((object)containingAssembly == null)
		{
			containingAssembly = Assembly.GetCallingAssembly();
		}
		string text = containingAssembly.GetManifestResourceNames().FirstOrDefault((string str) => str.EndsWith(resourceFileName, StringComparison.Ordinal));
		if (text != null)
		{
			containingAssembly.GetManifestResourceStream(text)?.CopyTo(memoryStream);
		}
		return (memoryStream.Length == 0L) ? null : memoryStream.ToArray();
	}
}
