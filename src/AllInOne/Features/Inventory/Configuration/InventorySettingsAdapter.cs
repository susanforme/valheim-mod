using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using Vapok.Common.Abstractions;
using Vapok.Common.Shared;

namespace Vapok.Common.Managers.Configuration;

public abstract class ConfigSyncBase
{
	protected static ConfigFile _config => AllInOne.Settings.File;
	public ConfigFile Config => _config;
	public static ConfigEntry<LogLevels> LogLevel;
	public static ConfigEntry<bool> LoggingEnabled;

	protected ConfigSyncBase(IPluginInfo mod)
	{
		LoggingEnabled = AllInOne.ExtensionSettings.Bind("AdventureBackpacks", "Log Output Configuration", "Logging Enabled", true, null, true);
		LogLevel = AllInOne.ExtensionSettings.Bind("AdventureBackpacks", "Log Output Configuration", "Log Level", LogLevels.Warning, null, true);
	}

	public abstract void InitializeConfigurationSettings();

	public static void SyncedConfig<T>(string group, string configName, T value, ConfigDescription description, ref ConfigEntry<T> configEntry, bool synchronizedSetting = true)
	{
		configEntry = AllInOne.ExtensionSettings.Bind("AdventureBackpacks", group, configName, value, description.AcceptableValues, !synchronizedSetting);
	}

	public static void UnsyncedConfig<T>(string group, string configName, T value, ConfigDescription description, ref ConfigEntry<T> configEntry)
	{
		bool automation = group.StartsWith("Automation", StringComparison.Ordinal) &&
			configName is not ("Display Total Ingredient Count" or "Ingredient Count Match Pattern");
		SyncedConfig(group, configName, value, description, ref configEntry,
			automation || configName is "Outward Mode" or "Enable Quick Right Click Item Transfer");
	}
}
