using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx.Bootstrap;
using BepInEx.Configuration;

namespace ValheimCN;

internal static class ConfigLocalizer
{
	internal static readonly Regex Cjk = new Regex("[一-鿿]", RegexOptions.Compiled);

	private static readonly Dictionary<ModDictionary, int> Pending = new Dictionary<ModDictionary, int>();

	private static readonly List<ModDictionary> Buffer = new List<ModDictionary>(8);

	private const int PendingTimeoutMs = 60000;

	private static readonly Dictionary<string, Dictionary<string, string>> PristineDescByPath = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

	internal static bool Enabled => LocEngine.ConfigUiEnabled;

	internal static string PristineDescriptionFor(string guid, string section, string key)
	{
		if (string.IsNullOrEmpty(guid) || string.IsNullOrEmpty(section) || string.IsNullOrEmpty(key))
		{
			return null;
		}
		try
		{
			if (!PristineDescByPath.TryGetValue(guid, out var value) || value == null)
			{
				return null;
			}
			string value2;
			return value.TryGetValue(section + "::" + key, out value2) ? value2 : null;
		}
		catch (Exception)
		{
			return null;
		}
	}

	internal static void RequestAll()
	{
		IList<ModDictionary> dictionaries = LocEngine.Dictionaries;
		for (int i = 0; i < dictionaries.Count; i++)
		{
			RequestFor(dictionaries[i]);
		}
	}

	internal static void RequestFor(ModDictionary d)
	{
		if (d != null && Enabled)
		{
			if (Pending.Count > 128)
			{
				Pending.Clear();
			}
			Pending[d] = Environment.TickCount;
		}
	}

	internal static void Drain()
	{
		if (Pending.Count == 0)
		{
			return;
		}
		if (!Enabled)
		{
			Pending.Clear();
			return;
		}
		Buffer.Clear();
		foreach (KeyValuePair<ModDictionary, int> item in Pending)
		{
			Buffer.Add(item.Key);
		}
		for (int i = 0; i < Buffer.Count; i++)
		{
			ModDictionary modDictionary = Buffer[i];
			int value;
			if (LocalizeOne(modDictionary))
			{
				Pending.Remove(modDictionary);
			}
			else if (Pending.TryGetValue(modDictionary, out value) && Environment.TickCount - value > 60000)
			{
				Pending.Remove(modDictionary);
			}
		}
	}

	private static bool LocalizeOne(ModDictionary d)
	{
		if (d == null || d.TargetGuids.Length == 0)
		{
			return true;
		}
		if (!d.HasConfigText)
		{
			return true;
		}
		ConfigFile configFile = null;
		bool flag = false;
		for (int i = 0; i < d.TargetGuids.Length; i++)
		{
			if (LocEngine.IsPluginLoaded(d.TargetGuids[i]))
			{
				if (Chainloader.PluginInfos.TryGetValue(d.TargetGuids[i], out var value) && value != null && value.Instance != null && value.Instance.Config != null)
				{
					configFile = value.Instance.Config;
					break;
				}
				flag = true;
			}
		}
		if (configFile == null)
		{
			if (flag)
			{
				return !d.AnyPluginLoaded();
			}
			return true;
		}
		string activeGuid = d.FirstLoadedGuid() ?? d.TargetGuids[0];
		int num = RestoreDescriptions(configFile, d, activeGuid);
		if (num > 0)
		{
			configFile.Save();
			ValheimCNPlugin.Log($"已把 {d.TargetName} 的 {num} 条被我方污染的配置说明恢复为英文原文。");
		}
		return true;
	}

	private static int RestoreDescriptions(ConfigFile cfg, ModDictionary d, string activeGuid)
	{
		int num = 0;
		Dictionary<string, string> dictionary = null;
		foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> item in cfg)
		{
			ConfigEntryBase value = item.Value;
			if (value == null)
			{
				continue;
			}
			ConfigDescription description = value.Description;
			if (description == null || string.IsNullOrEmpty(description.Description))
			{
				continue;
			}
			if (!Cjk.IsMatch(description.Description))
			{
				Snapshot(activeGuid, item.Key.Section, item.Key.Key, description.Description);
				continue;
			}
			string text = ((PristineDescByPath.TryGetValue(activeGuid, out var value2) && value2 != null && value2.TryGetValue(item.Key.Section + "::" + item.Key.Key, out var value3)) ? value3 : null);
			if (string.IsNullOrEmpty(text) || Cjk.IsMatch(text))
			{
				if (dictionary == null)
				{
					dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
					foreach (KeyValuePair<string, string> configDescription in d.ConfigDescriptions)
					{
						string text2 = ModDictionary.StripSyncTail(configDescription.Value);
						if (!string.IsNullOrEmpty(text2) && Cjk.IsMatch(text2))
						{
							if (dictionary.ContainsKey(text2))
							{
								dictionary[text2] = null;
							}
							else
							{
								dictionary[text2] = configDescription.Key;
							}
						}
					}
				}
				if (!dictionary.TryGetValue(description.Description, out var value4) || string.IsNullOrEmpty(value4))
				{
					continue;
				}
				text = value4;
			}
			if (string.IsNullOrEmpty(text) || Cjk.IsMatch(text))
			{
				continue;
			}
			text = text.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');
			bool flag = false;
			string text3 = text;
			for (int i = 0; i < text3.Length; i++)
			{
				if (text3[i] < ' ')
				{
					flag = true;
					break;
				}
			}
			if (!flag && TrySetDescription(value, text))
			{
				num++;
			}
		}
		return num;
	}

	private static void Snapshot(string guid, string section, string key, string english)
	{
		if (string.IsNullOrEmpty(guid) || string.IsNullOrEmpty(english) || string.IsNullOrEmpty(section) || string.IsNullOrEmpty(key))
		{
			return;
		}
		try
		{
			if (!PristineDescByPath.TryGetValue(guid, out var value) || value == null)
			{
				value = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
				PristineDescByPath[guid] = value;
			}
			string key2 = section + "::" + key;
			if (!value.ContainsKey(key2) && value.Count < 8000)
			{
				value[key2] = english;
			}
		}
		catch (Exception)
		{
		}
	}

	private static bool TrySetDescription(ConfigEntryBase entry, string text)
	{
		try
		{
			PropertyInfo property = entry.GetType().GetProperty("Description", BindingFlags.Instance | BindingFlags.Public);
			if (property != null && property.PropertyType == typeof(string))
			{
				MethodInfo setMethod = property.GetSetMethod(nonPublic: false);
				if (setMethod != null)
				{
					setMethod.Invoke(entry, new object[1] { text });
					return true;
				}
			}
			ConfigDescription description = entry.Description;
			ConfigDescription configDescription = new ConfigDescription(text, description.AcceptableValues, description.Tags);
			PropertyInfo property2 = typeof(ConfigEntryBase).GetProperty("Description", BindingFlags.Instance | BindingFlags.Public);
			if (property2 != null)
			{
				MethodInfo setMethod2 = property2.GetSetMethod(nonPublic: true);
				if (setMethod2 != null)
				{
					setMethod2.Invoke(entry, new object[1] { configDescription });
					return true;
				}
			}
			FieldInfo field = typeof(ConfigEntryBase).GetField("<Description>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field != null)
			{
				field.SetValue(entry, configDescription);
				return true;
			}
		}
		catch (Exception)
		{
		}
		return false;
	}

	internal static void OnConfigSaved(ConfigFile file)
	{
		if (file == null || !Enabled)
		{
			return;
		}
		string configFilePath = file.ConfigFilePath;
		if (string.IsNullOrEmpty(configFilePath))
		{
			return;
		}
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(configFilePath);
		ModDictionary modDictionary = LocEngine.Get(fileNameWithoutExtension);
		if (modDictionary == null || !modDictionary.Active || !modDictionary.HasConfigText)
		{
			return;
		}
		try
		{
			RestoreDescriptions(file, modDictionary, fileNameWithoutExtension);
		}
		catch (Exception)
		{
		}
	}
}
