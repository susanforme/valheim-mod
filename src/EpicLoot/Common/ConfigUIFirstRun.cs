using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using Jotunn.Managers;
using UnityEngine;

namespace Common;

internal static class ConfigUIFirstRun
{
	internal const string FolderName = "ModQuickConfig";

	internal const string FileName = "FirstRun.cfg";

	internal const string Section = "FirstRun";

	internal const string QueueKeySuffix = ".FirstRun";

	private const string LegacyPlaceholder = "\u0001";

	private static string recordPath;

	private static readonly char[] InvalidKeyChars = new char[8] { '=', '\n', '\t', '\\', '"', '\'', '[', ']' };

	internal static string RecordPath
	{
		get
		{
			if (recordPath == null)
			{
				recordPath = Path.Combine(Path.Combine(Application.persistentDataPath, "ModQuickConfig"), "FirstRun.cfg");
			}
			return recordPath;
		}
	}

	internal static bool ShouldShow(string modKey, int revision, ConfigEntry<FirstRunMode> mode)
	{
		if (GUIManager.IsHeadless())
		{
			return false;
		}
		return ModeOf(mode) switch
		{
			FirstRunMode.Never => false,
			FirstRunMode.ShowNextLaunch => true,
			_ => SeenRevision(modKey) < revision,
		};
	}

	internal static int SeenRevision(string modKey)
	{
		if (GUIManager.IsHeadless() || !IsValidKey(modKey))
		{
			return int.MaxValue;
		}
		string text = null;
		try
		{
			text = RecordPath;
			if (!File.Exists(text))
			{
				return 0;
			}
			return Math.Max(0, BindSeen(OpenRecord(), modKey).Value);
		}
		catch (Exception ex)
		{
			ModLogger.LogWarning("Could not read the first-run record at " + text + ", so the '" + modKey + "' first-run popup is treated as seen: " + ex.Message);
			return int.MaxValue;
		}
	}

	internal static void MarkSeen(string modKey, int revision)
	{
		if (GUIManager.IsHeadless() || !IsValidKey(modKey) || revision <= 0)
		{
			return;
		}
		string text = null;
		try
		{
			text = RecordPath;
			ConfigFile configFile = OpenRecord();
			ConfigEntry<int> configEntry = BindSeen(configFile, modKey);
			if (configEntry.Value < revision)
			{
				configEntry.Value = revision;
				configFile.Save();
			}
		}
		catch (Exception ex)
		{
			ModLogger.LogWarning("Could not write the first-run record at " + text + ": " + ex.Message);
		}
	}

	internal static bool QueueFirstRunPopup(string modKey, int revision, ConfigEntry<FirstRunMode> mode, int order, Func<bool> open, Func<bool> isOpen)
	{
		if (open == null || isOpen == null || !ShouldShow(modKey, revision, mode))
		{
			return false;
		}
		return ConfigUIStartupPopups.Enqueue(modKey + ".FirstRun", order, () => OpenFirstRun(modKey, revision, mode, open), isOpen);
	}

	private static bool OpenFirstRun(string modKey, int revision, ConfigEntry<FirstRunMode> mode, Func<bool> open)
	{
		if (!ShouldShow(modKey, revision, mode))
		{
			return false;
		}
		bool flag = false;
		if (mode != null && mode.Value == FirstRunMode.ShowNextLaunch)
		{
			mode.Value = FirstRunMode.Auto;
			flag = true;
		}
		bool flag2 = false;
		try
		{
			flag2 = open();
		}
		finally
		{
			if (!flag2 & flag)
			{
				mode.Value = FirstRunMode.ShowNextLaunch;
			}
		}
		return flag2;
	}

	internal static bool TakeLegacyEntry(ConfigFile cfg, string section, string key, out string raw)
	{
		raw = null;
		if (cfg == null || string.IsNullOrEmpty(section) || string.IsNullOrEmpty(key))
		{
			return false;
		}
		bool saveOnConfigSet = cfg.SaveOnConfigSet;
		cfg.SaveOnConfigSet = false;
		try
		{
			ConfigDefinition configDefinition = new ConfigDefinition(section, key);
			if (cfg.ContainsKey(configDefinition))
			{
				raw = cfg[configDefinition].GetSerializedValue();
			}
			else
			{
				string value = cfg.Bind(configDefinition, "\u0001", new ConfigDescription("Retired.", null)).Value;
				raw = ((value == "\u0001") ? null : value);
			}
			cfg.Remove(configDefinition);
			if (saveOnConfigSet)
			{
				cfg.Save();
			}
		}
		catch (Exception ex)
		{
			ModLogger.LogWarning("Could not read the retired setting [" + section + "] " + key + ": " + ex.Message);
			raw = null;
		}
		finally
		{
			cfg.SaveOnConfigSet = saveOnConfigSet;
		}
		return raw != null;
	}

	private static ConfigFile OpenRecord()
	{
		BepInPlugin ownerMetadata = new BepInPlugin("ModQuickConfig.FirstRun", "ModQuickConfig first-run record - delete this file to see every mod's first-run popup again", "1.0.0");
		return new ConfigFile(RecordPath, saveOnInit: false, ownerMetadata)
		{
			SaveOnConfigSet = false
		};
	}

	private static ConfigEntry<int> BindSeen(ConfigFile record, string modKey)
	{
		return record.Bind("FirstRun", modKey, 0, new ConfigDescription("The newest revision of this mod's first-run popup you have seen. 0 has not seen it; delete the line to see it again.", null));
	}

	private static FirstRunMode ModeOf(ConfigEntry<FirstRunMode> mode)
	{
		if (mode == null)
		{
			return FirstRunMode.Auto;
		}
		FirstRunMode value = mode.Value;
		if (!Enum.IsDefined(typeof(FirstRunMode), value))
		{
			return FirstRunMode.Auto;
		}
		return value;
	}

	private static bool IsValidKey(string modKey)
	{
		if (string.IsNullOrEmpty(modKey) || modKey.Trim() != modKey || modKey.IndexOfAny(InvalidKeyChars) >= 0)
		{
			ModLogger.LogError("'" + modKey + "' cannot be a first-run record key; use a plain identifier.");
			return false;
		}
		return true;
	}
}
