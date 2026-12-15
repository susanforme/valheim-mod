using static ValheimCommon.UiText;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using ServerSync;
using UnityEngine;

namespace Magic_Supremacy;

public static class InspirationSystemConfigs
{
	private sealed class ExternalDefinitionPack
	{
		public string PackId;
		public string DisplayName;
		public string ExternalDefinitionPath;
		public string GeneratedConfigPath;
		public string DefaultSourcesRaw;
		public string DefaultConsumersRaw;
		public ConfigFile GeneratedConfig;
		public ConfigEntry<string> GeneratedSourcesConfig;
		public ConfigEntry<string> GeneratedConsumersConfig;
		public ConfigEntry<string> ProxySourcesEntry;
		public ConfigEntry<string> ProxyConsumersEntry;
	}

	private sealed class EditableSourceRow
	{
		public string DisplayName;
		public string SourceTypeRaw;
		public string SourceName;
		public bool ActivatesInspiration;
		public string GainPercentRaw;
		public string MaxBonusRaw;
	}

	private sealed class EditableConsumerRow
	{
		public string DisplayName;
		public string PrefabName;
		public string PrimaryCostRaw;
		public string SecondaryCostRaw;
	}

	private const bool EnableConfigDebugLogs = false;
	private const string InspirationFolderRelativePath = "DistantOrigins/Inspiration";
	private const string DefinitionsFolderName = "Definitions";
	private const string ConfigsFolderName = "Configs";
	private const string DefinitionSearchPattern = "*.cfg";
	private const string InspirationDefinitionSuffix = ".Inspiration";
	private const string InspirationDefinitionExtension = ".cfg";
	private const string ExampleDefinitionFileName = "YourModName.Inspiration.cfg";
	private static string _inspirationFolderPath;
	private static string _definitionsFolderPath;
	private static string _configsFolderPath;
	private const string ConfigSectionGeneral = "Inspiration - General";
	private const string ConfigSectionMagicSupremacy = "Inspiration - Magic Supremacy";
	private const int AbsoluteMaxInspirationPoints = 8;
	private const string ConfigSectionUI = "Inspiration - UI";
	private static readonly AcceptableValueList<string> ProgressTextModeOptions = new AcceptableValueList<string>("Percent", "Fraction", "Hidden", "Points");
	private static ConfigFile _mainConfig;
	private static ConfigEntry<bool> _enableInspirationSystem;
	private static ConfigEntry<float> _inspirationProgressPerPoint;
	private static ConfigEntry<float> _inspirationBaseGainPerSecond;
	private static ConfigEntry<int> _inspirationBaseMaxPoints;
	private static ConfigEntry<bool> _enableInspirationPointGainFx;
	private static ConfigEntry<string> _sourcesConfig;
	private static ConfigEntry<string> _consumersConfig;
	private static ConfigEntry<bool> _enableCustomUi;
	private static ConfigEntry<float> _inspirationUiPosX;
	private static ConfigEntry<float> _inspirationUiPosY;
	private static ConfigEntry<float> _inspirationUiIconScale;
	private static ConfigEntry<float> _inspirationUiTextOffsetX;
	private static ConfigEntry<float> _inspirationUiTextOffsetY;
	private static ConfigEntry<int> _inspirationUiTextFontSize;
	private static ConfigEntry<string> _inspirationUiTextColor;
	private static ConfigEntry<string> _inspirationUiProgressTextMode;
	private static bool _initialized;
	private static CustomSyncedValue<string> externalRules;
	private static ConfigSync authority;
	private static readonly List<ExternalDefinitionPack> ExternalPacks = new List<ExternalDefinitionPack>();
	private static readonly Options SourceTypeDisplayOptions = new("vc_editor_status_effect", "ms_editor_item_stat");
	private static readonly HashSet<string> ExpandedSourceRows = new HashSet<string>();
	private static readonly HashSet<string> ExpandedConsumerRows = new HashSet<string>();
	private static void Log(string msg)
	{
	}

	internal static void Initialize(ConfigFile config, ConfigSync configSync)
	{
		if (_initialized)
		{
			Log("Initialize called more than once. Ignored.");
			return;
		}
		_mainConfig = config;
		_inspirationFolderPath = Path.Combine(Paths.ConfigPath, "DistantOrigins/Inspiration");
		_definitionsFolderPath = Path.Combine(_inspirationFolderPath, "Definitions");
		_configsFolderPath = Path.Combine(_inspirationFolderPath, "Configs");
		Directory.CreateDirectory(_inspirationFolderPath);
		Directory.CreateDirectory(_definitionsFolderPath);
		Directory.CreateDirectory(_configsFolderPath);
		_enableInspirationSystem = BindSynced(_mainConfig, configSync, "Inspiration - General", "Enable Inspiration System", defaultValue: true, "Enable or disable the Inspiration system entirely.");
		_inspirationProgressPerPoint = BindSynced(_mainConfig, configSync, "Inspiration - General", "Inspiration progress per Point", 120f, "How much Inspiration progress is required for 1 whole Inspiration Point.");
		_inspirationBaseGainPerSecond = BindSynced(_mainConfig, configSync, "Inspiration - General", "Inspiration base progress gain per second", 1f, "Base Inspiration progress gained per second.");
		_inspirationBaseMaxPoints = BindSynced(_mainConfig, configSync, "Inspiration - General", "Inspiration base max Points", 1, $"Base maximum Inspiration Points granted upon activation. Max {8}.");
		_enableInspirationPointGainFx = BindSynced(_mainConfig, configSync, "Inspiration - General", "Enable Inspiration Point gain sound", defaultValue: true, "Spawn point-gain sound when a whole Inspiration Point is gained.");
		_enableCustomUi = BindSynced(_mainConfig, configSync, "Inspiration - UI", "EnableCustomUi", defaultValue: true, new ConfigDescription("Enable custom UI for Inspiration.", null, new ConfigurationManagerAttributes
		{
			DispName = "Enable Custom UI"
		}), synchronizedSetting: false);
		_inspirationUiPosX = BindSynced(_mainConfig, configSync, "Inspiration - UI", "InspirationUiPosX", 200f, new ConfigDescription("X offset for Inspiration UI from bottom left corner.", null, new ConfigurationManagerAttributes
		{
			DispName = "UI Position X"
		}), synchronizedSetting: false);
		_inspirationUiPosY = BindSynced(_mainConfig, configSync, "Inspiration - UI", "InspirationUiPosY", 185f, new ConfigDescription("Y offset for Inspiration UI from bottom left corner.", null, new ConfigurationManagerAttributes
		{
			DispName = "UI Position Y"
		}), synchronizedSetting: false);
		_inspirationUiIconScale = BindSynced(_mainConfig, configSync, "Inspiration - UI", "InspirationUiIconScale", 2.3f, new ConfigDescription("Scale of the Inspiration icon.", null, new ConfigurationManagerAttributes
		{
			DispName = "Icon Scale"
		}), synchronizedSetting: false);
		_inspirationUiTextOffsetX = BindSynced(_mainConfig, configSync, "Inspiration - UI", "InspirationUiTextOffsetX", 0f, new ConfigDescription("Horizontal offset for the Inspiration text.", null, new ConfigurationManagerAttributes
		{
			DispName = "Text Offset X"
		}), synchronizedSetting: false);
		_inspirationUiTextOffsetY = BindSynced(_mainConfig, configSync, "Inspiration - UI", "InspirationUiTextOffsetY", -49f, new ConfigDescription("Vertical offset for the Inspiration text.", null, new ConfigurationManagerAttributes
		{
			DispName = "Text Offset Y"
		}), synchronizedSetting: false);
		_inspirationUiTextFontSize = BindSynced(_mainConfig, configSync, "Inspiration - UI", "InspirationUiTextFontSize", 9, new ConfigDescription("Font size of the Inspiration text.", null, new ConfigurationManagerAttributes
		{
			DispName = "Text Font Size"
		}), synchronizedSetting: false);
		_inspirationUiTextColor = BindSynced(_mainConfig, configSync, "Inspiration - UI", "InspirationUiTextColor", "#FFFFFF", new ConfigDescription("Text color of the Inspiration UI.", null, new ConfigurationManagerAttributes
		{
			DispName = "Text Color"
		}), synchronizedSetting: false);
		_inspirationUiProgressTextMode = BindSynced(_mainConfig, configSync, "Inspiration - UI", "InspirationUiProgressTextMode", "Percent", new ConfigDescription("How Inspiration progress should be displayed.", ProgressTextModeOptions, new ConfigurationManagerAttributes
		{
			DispName = "Progress Text Mode",
			CustomDrawer = new Options("ms_progress_percent", "ms_progress_fraction", "ms_progress_hidden", "ms_progress_points").Draw
		}), synchronizedSetting: false);
		_sourcesConfig = BindSynced(_mainConfig, configSync, "Inspiration - Magic Supremacy", "Sources", BuildDefaultSourcesConfig(), new ConfigDescription("Edit Magic Supremacy Inspiration sources. Stored format: DisplayName|SourceType|SourceName|ActivatesInspiration|GainPercent|MaxBonus.", null, new ConfigurationManagerAttributes
		{
			DispName = "",
			HideSettingName = true,
			HideDefaultButton = true,
			CustomDrawer = (ConfigEntryBase entry) =>
			{
				DrawCombinedConfig(T("ms_editor_magic_supremacy"), _sourcesConfig, _consumersConfig, BuildDefaultSourcesConfig(), BuildDefaultConsumersConfig());
			}
		}));
		_consumersConfig = BindSynced(_mainConfig, configSync, "Inspiration - Magic Supremacy", "Consumers", BuildDefaultConsumersConfig(), new ConfigDescription("Edit Magic Supremacy Inspiration consumers. Stored format: DisplayName|PrefabName|PrimaryCost|SecondaryCost.", null, new ConfigurationManagerAttributes
		{
			Browsable = false
		}));
		_sourcesConfig.SettingChanged += (object _, EventArgs _) =>
		{
			RebuildDefinitionsFromConfig();
		};
		_consumersConfig.SettingChanged += (object _, EventArgs _) =>
		{
			RebuildDefinitionsFromConfig();
		};
		authority = configSync;
		LoadExternalDefinitionPacks(configSync);
		externalRules = new CustomSyncedValue<string>(configSync, "ExternalInspiration", EncodeRules());
		externalRules.ValueChanged += RebuildDefinitionsFromConfig;
		configSync.SourceOfTruthChanged += _ => RebuildDefinitionsFromConfig();
		RebuildDefinitionsFromConfig();
		_initialized = true;
		Log("InspirationSystemConfigs initialized.");
	}

	private static void LoadExternalDefinitionPacks(ConfigSync configSync)
	{
		ExternalPacks.Clear();
		if (string.IsNullOrWhiteSpace(_definitionsFolderPath) || !Directory.Exists(_definitionsFolderPath))
		{
			return;
		}
		string[] files = Directory.GetFiles(_definitionsFolderPath, "*.cfg", SearchOption.TopDirectoryOnly);
		foreach (string text in files)
		{
			string fileName = Path.GetFileName(text);
			if (string.Equals(fileName, "YourModName.Inspiration.cfg", StringComparison.OrdinalIgnoreCase))
			{
				Log("Skipped example definition file: " + fileName);
			}
			else
			{
				if (!IsValidInspirationDefinitionFileName(fileName))
				{
					continue;
				}
				string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
				if (string.IsNullOrWhiteSpace(fileNameWithoutExtension))
				{
					continue;
				}
				string path = fileName;
				string generatedConfigPath = Path.Combine(_configsFolderPath, path);
				if (!TryReadExternalDefinitionFile(text, out var sourcesRaw, out var consumersRaw))
				{
					Log("Failed to read definition file: " + text);
					continue;
				}
				ExternalDefinitionPack externalDefinitionPack = CreateGeneratedPack(fileNameWithoutExtension, text, generatedConfigPath, sourcesRaw, consumersRaw, configSync);
				if (externalDefinitionPack != null)
				{
					ExternalPacks.Add(externalDefinitionPack);
				}
			}
		}
		Log($"External definition packs loaded: {ExternalPacks.Count}");
	}

	private static bool IsValidInspirationDefinitionFileName(string fileName)
	{
		if (string.IsNullOrWhiteSpace(fileName))
		{
			return false;
		}
		if (!fileName.EndsWith(".cfg", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
		if (string.IsNullOrWhiteSpace(fileNameWithoutExtension))
		{
			return false;
		}
		return fileNameWithoutExtension.EndsWith(".Inspiration", StringComparison.OrdinalIgnoreCase);
	}

	private static bool TryReadExternalDefinitionFile(string path, out string sourcesRaw, out string consumersRaw)
	{
		sourcesRaw = string.Empty;
		consumersRaw = string.Empty;
		if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
		{
			return false;
		}
		string[] array;
		try
		{
			array = File.ReadAllLines(path);
		}
		catch (Exception arg)
		{
			Log($"Exception while reading definition file '{path}': {arg}");
			return false;
		}
		List<string> list = new List<string>();
		List<string> list2 = new List<string>();
		string a = string.Empty;
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i]?.Trim() ?? string.Empty;
			if (!string.IsNullOrWhiteSpace(text) && !text.StartsWith("#", StringComparison.Ordinal))
			{
				if (text.Equals("[Sources]", StringComparison.OrdinalIgnoreCase))
				{
					a = "sources";
				}
				else if (text.Equals("[Consumers]", StringComparison.OrdinalIgnoreCase))
				{
					a = "consumers";
				}
				else if (text.StartsWith("[", StringComparison.Ordinal) && text.EndsWith("]", StringComparison.Ordinal))
				{
					a = string.Empty;
				}
				else if (string.Equals(a, "sources", StringComparison.OrdinalIgnoreCase))
				{
					list.Add(text);
				}
				else if (string.Equals(a, "consumers", StringComparison.OrdinalIgnoreCase))
				{
					list2.Add(text);
				}
			}
		}
		sourcesRaw = string.Join("\n", list);
		consumersRaw = string.Join("\n", list2);
		if (string.IsNullOrWhiteSpace(sourcesRaw))
		{
			return !string.IsNullOrWhiteSpace(consumersRaw);
		}
		return true;
	}

	private static ExternalDefinitionPack CreateGeneratedPack(string packId, string externalDefinitionPath, string generatedConfigPath, string defaultSourcesRaw, string defaultConsumersRaw, ConfigSync configSync)
	{
		try
		{
			ConfigFile configFile = new ConfigFile(generatedConfigPath, saveOnInit: true);
			string displayName = BuildDisplayNameFromPackId(packId);
			string section = "Inspiration - " + packId + " - Sources";
			string section2 = "Inspiration - " + packId + " - Consumers";
			ConfigEntry<string> configEntry = configFile.Bind( section, "Sources", defaultSourcesRaw ?? string.Empty, new ConfigDescription("Generated editable Inspiration sources. This file is created from Definitions and preserves player/server edits.", null, new ConfigurationManagerAttributes
			{
				Browsable = false
			}));
			ConfigEntry<string> configEntry2 = configFile.Bind( section2, "Consumers", defaultConsumersRaw ?? string.Empty, new ConfigDescription("Generated editable Inspiration consumers. This file is created from Definitions and preserves player/server edits.", null, new ConfigurationManagerAttributes
			{
				Browsable = false
			}));
			ExternalDefinitionPack externalDefinitionPack = new ExternalDefinitionPack
			{
				PackId = packId,
				DisplayName = displayName,
				ExternalDefinitionPath = externalDefinitionPath,
				GeneratedConfigPath = generatedConfigPath,
				DefaultSourcesRaw = (defaultSourcesRaw ?? string.Empty),
				DefaultConsumersRaw = (defaultConsumersRaw ?? string.Empty),
				GeneratedConfig = configFile,
				GeneratedSourcesConfig = configEntry,
				GeneratedConsumersConfig = configEntry2
			};
			configEntry.SettingChanged += (object _, EventArgs _) =>
			{
				if (authority.IsSourceOfTruth) externalRules.Value = EncodeRules();
			};
			configEntry2.SettingChanged += (object _, EventArgs _) =>
			{
				if (authority.IsSourceOfTruth) externalRules.Value = EncodeRules();
			};
			CreateConfigManagerProxyEntries(externalDefinitionPack);
			Log("Generated pack loaded: " + packId);
			return externalDefinitionPack;
		}
		catch (Exception arg)
		{
			Log($"Exception while creating generated pack '{packId}': {arg}");
			return null;
		}
	}

	private static void CreateConfigManagerProxyEntries(ExternalDefinitionPack pack)
	{
		if (pack != null && _mainConfig != null)
		{
			string section = "Inspiration - " + pack.DisplayName;
			pack.ProxySourcesEntry = _mainConfig.Bind(section, "External Sources", string.Empty, new ConfigDescription("Visual editor for generated external Inspiration sources. Real values are stored in Configs.", null, new ConfigurationManagerAttributes
			{
				DispName = "",
				HideSettingName = true,
				HideDefaultButton = true,
				CustomDrawer = (ConfigEntryBase _) =>
				{
					if (!authority.IsSourceOfTruth) return;
					DrawCombinedConfig(pack.DisplayName, pack.GeneratedSourcesConfig, pack.GeneratedConsumersConfig, pack.DefaultSourcesRaw, pack.DefaultConsumersRaw);
				}
			}));
			var display = pack.ProxySourcesEntry.Description.Tags.OfType<ConfigurationManagerAttributes>().First();
			ValheimCommon.ConfigLabels.Track(_ =>
			{
				display.Category = T("ms_external_title", pack.DisplayName);
				display.Description = T("ms_external_description");
			});
			pack.ProxyConsumersEntry = _mainConfig.Bind(section, "External Consumers", string.Empty, new ConfigDescription("Visual editor for generated external Inspiration consumers. Real values are stored in Configs.", null, new ConfigurationManagerAttributes
			{
				DispName = "",
				HideSettingName = true,
				HideDefaultButton = true,
				Browsable = false
			}));
		}
	}

	private static string BuildDisplayNameFromPackId(string packId)
	{
		if (string.IsNullOrWhiteSpace(packId))
		{
			return "External";
		}
		string text = packId;
		if (text.EndsWith(".Inspiration", StringComparison.OrdinalIgnoreCase))
		{
			text = text.Substring(0, text.Length - ".Inspiration".Length);
		}
		text = text.Replace("_", " ").Replace("-", " ").Replace(".", " ")
			.Trim();
		if (string.IsNullOrWhiteSpace(text))
		{
			return packId;
		}
		return text;
	}

	public static bool IsSystemEnabled()
	{
		return _enableInspirationSystem?.Value ?? true;
	}

	public static float GetProgressPerPoint()
	{
		return Mathf.Max(1f, _inspirationProgressPerPoint?.Value ?? 120f);
	}

	public static float GetBaseGainPerSecond()
	{
		return Mathf.Max(0f, _inspirationBaseGainPerSecond?.Value ?? 1f);
	}

	public static int GetBaseMaxPoints()
	{
		return Mathf.Clamp(_inspirationBaseMaxPoints?.Value ?? 1, 0, 8);
	}

	public static bool IsCustomUiEnabled()
	{
		return _enableCustomUi?.Value ?? true;
	}

	public static float GetUiPosX()
	{
		return _inspirationUiPosX?.Value ?? 200f;
	}

	public static float GetUiPosY()
	{
		return _inspirationUiPosY?.Value ?? 185f;
	}

	public static float GetUiIconScale()
	{
		return _inspirationUiIconScale?.Value ?? 2.3f;
	}

	public static float GetUiTextOffsetX()
	{
		return _inspirationUiTextOffsetX?.Value ?? 0f;
	}

	public static float GetUiTextOffsetY()
	{
		return _inspirationUiTextOffsetY?.Value ?? (-49f);
	}

	public static int GetUiTextFontSize()
	{
		return _inspirationUiTextFontSize?.Value ?? 9;
	}

	public static string GetUiTextColor()
	{
		return _inspirationUiTextColor?.Value ?? "#FFFFFF";
	}

	public static string GetUiProgressTextMode()
	{
		return _inspirationUiProgressTextMode?.Value ?? "Percent";
	}

	public static bool IsPointGainFxEnabled()
	{
		return _enableInspirationPointGainFx?.Value ?? true;
	}

	private static string BuildDefaultSourcesConfig()
	{
		return string.Join("\n", "Inspiration Ring SE|StatusEffect|SE_InspirationTrinket_DO|false|600|0", "Inspiration Ring Mistlands|ItemStat|ArmorInspirationTrinketMistlands_DO|false|20|0", "Inspiration Ring Ashlands|ItemStat|ArmorInspirationTrinketAshlands_DO|false|20|1", "Cookie Riko Moon SE|StatusEffect|SE_MoonCookieRiko_DO|false|20|0", "Cookie Riko Sun SE|StatusEffect|SE_SunCookieRiko_DO|false|20|1", "Mushroomcaller Tome|StatusEffect|SE_MushroomcallerTome_DO|true|50|1", "Deathcaller Tome|StatusEffect|SE_DeathcallerTome_DO|true|60|2", "Frostcaller Tome|StatusEffect|SE_FrostcallerTome_DO|true|30|3", "Firecaller Tome|StatusEffect|SE_FirecallerTome_DO|true|80|1", "Stonecaller Tome|StatusEffect|SE_StonecallerTome_DO|true|60|2", "Lightcaller Tome|StatusEffect|SE_LightcallerTome_DO|true|20|4", "Stormcaller Tome|StatusEffect|SE_StormcallerTome_DO|true|100|1", "Lightcaller Set|StatusEffect|SE_LightcallerArmor_DO|false|20|1", "Totemcaller Utility|StatusEffect|SE_TotemcallerUtility_DO|false|10|0", "Windcaller Utility|StatusEffect|SE_WindcallerUtility_DO|false|10|1");
	}

	private static string BuildDefaultConsumersConfig()
	{
		return string.Join("\n", "Totemcaller Totemaku|StaffTotemcallerTotem_DO|0|1", "Totemcaller Boomerang|StaffTotemcallerBoomerang_DO|0|2", "Frostcaller Frostspike|StaffFrostcallerShotgun_DO|0|4", "Firecaller Orbit|StaffFirecallerRing_DO|0|2", "Windcaller Parasol|StaffWindcallerBuff_DO|0|3", "Lightcaller Candle|StaffLightcallerHeal_DO|1|2", "Lightcaller Luminaris|StaffLightcallerSphere_DO|0|1", "Stormcaller Thundersurge|StaffStormcallerShocker_DO|0|2", "Bloodcaller Concord|StaffBloodcallerHeal_DO|0|1", "Bloodcaller Requiem|StaffBloodcallerShotgun_DO|0|4");
	}

	private static ConfigEntry<T> BindSynced<T>(ConfigFile config, ConfigSync configSync, string section, string key, T defaultValue, string description, bool synchronizedSetting = true)
	{
		ConfigEntry<T> configEntry = config.Bind(section, key, defaultValue, description);
		if (configSync != null)
		{
			configSync.AddConfigEntry(configEntry).SynchronizedConfig = synchronizedSetting;
		}
		return configEntry;
	}

	private static ConfigEntry<T> BindSynced<T>(ConfigFile config, ConfigSync configSync, string section, string key, T defaultValue, ConfigDescription description, bool synchronizedSetting = true)
	{
		ConfigEntry<T> configEntry = config.Bind(section, key, defaultValue, description);
		if (configSync != null)
		{
			configSync.AddConfigEntry(configEntry).SynchronizedConfig = synchronizedSetting;
		}
		return configEntry;
	}

	private static string EncodeRules()
	{
		using var stream = new MemoryStream();
		using var writer = new BinaryWriter(stream);
		foreach (var pack in ExternalPacks)
		{
			writer.Write(pack.GeneratedSourcesConfig.Value ?? "");
			writer.Write(pack.GeneratedConsumersConfig.Value ?? "");
		}
		writer.Flush();
		return Convert.ToBase64String(stream.ToArray());
	}

	private static void RebuildDefinitionsFromConfig()
	{
		if (externalRules == null) return;
		List<InspirationSystem.InspirationSourceDef> list = new List<InspirationSystem.InspirationSourceDef>();
		List<InspirationSystem.InspirationUsageDef> list2 = new List<InspirationSystem.InspirationUsageDef>();
		HashSet<string> keys = new HashSet<string>(StringComparer.Ordinal);
		HashSet<string> keys2 = new HashSet<string>(StringComparer.Ordinal);
		List<InspirationSystem.InspirationSourceDef> list3 = new List<InspirationSystem.InspirationSourceDef>();
		List<InspirationSystem.InspirationUsageDef> list4 = new List<InspirationSystem.InspirationUsageDef>();
		ParseSourcesConfig(_sourcesConfig?.Value, list3);
		ParseConsumersConfig(_consumersConfig?.Value, list4);
		AddSourcesWithDuplicateProtection(list3, list, keys, isMainConfig: true);
		AddConsumersWithDuplicateProtection(list4, list2, keys2, isMainConfig: true);
		// A server may have definition packs absent on the client.
		string raw = authority.IsSourceOfTruth ? EncodeRules() : externalRules.Value;
		if (raw.Length > 0)
		{
			using var reader = new BinaryReader(new MemoryStream(Convert.FromBase64String(raw)));
			while (reader.BaseStream.Position < reader.BaseStream.Length)
			{
				var sources = new List<InspirationSystem.InspirationSourceDef>();
				var consumers = new List<InspirationSystem.InspirationUsageDef>();
				ParseSourcesConfig(reader.ReadString(), sources);
				ParseConsumersConfig(reader.ReadString(), consumers);
				AddSourcesWithDuplicateProtection(sources, list, keys, isMainConfig: false);
				AddConsumersWithDuplicateProtection(consumers, list2, keys2, isMainConfig: false);
			}
		}
		InspirationSystem.SetDefinitions(list, list2);
		Log($"Definitions rebuilt. Sources={list.Count}, Consumers={list2.Count}, ExternalPacks={ExternalPacks.Count}.");
	}

	private static void AddSourcesWithDuplicateProtection(List<InspirationSystem.InspirationSourceDef> input, List<InspirationSystem.InspirationSourceDef> output, HashSet<string> keys, bool isMainConfig)
	{
		if (input == null || output == null || keys == null)
		{
			return;
		}
		for (int i = 0; i < input.Count; i++)
		{
			InspirationSystem.InspirationSourceDef inspirationSourceDef = input[i];
			if (inspirationSourceDef != null && !string.IsNullOrWhiteSpace(inspirationSourceDef.SourceName))
			{
				string text = inspirationSourceDef.SourceType.ToString() + ":" + inspirationSourceDef.SourceName;
				if (!keys.Add(text))
				{
					Log("Skipped duplicate Inspiration source '" + text + "' from " + (isMainConfig ? "main config" : "external config") + ".");
				}
				else
				{
					output.Add(inspirationSourceDef);
				}
			}
		}
	}

	private static void AddConsumersWithDuplicateProtection(List<InspirationSystem.InspirationUsageDef> input, List<InspirationSystem.InspirationUsageDef> output, HashSet<string> keys, bool isMainConfig)
	{
		if (input == null || output == null || keys == null)
		{
			return;
		}
		for (int i = 0; i < input.Count; i++)
		{
			InspirationSystem.InspirationUsageDef inspirationUsageDef = input[i];
			if (inspirationUsageDef != null && !string.IsNullOrWhiteSpace(inspirationUsageDef.PrefabName))
			{
				string prefabName = inspirationUsageDef.PrefabName;
				if (!keys.Add(prefabName))
				{
					Log("Skipped duplicate Inspiration consumer '" + prefabName + "' from " + (isMainConfig ? "main config" : "external config") + ".");
				}
				else
				{
					output.Add(inspirationUsageDef);
				}
			}
		}
	}

	private static void ParseSourcesConfig(string raw, List<InspirationSystem.InspirationSourceDef> result)
	{
		if (string.IsNullOrWhiteSpace(raw) || result == null)
		{
			return;
		}
		string[] array = raw.Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (string.IsNullOrWhiteSpace(text) || text.StartsWith("#", StringComparison.Ordinal))
			{
				continue;
			}
			string[] array2 = text.Split('|');
			if (array2.Length >= 6)
			{
				string text2 = array2[0].Trim();
				if (!TryParseSourceType(array2[1], out var sourceType))
				{
					Log($"Invalid source type in line {i + 1}: '{array2[1]}'");
					continue;
				}
				string text3 = array2[2].Trim();
				if (string.IsNullOrWhiteSpace(text3))
				{
					Log($"Empty source name in line {i + 1}: '{text}'");
					continue;
				}
				bool activatesInspiration = ParseBoolSafe(array2[3], fallback: false);
				float inspirationGainPercentBonus = ParseFloatSafe(array2[4], 0f);
				int maxInspirationBonus = ParseIntSafe(array2[5], 0);
				result.Add(new InspirationSystem.InspirationSourceDef
				{
					DisplayName = (string.IsNullOrWhiteSpace(text2) ? text3 : text2),
					Name = text3,
					SourceType = sourceType,
					SourceName = text3,
					ActivatesInspiration = activatesInspiration,
					InspirationGainPercentBonus = inspirationGainPercentBonus,
					MaxInspirationBonus = maxInspirationBonus
				});
			}
			else if (array2.Length >= 5)
			{
				if (!TryParseSourceType(array2[0], out var sourceType2))
				{
					Log($"Invalid source type in line {i + 1}: '{array2[0]}'");
					continue;
				}
				string text4 = array2[1].Trim();
				if (string.IsNullOrWhiteSpace(text4))
				{
					Log($"Empty source name in line {i + 1}: '{text}'");
					continue;
				}
				bool activatesInspiration2 = ParseBoolSafe(array2[2], fallback: false);
				float inspirationGainPercentBonus2 = ParseFloatSafe(array2[3], 0f);
				int maxInspirationBonus2 = ParseIntSafe(array2[4], 0);
				result.Add(new InspirationSystem.InspirationSourceDef
				{
					DisplayName = text4,
					Name = text4,
					SourceType = sourceType2,
					SourceName = text4,
					ActivatesInspiration = activatesInspiration2,
					InspirationGainPercentBonus = inspirationGainPercentBonus2,
					MaxInspirationBonus = maxInspirationBonus2
				});
			}
			else
			{
				Log($"Invalid source config line {i + 1}: '{text}'");
			}
		}
	}

	private static void ParseConsumersConfig(string raw, List<InspirationSystem.InspirationUsageDef> result)
	{
		if (string.IsNullOrWhiteSpace(raw) || result == null)
		{
			return;
		}
		string[] array = raw.Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (string.IsNullOrWhiteSpace(text) || text.StartsWith("#", StringComparison.Ordinal))
			{
				continue;
			}
			string[] array2 = text.Split('|');
			if (array2.Length >= 4)
			{
				string text2 = array2[0].Trim();
				string text3 = array2[1].Trim();
				if (string.IsNullOrWhiteSpace(text3))
				{
					Log($"Empty consumer prefab name in line {i + 1}: '{text}'");
					continue;
				}
				int num = Mathf.Max(0, ParseIntSafe(array2[2], 0));
				int num2 = Mathf.Max(0, ParseIntSafe(array2[3], 0));
				result.Add(new InspirationSystem.InspirationUsageDef
				{
					DisplayName = (string.IsNullOrWhiteSpace(text2) ? text3 : text2),
					PrefabName = text3,
					PrimaryInspirationCost = num,
					SecondaryInspirationCost = num2,
					PrimaryUsesInspiration = (num > 0),
					SecondaryUsesInspiration = (num2 > 0)
				});
			}
			else if (array2.Length >= 3)
			{
				string text4 = array2[0].Trim();
				if (string.IsNullOrWhiteSpace(text4))
				{
					Log($"Empty consumer prefab name in line {i + 1}: '{text}'");
					continue;
				}
				int num3 = Mathf.Max(0, ParseIntSafe(array2[1], 0));
				int num4 = Mathf.Max(0, ParseIntSafe(array2[2], 0));
				result.Add(new InspirationSystem.InspirationUsageDef
				{
					DisplayName = text4,
					PrefabName = text4,
					PrimaryInspirationCost = num3,
					SecondaryInspirationCost = num4,
					PrimaryUsesInspiration = (num3 > 0),
					SecondaryUsesInspiration = (num4 > 0)
				});
			}
			else
			{
				Log($"Invalid consumer config line {i + 1}: '{text}'");
			}
		}
	}

	private static bool TryParseSourceType(string raw, out InspirationSystem.InspirationSourceType sourceType)
	{
		sourceType = InspirationSystem.InspirationSourceType.StatusEffect;
		if (string.IsNullOrWhiteSpace(raw))
		{
			return false;
		}
		string a = raw.Trim().Replace(" ", "").Replace("_", "")
			.Replace("-", "");
		if (string.Equals(a, "StatusEffect", StringComparison.OrdinalIgnoreCase))
		{
			sourceType = InspirationSystem.InspirationSourceType.StatusEffect;
			return true;
		}
		if (string.Equals(a, "Item", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "ItemStat", StringComparison.OrdinalIgnoreCase))
		{
			sourceType = InspirationSystem.InspirationSourceType.Item;
			return true;
		}
		return false;
	}

	private static bool ParseBoolSafe(string raw, bool fallback)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return fallback;
		}
		string text = raw.Trim();
		if (bool.TryParse(text, out var result))
		{
			return result;
		}
		if (string.Equals(text, "1", StringComparison.OrdinalIgnoreCase) || string.Equals(text, "yes", StringComparison.OrdinalIgnoreCase) || string.Equals(text, "on", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (string.Equals(text, "0", StringComparison.OrdinalIgnoreCase) || string.Equals(text, "no", StringComparison.OrdinalIgnoreCase) || string.Equals(text, "off", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		return fallback;
	}

	private static int ParseIntSafe(string raw, int fallback)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return fallback;
		}
		if (int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return result;
		}
		return fallback;
	}

	private static float ParseFloatSafe(string raw, float fallback)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return fallback;
		}
		if (float.TryParse(raw.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return result;
		}
		return fallback;
	}

	private static void DrawCombinedConfig(string modName, ConfigEntryBase sourcesEntry, ConfigEntryBase consumersEntry, string defaultSourcesRaw, string defaultConsumersRaw)
	{
		GUILayout.BeginVertical("box");
		GUILayout.Label(string.IsNullOrWhiteSpace(modName) ? T("ms_editor_inspiration") : modName, new GUIStyle(GUI.skin.label)
		{
			fontStyle = FontStyle.Bold
		});
		GUILayout.Space(4f);
		DrawSourcesConfig(sourcesEntry, defaultSourcesRaw, T("ms_editor_sources"));
		GUILayout.Space(6f);
		DrawConsumersConfig(consumersEntry, defaultConsumersRaw, T("ms_editor_consumers"));
		GUILayout.EndVertical();
	}

	private static void DrawSourcesConfig(ConfigEntryBase entry, string defaultRaw, string title)
	{
		List<EditableSourceRow> list = ParseEditableSourceRows((entry.BoxedValue as string) ?? string.Empty);
		Dictionary<string, EditableSourceRow> dictionary = BuildSourceRowsByName(defaultRaw);
		bool flag = false;
		GUILayout.BeginVertical("box");
		GUILayout.BeginHorizontal();
		GUILayout.Label(string.IsNullOrWhiteSpace(title) ? T("ms_editor_inspiration_sources") : title);
		GUILayout.FlexibleSpace();
		if (GUILayout.Button(T("vc_editor_restore_all_defaults"), GUILayout.Width(150f)))
		{
			entry.BoxedValue = defaultRaw ?? string.Empty;
			ExpandedSourceRows.Clear();
			RebuildDefinitionsFromConfig();
			GUILayout.EndHorizontal();
			GUILayout.EndVertical();
			return;
		}
		GUILayout.EndHorizontal();
		for (int i = 0; i < list.Count; i++)
		{
			EditableSourceRow editableSourceRow = list[i];
			string item = "source_" + i;
			bool flag2 = ExpandedSourceRows.Contains(item);
			bool flag3 = dictionary.TryGetValue(editableSourceRow.SourceName ?? string.Empty, out var value);
			bool flag4 = flag3 && !EditableSourceRowsEqual(editableSourceRow, value);
			bool flag5 = !flag3;
			string text = (string.IsNullOrWhiteSpace(editableSourceRow.DisplayName) ? editableSourceRow.SourceName : editableSourceRow.DisplayName);
			string text2 = (editableSourceRow.ActivatesInspiration ? T("ms_editor_activates") : T("ms_editor_bonus_only"));
			string text3 = T("ms_editor_source_row", EditorName(text),
				SourceTypeDisplayOptions.Values[NormalizeSourceTypeForConfig(editableSourceRow.SourceTypeRaw) == "ItemStat" ? 1 : 0],
				text2, editableSourceRow.GainPercentRaw, editableSourceRow.MaxBonusRaw);
			if (flag5)
			{
				text3 = "<color=#86D9FF>" + text3 + "</color>";
			}
			else if (flag4)
			{
				text3 = "<color=#FFD37A>" + text3 + "</color>";
			}
			GUILayout.BeginHorizontal("box");
			if (GUILayout.Button(flag2 ? "▼" : "▶", GUILayout.Width(28f)))
			{
				if (flag2)
				{
					ExpandedSourceRows.Remove(item);
				}
				else
				{
					ExpandedSourceRows.Add(item);
				}
			}
			GUILayout.Label(text3, new GUIStyle(GUI.skin.label)
			{
				richText = true
			});
			if (!flag5 && GUILayout.Button(T("vc_editor_reset"), GUILayout.Width(64f)))
			{
				editableSourceRow.DisplayName = value.DisplayName;
				editableSourceRow.SourceTypeRaw = value.SourceTypeRaw;
				editableSourceRow.SourceName = value.SourceName;
				editableSourceRow.ActivatesInspiration = value.ActivatesInspiration;
				editableSourceRow.GainPercentRaw = value.GainPercentRaw;
				editableSourceRow.MaxBonusRaw = value.MaxBonusRaw;
				flag = true;
			}
			if (GUILayout.Button(T("vc_editor_remove"), GUILayout.Width(68f)))
			{
				list.RemoveAt(i);
				flag = true;
				i--;
				GUILayout.EndHorizontal();
				continue;
			}
			GUILayout.EndHorizontal();
			if (flag2)
			{
				GUILayout.BeginVertical("box");
				flag |= DrawStringField(T("vc_editor_display_name"), ref editableSourceRow.DisplayName, displayName: true);
				flag |= DrawSourceTypeField(editableSourceRow);
				flag |= DrawStringField(T("vc_editor_source_name"), ref editableSourceRow.SourceName);
				bool activatesInspiration = editableSourceRow.ActivatesInspiration;
				editableSourceRow.ActivatesInspiration = GUILayout.Toggle(editableSourceRow.ActivatesInspiration, T("ms_editor_activates_inspiration"));
				if (activatesInspiration != editableSourceRow.ActivatesInspiration)
				{
					flag = true;
				}
				flag |= DrawStringField(T("ms_editor_gain_percent"), ref editableSourceRow.GainPercentRaw);
				flag |= DrawStringField(T("ms_editor_max_bonus"), ref editableSourceRow.MaxBonusRaw);
				GUILayout.EndVertical();
			}
		}
		GUILayout.Space(4f);
		if (GUILayout.Button(T("ms_editor_add_source")))
		{
			list.Add(new EditableSourceRow
			{
				DisplayName = "New Source",
				SourceTypeRaw = "StatusEffect",
				SourceName = "Prefab or Status Effect",
				ActivatesInspiration = false,
				GainPercentRaw = "0",
				MaxBonusRaw = "0"
			});
			flag = true;
		}
		GUILayout.EndVertical();
		if (flag)
		{
			entry.BoxedValue = SerializeEditableSourceRows(list);
		}
	}

	private static void DrawConsumersConfig(ConfigEntryBase entry, string defaultRaw, string title)
	{
		List<EditableConsumerRow> list = ParseEditableConsumerRows((entry.BoxedValue as string) ?? string.Empty);
		Dictionary<string, EditableConsumerRow> dictionary = BuildConsumerRowsByPrefab(defaultRaw);
		bool flag = false;
		GUILayout.BeginVertical("box");
		GUILayout.BeginHorizontal();
		GUILayout.Label(string.IsNullOrWhiteSpace(title) ? T("ms_editor_inspiration_consumers") : title);
		GUILayout.FlexibleSpace();
		if (GUILayout.Button(T("vc_editor_restore_all_defaults"), GUILayout.Width(150f)))
		{
			entry.BoxedValue = defaultRaw ?? string.Empty;
			ExpandedConsumerRows.Clear();
			RebuildDefinitionsFromConfig();
			GUILayout.EndHorizontal();
			GUILayout.EndVertical();
			return;
		}
		GUILayout.EndHorizontal();
		for (int i = 0; i < list.Count; i++)
		{
			EditableConsumerRow editableConsumerRow = list[i];
			string item = "consumer_" + i;
			bool flag2 = ExpandedConsumerRows.Contains(item);
			bool flag3 = dictionary.TryGetValue(editableConsumerRow.PrefabName ?? string.Empty, out var value);
			bool flag4 = flag3 && !EditableConsumerRowsEqual(editableConsumerRow, value);
			bool flag5 = !flag3;
			string text = (string.IsNullOrWhiteSpace(editableConsumerRow.DisplayName) ? editableConsumerRow.PrefabName : editableConsumerRow.DisplayName);
			string text2 = T("ms_editor_consumer_row", EditorName(text), editableConsumerRow.PrimaryCostRaw, editableConsumerRow.SecondaryCostRaw);
			if (flag5)
			{
				text2 = "<color=#86D9FF>" + text2 + "</color>";
			}
			else if (flag4)
			{
				text2 = "<color=#FFD37A>" + text2 + "</color>";
			}
			GUILayout.BeginHorizontal("box");
			if (GUILayout.Button(flag2 ? "▼" : "▶", GUILayout.Width(28f)))
			{
				if (flag2)
				{
					ExpandedConsumerRows.Remove(item);
				}
				else
				{
					ExpandedConsumerRows.Add(item);
				}
			}
			GUILayout.Label(text2, new GUIStyle(GUI.skin.label)
			{
				richText = true
			});
			if (!flag5 && GUILayout.Button(T("vc_editor_reset"), GUILayout.Width(64f)))
			{
				editableConsumerRow.DisplayName = value.DisplayName;
				editableConsumerRow.PrefabName = value.PrefabName;
				editableConsumerRow.PrimaryCostRaw = value.PrimaryCostRaw;
				editableConsumerRow.SecondaryCostRaw = value.SecondaryCostRaw;
				flag = true;
			}
			if (GUILayout.Button(T("vc_editor_remove"), GUILayout.Width(68f)))
			{
				list.RemoveAt(i);
				flag = true;
				i--;
				GUILayout.EndHorizontal();
				continue;
			}
			GUILayout.EndHorizontal();
			if (flag2)
			{
				GUILayout.BeginVertical("box");
				flag |= DrawStringField(T("vc_editor_display_name"), ref editableConsumerRow.DisplayName, displayName: true);
				flag |= DrawStringField(T("ms_editor_prefab_name"), ref editableConsumerRow.PrefabName);
				flag |= DrawStringField(T("ms_editor_primary_cost"), ref editableConsumerRow.PrimaryCostRaw);
				flag |= DrawStringField(T("ms_editor_secondary_cost"), ref editableConsumerRow.SecondaryCostRaw);
				GUILayout.EndVertical();
			}
		}
		GUILayout.Space(4f);
		if (GUILayout.Button(T("ms_editor_add_consumer")))
		{
			list.Add(new EditableConsumerRow
			{
				DisplayName = "New Consumer",
				PrefabName = "PrefabNameHere",
				PrimaryCostRaw = "0",
				SecondaryCostRaw = "0"
			});
			flag = true;
		}
		GUILayout.EndVertical();
		if (flag)
		{
			entry.BoxedValue = SerializeEditableConsumerRows(list);
		}
	}

	private static Dictionary<string, EditableSourceRow> BuildSourceRowsByName(string raw)
	{
		Dictionary<string, EditableSourceRow> dictionary = new Dictionary<string, EditableSourceRow>();
		List<EditableSourceRow> list = ParseEditableSourceRows(raw);
		for (int i = 0; i < list.Count; i++)
		{
			EditableSourceRow editableSourceRow = list[i];
			if (editableSourceRow != null && !string.IsNullOrWhiteSpace(editableSourceRow.SourceName))
			{
				dictionary[editableSourceRow.SourceName] = editableSourceRow;
			}
		}
		return dictionary;
	}

	private static Dictionary<string, EditableConsumerRow> BuildConsumerRowsByPrefab(string raw)
	{
		Dictionary<string, EditableConsumerRow> dictionary = new Dictionary<string, EditableConsumerRow>();
		List<EditableConsumerRow> list = ParseEditableConsumerRows(raw);
		for (int i = 0; i < list.Count; i++)
		{
			EditableConsumerRow editableConsumerRow = list[i];
			if (editableConsumerRow != null && !string.IsNullOrWhiteSpace(editableConsumerRow.PrefabName))
			{
				dictionary[editableConsumerRow.PrefabName] = editableConsumerRow;
			}
		}
		return dictionary;
	}

	private static bool EditableSourceRowsEqual(EditableSourceRow a, EditableSourceRow b)
	{
		if (a == null || b == null)
		{
			return false;
		}
		if (string.Equals(a.DisplayName ?? string.Empty, b.DisplayName ?? string.Empty, StringComparison.Ordinal) && string.Equals(NormalizeSourceTypeForConfig(a.SourceTypeRaw), NormalizeSourceTypeForConfig(b.SourceTypeRaw), StringComparison.Ordinal) && string.Equals(a.SourceName ?? string.Empty, b.SourceName ?? string.Empty, StringComparison.Ordinal) && a.ActivatesInspiration == b.ActivatesInspiration && string.Equals(NormalizeFloatText(a.GainPercentRaw, "0"), NormalizeFloatText(b.GainPercentRaw, "0"), StringComparison.Ordinal))
		{
			return string.Equals(NormalizeIntText(a.MaxBonusRaw, "0"), NormalizeIntText(b.MaxBonusRaw, "0"), StringComparison.Ordinal);
		}
		return false;
	}

	private static bool EditableConsumerRowsEqual(EditableConsumerRow a, EditableConsumerRow b)
	{
		if (a == null || b == null)
		{
			return false;
		}
		if (string.Equals(a.DisplayName ?? string.Empty, b.DisplayName ?? string.Empty, StringComparison.Ordinal) && string.Equals(a.PrefabName ?? string.Empty, b.PrefabName ?? string.Empty, StringComparison.Ordinal) && string.Equals(NormalizeIntText(a.PrimaryCostRaw, "0"), NormalizeIntText(b.PrimaryCostRaw, "0"), StringComparison.Ordinal))
		{
			return string.Equals(NormalizeIntText(a.SecondaryCostRaw, "0"), NormalizeIntText(b.SecondaryCostRaw, "0"), StringComparison.Ordinal);
		}
		return false;
	}

	private static string EditorName(string value) => value switch
	{
		"Inspiration Ring SE" => T("ms_row_inspiration_ring_se"),
		"Inspiration Ring Mistlands" => T("ms_row_inspiration_ring_mistlands"),
		"Inspiration Ring Ashlands" => T("ms_row_inspiration_ring_ashlands"),
		"Cookie Riko Moon SE" => T("ms_row_cookie_riko_moon_se"),
		"Cookie Riko Sun SE" => T("ms_row_cookie_riko_sun_se"),
		"Mushroomcaller Tome" => T("ms_row_mushroomcaller_tome"),
		"Deathcaller Tome" => T("ms_row_deathcaller_tome"),
		"Frostcaller Tome" => T("ms_row_frostcaller_tome"),
		"Firecaller Tome" => T("ms_row_firecaller_tome"),
		"Stonecaller Tome" => T("ms_row_stonecaller_tome"),
		"Lightcaller Tome" => T("ms_row_lightcaller_tome"),
		"Stormcaller Tome" => T("ms_row_stormcaller_tome"),
		"Lightcaller Set" => T("ms_row_lightcaller_set"),
		"Totemcaller Utility" => T("ms_row_totemcaller_utility"),
		"Windcaller Utility" => T("ms_row_windcaller_utility"),
		"Totemcaller Totemaku" => T("ms_row_totemcaller_totemaku"),
		"Totemcaller Boomerang" => T("ms_row_totemcaller_boomerang"),
		"Frostcaller Frostspike" => T("ms_row_frostcaller_frostspike"),
		"Firecaller Orbit" => T("ms_row_firecaller_orbit"),
		"Windcaller Parasol" => T("ms_row_windcaller_parasol"),
		"Lightcaller Candle" => T("ms_row_lightcaller_candle"),
		"Lightcaller Luminaris" => T("ms_row_lightcaller_luminaris"),
		"Stormcaller Thundersurge" => T("ms_row_stormcaller_thundersurge"),
		"Bloodcaller Concord" => T("ms_row_bloodcaller_concord"),
		"Bloodcaller Requiem" => T("ms_row_bloodcaller_requiem"),
		"New Source" => T("ms_row_new_source"),
		"New Consumer" => T("ms_row_new_consumer"),
		_ => FieldHint(value)
	};

	private static bool DrawStringField(string label, ref string value, bool displayName = false)
	{
		GUILayout.BeginHorizontal();
		GUILayout.Label(label, GUILayout.Width(135f));
		string shown = (displayName ? EditorName(value) : FieldHint(value)) ?? string.Empty;
		string text = GUILayout.TextField(shown);
		GUILayout.EndHorizontal();
		if (string.Equals(text, shown, StringComparison.Ordinal))
		{
			return false;
		}
		value = text;
		return true;
	}

	private static bool DrawSourceTypeField(EditableSourceRow row)
	{
		int num = (IsItemSourceTypeRaw(row.SourceTypeRaw) ? 1 : 0);
		GUILayout.BeginHorizontal();
		GUILayout.Label(T("vc_editor_source_type"), GUILayout.Width(135f));
		int num2 = GUILayout.SelectionGrid(num, SourceTypeDisplayOptions.Values, 2);
		GUILayout.EndHorizontal();
		if (num2 == num)
		{
			return false;
		}
		row.SourceTypeRaw = ((num2 == 1) ? "ItemStat" : "StatusEffect");
		return true;
	}

	private static bool IsItemSourceTypeRaw(string raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return false;
		}
		string a = raw.Trim().Replace(" ", "").Replace("_", "")
			.Replace("-", "");
		if (!string.Equals(a, "Item", StringComparison.OrdinalIgnoreCase))
		{
			return string.Equals(a, "ItemStat", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private static List<EditableSourceRow> ParseEditableSourceRows(string raw)
	{
		List<EditableSourceRow> list = new List<EditableSourceRow>();
		if (string.IsNullOrWhiteSpace(raw))
		{
			return list;
		}
		string[] array = raw.Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (!string.IsNullOrWhiteSpace(text) && !text.StartsWith("#", StringComparison.Ordinal))
			{
				string[] array2 = text.Split('|');
				if (array2.Length >= 6)
				{
					list.Add(new EditableSourceRow
					{
						DisplayName = array2[0].Trim(),
						SourceTypeRaw = NormalizeSourceTypeForConfig(array2[1]),
						SourceName = array2[2].Trim(),
						ActivatesInspiration = ParseBoolSafe(array2[3], fallback: false),
						GainPercentRaw = NormalizeFloatText(array2[4], "0"),
						MaxBonusRaw = NormalizeIntText(array2[5], "0")
					});
				}
				else if (array2.Length >= 5)
				{
					string text2 = array2[1].Trim();
					list.Add(new EditableSourceRow
					{
						DisplayName = text2,
						SourceTypeRaw = NormalizeSourceTypeForConfig(array2[0]),
						SourceName = text2,
						ActivatesInspiration = ParseBoolSafe(array2[2], fallback: false),
						GainPercentRaw = NormalizeFloatText(array2[3], "0"),
						MaxBonusRaw = NormalizeIntText(array2[4], "0")
					});
				}
			}
		}
		return list;
	}

	private static List<EditableConsumerRow> ParseEditableConsumerRows(string raw)
	{
		List<EditableConsumerRow> list = new List<EditableConsumerRow>();
		if (string.IsNullOrWhiteSpace(raw))
		{
			return list;
		}
		string[] array = raw.Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (!string.IsNullOrWhiteSpace(text) && !text.StartsWith("#", StringComparison.Ordinal))
			{
				string[] array2 = text.Split('|');
				if (array2.Length >= 4)
				{
					list.Add(new EditableConsumerRow
					{
						DisplayName = array2[0].Trim(),
						PrefabName = array2[1].Trim(),
						PrimaryCostRaw = NormalizeIntText(array2[2], "0"),
						SecondaryCostRaw = NormalizeIntText(array2[3], "0")
					});
				}
				else if (array2.Length >= 3)
				{
					string text2 = array2[0].Trim();
					list.Add(new EditableConsumerRow
					{
						DisplayName = text2,
						PrefabName = text2,
						PrimaryCostRaw = NormalizeIntText(array2[1], "0"),
						SecondaryCostRaw = NormalizeIntText(array2[2], "0")
					});
				}
			}
		}
		return list;
	}

	private static string SerializeEditableSourceRows(List<EditableSourceRow> rows)
	{
		if (rows == null || rows.Count == 0)
		{
			return string.Empty;
		}
		List<string> list = new List<string>();
		for (int i = 0; i < rows.Count; i++)
		{
			EditableSourceRow editableSourceRow = rows[i];
			if (editableSourceRow != null)
			{
				string text = SanitizeConfigField(editableSourceRow.SourceName);
				if (!string.IsNullOrWhiteSpace(text))
				{
					string text2 = SanitizeConfigField(string.IsNullOrWhiteSpace(editableSourceRow.DisplayName) ? text : editableSourceRow.DisplayName);
					string text3 = NormalizeSourceTypeForConfig(editableSourceRow.SourceTypeRaw);
					string text4 = (editableSourceRow.ActivatesInspiration ? "true" : "false");
					string text5 = NormalizeFloatText(editableSourceRow.GainPercentRaw, "0");
					string text6 = NormalizeIntText(editableSourceRow.MaxBonusRaw, "0");
					list.Add(text2 + "|" + text3 + "|" + text + "|" + text4 + "|" + text5 + "|" + text6);
				}
			}
		}
		return string.Join("\n", list);
	}

	private static string SerializeEditableConsumerRows(List<EditableConsumerRow> rows)
	{
		if (rows == null || rows.Count == 0)
		{
			return string.Empty;
		}
		List<string> list = new List<string>();
		for (int i = 0; i < rows.Count; i++)
		{
			EditableConsumerRow editableConsumerRow = rows[i];
			if (editableConsumerRow != null)
			{
				string text = SanitizeConfigField(editableConsumerRow.PrefabName);
				if (!string.IsNullOrWhiteSpace(text))
				{
					string text2 = SanitizeConfigField(string.IsNullOrWhiteSpace(editableConsumerRow.DisplayName) ? text : editableConsumerRow.DisplayName);
					string text3 = NormalizeIntText(editableConsumerRow.PrimaryCostRaw, "0");
					string text4 = NormalizeIntText(editableConsumerRow.SecondaryCostRaw, "0");
					list.Add(text2 + "|" + text + "|" + text3 + "|" + text4);
				}
			}
		}
		return string.Join("\n", list);
	}

	private static string NormalizeSourceTypeForConfig(string raw)
	{
		if (IsItemSourceTypeRaw(raw))
		{
			return "ItemStat";
		}
		return "StatusEffect";
	}

	private static string NormalizeIntText(string raw, string fallback)
	{
		return Mathf.Max(0, ParseIntSafe(raw, ParseIntSafe(fallback, 0))).ToString(CultureInfo.InvariantCulture);
	}

	private static string NormalizeFloatText(string raw, string fallback)
	{
		return ParseFloatSafe(raw, ParseFloatSafe(fallback, 0f)).ToString("0.##", CultureInfo.InvariantCulture);
	}

	private static string SanitizeConfigField(string raw)
	{
		if (string.IsNullOrEmpty(raw))
		{
			return string.Empty;
		}
		return raw.Replace("|", "").Replace("\r", "").Replace("\n", "")
			.Trim();
	}
}
