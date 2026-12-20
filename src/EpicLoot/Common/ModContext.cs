using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using Jotunn.Entities;
using UnityEngine;

namespace Common;

public static class ModContext
{
	public static ManualLogSource Log { get; private set; }

	public static ConfigFile Cfg { get; private set; }

	public static string PluginGuid { get; private set; }

	public static string ConfigFolder { get; private set; }

	public static AssetBundle AssetBundle { get; set; }

	public static CustomLocalization Localization { get; set; }

	public static ConfigEntry<bool> EnableDebugMode { get; private set; }

	public static ConfigEntry<float> ConfigApplyDelay { get; private set; }

	public static bool Initialized { get; private set; }

	public static bool DebugEnabled
	{
		get
		{
			if (EnableDebugMode != null)
			{
				return EnableDebugMode.Value;
			}
			return false;
		}
	}

	public static void Initialize(BaseUnityPlugin plugin, ManualLogSource log, string configFolder, AssetBundle assetBundle = null, CustomLocalization localization = null, string configSection = "Common")
	{
		if (plugin == null)
		{
			throw new ArgumentNullException("plugin");
		}
		Log = log;
		Cfg = plugin.Config;
		PluginGuid = plugin.Info?.Metadata?.GUID ?? configFolder;
		ConfigFolder = configFolder;
		if (assetBundle != null)
		{
			AssetBundle = assetBundle;
		}
		if (localization != null)
		{
			Localization = localization;
		}
		Cfg.SaveOnConfigSet = true;
		EnableDebugMode = Cfg.Bind(configSection, "EnableDebugMode", defaultValue: false, new ConfigDescription("Enables verbose debug logging for the shared item/piece loaders.", null, new ConfigurationManagerAttributes
		{
			IsAdvanced = true
		}));
		EnableDebugMode.SettingChanged += ModLogger.OnDebugModeChanged;
		ConfigApplyDelay = ConfigBinder.BindServerConfig(configSection, "Config Apply Delay", 1f, "Delay in seconds before a changed config entry is applied in-game. Coalesces a burst of rapid edits (typing, file reloads, server sync) into a single apply. Set to 0 to apply instantly.", advanced: true, 0f, 10f);
		Initialized = true;
		ModLogger.RefreshLevel();
	}

	public static void UseDebugEntry(ConfigEntry<bool> entry)
	{
		if (entry != null)
		{
			if (EnableDebugMode != null)
			{
				EnableDebugMode.SettingChanged -= ModLogger.OnDebugModeChanged;
			}
			EnableDebugMode = entry;
			EnableDebugMode.SettingChanged += ModLogger.OnDebugModeChanged;
			ModLogger.RefreshLevel();
		}
	}

	public static void SaveOnSet(bool enabled)
	{
		if (Cfg != null)
		{
			Cfg.SaveOnConfigSet = enabled;
			Cfg.Save();
		}
	}
}
