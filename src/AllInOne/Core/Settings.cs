using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using ServerSync;
using UnityEngine;

namespace AllInOne;

internal static class Settings
{
	internal static ConfigEntry<bool> PerStation { get; private set; }
	internal static bool StationRules => Ready && PerStation.Value;

	internal static ConfigFile File { get; private set; }
	internal static bool Dedicated { get; private set; }
	internal static bool Ready => ZNet.instance == null || ZNet.instance.IsServer() || Sync.InitialSyncDone;
	internal static bool Remote => !Sync.IsSourceOfTruth || (ZNet.instance != null && !ZNet.instance.IsServer());

	internal static readonly ConfigSync Sync = new ConfigSync(AllInOnePlugin.PluginGuid)
	{
		DisplayName = AllInOnePlugin.PluginName,
		CurrentVersion = AllInOnePlugin.PluginVersion,
		MinimumRequiredVersion = AllInOnePlugin.PluginVersion,
		ModRequired = true
	};

	private static readonly HashSet<string> LocalKeys = new HashSet<string>(StringComparer.Ordinal)
	{
		"Verbosity", "IsDebug", "ResourceCostString", "FlashColor", "UnFlashColor", "PulledMessage",
		"PreventModKey", "PullItemsKey", "FillAllModKey", "EnableDebugMode", "Verbose Logging", "Notification Type",
		"ShowAllRequirements", "ShowSecretAchievements", "ShowHaveCount", "ShowUsedIn", "ShowChestSlots",
		"ShowQuickSlotBar", "QuickSlotBarX", "QuickSlotBarY", "QuickSlotBarSize", "QuickSlotBarOpacity",
		"QuickSlotBarHideInInventory", "HighlightRows", "QuickSlotTint", "EquipmentTint", "QualityColors",
		"DurabilityColors", "HotbarAmmoCount", "ShowClock", "ClockX", "ClockY", "ClockSize",
		"UiScalePercent",
		"NoDamageFlash", "NoCameraShake", "CameraFov", "CameraMaxDistance"
	};

	private static bool Local(string section, string key, Type type)
	{
		return type == typeof(KeyboardShortcut) || type == typeof(KeyCode)
			|| section == "0. Menu" || section == "Paths - Hud" || section == "Paths - Strings"
			|| section == "Camera - Controls" || section == "Camera - HUD" || LocalKeys.Contains(key);
	}

	internal static void Begin(ConfigFile file)
	{
		File = file;
		Dedicated = Application.isBatchMode || string.Equals(System.Diagnostics.Process.GetCurrentProcess().ProcessName,
			"valheim_server", StringComparison.OrdinalIgnoreCase);
		Loc.Init(Dedicated);
		File.SaveOnConfigSet = false;
		LegacyModuleConfig.Begin(file);
		topicFilter = Bind("0. Menu", "TopicFilter", ConfigLabels.All, Loc.T("Settings.Topic_Filter"),
			Loc.T("config.Settings.TopicFilter.help"),
			new AcceptableValueList<string>(ConfigLabels.Topics));
		PerStation = Bind("36. Production", "PerStationAutomation", true, Loc.T("Settings.Per_Station_Automation"), Loc.T("config.Settings.PerStationAutomation.help"));
	}

	private static ConfigEntry<string> topicFilter;

	internal static void SelectTravel() => topicFilter.Value = ConfigLabels.ModuleTopic("Transport - General");

	internal static bool Visible(string topic) =>
		topic == ConfigLabels.All || topicFilter == null || topicFilter.Value == ConfigLabels.All ||
		topicFilter.Value == topic || ConfigActions.ManagerSearching;

	internal static ConfigEntry<T> Bind<T>(string section, string key, T defaultValue, string label,
		string help, AcceptableValueBase range = null)
	{
		var (topic, group) = ConfigLabels.Category(section, key);
		return Register(section, key, defaultValue, topic, group, label, help, !Local(section, key, typeof(T)), range);
	}

	// Module authors explicitly opt out of synchronization for presentation and input preferences only.
	internal static ConfigEntry<T> Module<T>(string section, string key, T value, string group, string label,
		string help, bool local = false, AcceptableValueBase range = null) =>
		Register(section, key, value, ConfigLabels.ModuleTopic(section), group, label, help, !local, range);

	private static ConfigEntry<T> Register<T>(string section, string key, T defaultValue, string topic,
		string group, string label, string help, bool synced, AcceptableValueBase range)
	{
		// ConfigurationManager uses declaration order for categories and descending Order for rows.
		var display = new ServerSync.ConfigurationManagerAttributes
		{
			Topic = topic,
			Category = topic == ConfigLabels.All ? group : $"{topic} / {group}",
			DispName = label,
			Order = -File.Count,
			ShowRangeAsPercent = false
		};
		string scope = synced ? Loc.T("Settings.Server_controlled_in_multiplayer") : Loc.T("Settings.Local_only");
		var description = new ConfigDescription(Loc.T("config.description", scope, help, section, key), range, display);
		LegacyModuleConfig.Seed<T>(section, key, range);
		var entry = File.Bind(section, key, defaultValue, description);
		RegisterEntry(entry, synced);
		return entry;
	}

	internal static void FinishRegistration()
	{
		LegacyModuleConfig.End();
		File.SaveOnConfigSet = true;
		File.Save();
		lastWrite = System.IO.File.GetLastWriteTimeUtc(File.ConfigFilePath);
	}

	private static DateTime lastWrite;
	private static float nextCheck;

	// Run on the Unity thread. Wait for the server operator to finish writing the file.
	internal static void PollServerConfig()
	{
		if (!Dedicated || Time.unscaledTime < nextCheck || !Sync.IsSourceOfTruth) return;
		nextCheck = Time.unscaledTime + 2f;
		try
		{
			var stamp = System.IO.File.GetLastWriteTimeUtc(File.ConfigFilePath);
			if (stamp == lastWrite || !System.IO.File.Exists(File.ConfigFilePath) ||
				(DateTime.UtcNow - stamp).TotalSeconds < 1) return;
			File.SaveOnConfigSet = false;
			File.Reload();
			lastWrite = stamp;
			AllInOnePlugin.Log.LogInfo(Loc.T("Settings.Reloaded_AllInOne_server_settings"));
		}
		catch (Exception error)
		{
			AllInOnePlugin.Log.LogWarning(Loc.T("Settings.Could_not_reload_AllInOne_server_settings") + error.Message);
		}
		finally { File.SaveOnConfigSet = true; }
	}

	private static void RegisterEntry<T>(ConfigEntry<T> entry, bool synced)
	{
		Sync.AddConfigEntry(entry).SynchronizedConfig = synced;
		if (!synced) return;

		// Third-party drawers may assign Value directly even when a control is read-only.
		T authoritative = entry.Value;
		entry.SettingChanged += (_, _) =>
		{
			if (ConfigSync.ProcessingServerUpdate || Sync.IsSourceOfTruth)
				authoritative = entry.Value;
			else if (!EqualityComparer<T>.Default.Equals(authoritative, entry.Value))
				entry.Value = authoritative;
		};
	}
}
