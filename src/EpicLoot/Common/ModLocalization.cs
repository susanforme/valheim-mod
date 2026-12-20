using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx;
using Jotunn.Entities;
using Jotunn.Managers;
using SimpleJson;

namespace Common;

public static class ModLocalization
{
	public static string LocalizationFolder = "Localizations";

	public static void AddLocalizations(Assembly assembly = null)
	{
		if (assembly == null)
		{
			assembly = Assembly.GetExecutingAssembly();
		}
		CustomLocalization customLocalization = (ModContext.Localization = ModContext.Localization ?? Jotunn.Managers.LocalizationManager.Instance.GetLocalization());
		string text = Path.Combine(Paths.ConfigPath, ModContext.ConfigFolder ?? assembly.GetName().Name, LocalizationFolder);
		Directory.CreateDirectory(text);
		string[] manifestResourceNames = assembly.GetManifestResourceNames();
		foreach (string text2 in manifestResourceNames)
		{
			if (text2.IndexOf(LocalizationFolder, StringComparison.OrdinalIgnoreCase) < 0 || !text2.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			string text3 = LanguageFromResourceName(text2);
			if (string.IsNullOrEmpty(text3))
			{
				ModLogger.LogWarning("Could not derive a language name from '" + text2 + "', skipping.");
				continue;
			}
			string text4 = Regex.Replace(ReadEmbeddedResourceFile(text2, assembly), "\\/\\/.*", "");
			string text5 = Path.Combine(text, text3 + ".json");
			string text6 = text4;
			if (File.Exists(text5))
			{
				try
				{
					Dictionary<string, string> shipped = global::SimpleJson.SimpleJson.DeserializeObject<Dictionary<string, string>>(text4);
					Dictionary<string, string> dictionary = global::SimpleJson.SimpleJson.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(text5));
					ReconcileKeys(shipped, dictionary);
					text6 = global::SimpleJson.SimpleJson.SerializeObject(dictionary);
				}
				catch (Exception ex)
				{
					ModLogger.LogWarning("Could not merge '" + text5 + "' (" + ex.Message + "); replacing it with the shipped localization.");
					text6 = text4;
				}
			}
			File.WriteAllText(text5, text6);
			customLocalization.AddJsonFile(text3, text6);
			ModLogger.LogDebug("Added localization '" + text3 + "' from " + text2);
		}
	}

	private static string LanguageFromResourceName(string embeddedResource)
	{
		return embeddedResource.Substring(0, embeddedResource.Length - ".json".Length).Split(new char[1] { '.' }).LastOrDefault();
	}

	private static void ReconcileKeys(Dictionary<string, string> shipped, Dictionary<string, string> onDisk)
	{
		List<string> list = onDisk.Keys.Where((string key) => !shipped.ContainsKey(key)).ToList();
		foreach (KeyValuePair<string, string> item in shipped)
		{
			if (!onDisk.ContainsKey(item.Key))
			{
				ModLogger.LogDebug("Adding missing localization key " + item.Key);
				onDisk.Add(item.Key, item.Value);
			}
		}
		if (list.Count <= 0)
		{
			return;
		}
		ModLogger.LogDebug("Removing extra keys " + string.Join(",", list.ToArray()) + ".");
		foreach (string item2 in list)
		{
			onDisk.Remove(item2);
		}
	}

	private static string ReadEmbeddedResourceFile(string filename, Assembly assembly)
	{
		using Stream stream = assembly.GetManifestResourceStream(filename);
		using StreamReader streamReader = new StreamReader(stream);
		return streamReader.ReadToEnd();
	}
}
