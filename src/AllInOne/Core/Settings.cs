using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using ServerSync;
using UnityEngine;

namespace AllInOne;

internal static class Settings
{
	internal static ConfigEntry<bool> PerStation { get; private set; }
	internal static bool StationRules => Ready && PerStation.Value;

	internal static ConfigFile File { get; private set; }
	private static IDictionary<ConfigDefinition, string> presets;
	private static Dictionary<ConfigDefinition, (string Section, string Key)> registrations;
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
		"ResourceCostString", "FlashColor", "UnFlashColor",
		"PreventModKey", "PullItemsKey", "FillAllModKey", "Notification Type",
		"ShowAllRequirements", "ShowSecretAchievements", "ShowHaveCount", "ShowUsedIn", "ShowChestSlots",
		"ShowQuickSlotBar", "QuickSlotBarX", "QuickSlotBarY", "QuickSlotBarSize", "QuickSlotBarOpacity",
		"QuickSlotBarHideInInventory", "HighlightRows", "QuickSlotTint", "EquipmentTint", "QualityColors",
		"DurabilityColors", "HotbarAmmoCount", "ShowClock", "ClockX", "ClockY", "ClockSize",
		"UiScalePercent",
		"NoDamageFlash", "CameraShakePercent", "CameraFov", "CameraMaxDistance", "PlayerNameplateDistance",
		"AlwaysRunEnabled", "FogDensity", "AutoPinPortals", "Reset Snaps On New Piece",
		"ShowStationFlows", "ShowProductionTime", "ShowAutomationRanges", "BeehiveVolume", "ShowRegrowTime", "ShowTameInfo", "SkipIntro",
		"ShowConnections", "ConnectionStartOffset", "ConnectionRemoveDelay", "SwitchPrevent",
		"Camera Move Speed Multiplier", "Camera Terrain Clearance", "Move With Respect To World"
	};

	private static bool Local(string section, string key, Type type)
	{
		return type == typeof(KeyboardShortcut) || type == typeof(KeyCode)
			|| section == "0. Menu" || section == "Paths - Hud"
			|| section == "Camera - Controls" || section == "Camera - HUD" || section == "Camera - Helmet Light"
			|| LocalKeys.Contains(key);
	}

	internal static void Begin(ConfigFile file)
	{
		File = file;
		Dedicated = Application.isBatchMode || string.Equals(System.Diagnostics.Process.GetCurrentProcess().ProcessName,
			"valheim_server", StringComparison.OrdinalIgnoreCase);
		Loc.Init(Dedicated);
		File.SaveOnConfigSet = false;
		registrations = new();
		presets = ReadPresets(Path.ChangeExtension(file.ConfigFilePath, "defaults.cfg"), out var warning);
		var logLevel = Bind("0. Menu", "LogLevel", LogOutput.Warning, Loc.T("Settings.LogLevel"),
			Loc.T("config.Settings.LogLevel.help"));
		AllInOnePlugin.Log.Level = logLevel;
		logLevel.SettingChanged += (_, _) =>
		{
			if (!AllInOnePlugin.Log.DebugEnabled) PerformanceMetrics.Stop();
			CommunityPatch.StreamingDiagnostics.Refresh = true;
		};
		if (warning != null) AllInOnePlugin.Log.LogWarning(warning);
		LegacyModuleConfig.Begin(file);
		topicFilter = Bind("0. Menu", "TopicFilter", ConfigLabels.All, Loc.T("Settings.Topic_Filter"),
			Loc.T("config.Settings.TopicFilter.help"),
			new AcceptableValueList<string>(ConfigLabels.Topics));
		PerStation = Bind("36. Production", "PerStationAutomation", true, Loc.T("Settings.Per_Station_Automation"), Loc.T("config.Settings.PerStationAutomation.help"));
	}

	// The pack ships only defaults. Never let an installer-generated value look like
	// an explicit player setting and mask a value imported from an independent mod.
	private static IDictionary<ConfigDefinition, string> ReadPresets(string path, out string warning)
	{
		warning = null;
		if (!System.IO.File.Exists(path)) return null;
		try
		{
			var source = new ConfigFile(path, false) { SaveOnConfigSet = false };
			var property = typeof(ConfigFile).GetProperty("OrphanedEntries",
				BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (property?.GetValue(source) is IDictionary<ConfigDefinition, string> rows) return rows;
			throw new MissingMemberException(typeof(ConfigFile).FullName, "OrphanedEntries");
		}
		catch (Exception error)
		{
			warning = string.Format("Cannot load pack preset {0}. Retaining the built-in default. {1}", Path.GetFileName(path), error.Message);
			return null;
		}
	}

	internal static ConfigDefinition Definition(string section, string key)
	{
		var target = ConfigSchema.Resolve(section, key);
		return new ConfigDefinition(target.Section, target.Key);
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
		var target = Definition(section, key);
		if (registrations != null)
		{
			if (registrations.TryGetValue(target, out var previous) && previous != (section, key))
				throw new InvalidOperationException(string.Format("Configuration conflict. Both {0} and {1} map to {2}.", previous, (section, key), target));
			registrations[target] = (section, key);
		}
		string scope = synced ? Loc.T("Settings.Server_controlled_in_multiplayer") : Loc.T("Settings.Local_only");
		var description = new ConfigDescription(Loc.T("config.description", scope, help, target.Section, target.Key), range, display);
		if (presets != null && presets.TryGetValue(target, out string raw))
		{
			try
			{
				var value = (T)TomlTypeConverter.ConvertToValue(raw, typeof(T));
				if (range != null && !range.IsValid(value)) throw new ArgumentOutOfRangeException(target.Key);
				defaultValue = value;
			}
			catch (Exception error)
			{
				AllInOnePlugin.Log.LogWarning(string.Format("Cannot load pack preset {0}. Retaining the built-in default. {1}", target, error.Message));
			}
		}
		LegacyModuleConfig.Seed<T>(section, key, range, target);
		var entry = File.Bind(target.Section, target.Key, defaultValue, description);
		RegisterEntry(entry, synced);
		return entry;
	}

	internal static void FinishRegistration()
	{
		LegacyModuleConfig.End();
		registrations = null;
		presets = null;
		File.SaveOnConfigSet = true;
		File.Save();
		lastWrite = System.IO.File.GetLastWriteTimeUtc(File.ConfigFilePath);
	}

	private static DateTime lastWrite;
	private static float nextCheck;

	// Run on the Unity thread. Wait for the server operator to finish writing the file.
	internal static void PollServerConfig()
	{
		if (!Sync.IsSourceOfTruth)
		{
			Sync.CheckTimeout();
			return;
		}
		if (!Dedicated || Time.unscaledTime < nextCheck) return;
		nextCheck = Time.unscaledTime + 2f;
		try
		{
			var stamp = System.IO.File.GetLastWriteTimeUtc(File.ConfigFilePath);
			if (stamp == lastWrite || !System.IO.File.Exists(File.ConfigFilePath) ||
				(DateTime.UtcNow - stamp).TotalSeconds < 1) return;
			File.SaveOnConfigSet = false;
			File.Reload();
			lastWrite = stamp;
			AllInOnePlugin.Log.LogInfo("Reloaded AllInOne server settings.");
		}
		catch (Exception error)
		{
			AllInOnePlugin.Log.LogWarning("Could not reload AllInOne server settings: " + error.Message);
		}
		finally { File.SaveOnConfigSet = true; }
	}

	private static void RegisterEntry<T>(ConfigEntry<T> entry, bool synced)
	{
		Sync.AddConfigEntry(entry, synced);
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
