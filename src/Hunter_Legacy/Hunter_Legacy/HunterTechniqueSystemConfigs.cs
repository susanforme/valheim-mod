using static ValheimCommon.UiText;
using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using ServerSync;
using UnityEngine;

namespace Hunter_Legacy;

public static class HunterTechniqueSystemConfigs
{
	private sealed class EditableActivationRow
	{
		public string DisplayName;
		public string SourceTypeRaw;
		public string SourceName;
		public string TechniqueRaw;
	}

	private sealed class EditableProgressModifierRow
	{
		public string DisplayName;
		public string SourceTypeRaw;
		public string SourceName;
		public string TechniqueRaw;
		public string MaxProgressModifierRaw;
	}

	private sealed class EditableOnProcRow
	{
		public string DisplayName;
		public string SourceTypeRaw;
		public string SourceName;
		public string TriggerTechniqueRaw;
		public string StatusEffectName;
	}

	public sealed class HunterTechniqueDef
	{
		public HunterTechniqueType TechniqueType;
		public string OwnerNameKey;
		public string TechniqueNameKey;
		public string IconAssetName;
		public string ReadyIconAssetName;
		public int BaseMaxProgress;
	}

	public sealed class HunterTechniqueActivationSourceDef
	{
		public string DisplayName;
		public HunterTechniqueSourceType SourceType;
		public string SourceName;
		public HunterTechniqueType TechniqueType;
	}

	public sealed class HunterTechniqueProgressModifierSourceDef
	{
		public string DisplayName;
		public HunterTechniqueSourceType SourceType;
		public string SourceName;
		public HunterTechniqueType TechniqueType;
		public int MaxProgressModifier;
	}

	public sealed class HunterTechniqueOnProcStatusEffectSourceDef
	{
		public string DisplayName;
		public HunterTechniqueSourceType SourceType;
		public string SourceName;
		public HunterTechniqueType TriggerTechnique;
		public string StatusEffectName;
	}

	private const bool EnableConfigDebugLogs = false;
	private const string ConfigSectionGeneral = "Hunter Technique System - General";
	private const string ConfigSectionSources = "Hunter Technique System - Sources";
	private const string ConfigSectionUI = "Hunter Technique System - UI";
	private const int MinProgressRequirement = 1;
	private const int MaxProgressRequirement = 999;
	private const string ArcherIconAssetName = "Class_Archer_DO";
	private const string CrossbowmanIconAssetName = "Class_Crossbowman_DO";
	private const string ArcherReadyIconAssetName = "Class_Archer_Ready_DO";
	private const string CrossbowmanReadyIconAssetName = "Class_Crossbowman_Ready_DO";
	private const string ArcherTechniqueOwnerNameKey = "$hunter_technique_owner_archer_DO";
	private const string CrossbowmanTechniqueOwnerNameKey = "$hunter_technique_owner_crossbowman_DO";
	private const string PhantomArrowTechniqueNameKey = "$hunter_technique_phantom_arrow_DO";
	private const string RapidReloadTechniqueNameKey = "$hunter_technique_rapid_reload_DO";
	private static ConfigFile _mainConfig;
	private static ConfigEntry<bool> _enableHunterTechniqueSystem;
	private static ConfigEntry<int> _archerBaseMaxProgress;
	private static ConfigEntry<int> _crossbowmanBaseMaxProgress;
	private static ConfigEntry<bool> _enableTechniqueFx;
	private static ConfigEntry<string> _activationSourcesConfig;
	private static ConfigEntry<string> _progressModifierSourcesConfig;
	private static ConfigEntry<string> _onProcStatusEffectSourcesConfig;
	private static ConfigEntry<bool> _enableCustomUi;
	private static ConfigEntry<float> _uiPosX;
	private static ConfigEntry<float> _uiPosY;
	private static ConfigEntry<float> _uiIconScale;
	private static ConfigEntry<float> _uiTextOffsetX;
	private static ConfigEntry<float> _uiTextOffsetY;
	private static ConfigEntry<int> _uiTextFontSize;
	private static ConfigEntry<string> _uiTextColor;
	private static bool _initialized;
	private static readonly List<HunterTechniqueDef> TechniqueDefs = new List<HunterTechniqueDef>();
	private static readonly List<HunterTechniqueActivationSourceDef> ActivationSourceDefs = new List<HunterTechniqueActivationSourceDef>();
	private static readonly List<HunterTechniqueProgressModifierSourceDef> ProgressModifierSourceDefs = new List<HunterTechniqueProgressModifierSourceDef>();
	private static readonly List<HunterTechniqueOnProcStatusEffectSourceDef> OnProcStatusEffectSourceDefs = new List<HunterTechniqueOnProcStatusEffectSourceDef>();
	private static readonly Options SourceTypeDisplayOptions = new("vc_editor_status_effect", "vc_editor_item");
	private static readonly Options TechniqueDisplayOptions = new("hl_editor_archer", "hl_editor_crossbowman");
	private static readonly Options TriggerTechniqueDisplayOptions = new("vc_editor_any", "hl_editor_archer", "hl_editor_crossbowman");
	private static readonly HashSet<string> ExpandedActivationRows = new HashSet<string>();
	private static readonly HashSet<string> ExpandedProgressModifierRows = new HashSet<string>();
	private static readonly HashSet<string> ExpandedOnProcRows = new HashSet<string>();
	public static event Action DefinitionsChanged;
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
		_enableHunterTechniqueSystem = BindSynced(_mainConfig, configSync, "Hunter Technique System - General", "Enable Hunter Technique System", defaultValue: true, "Enable or disable the Hunter Technique System.");
		_archerBaseMaxProgress = BindSynced(_mainConfig, configSync, "Hunter Technique System - General", "Archer Base Max Progress", 5, new ConfigDescription("Base number of successful hits required to ready the Archer technique.", new AcceptableValueRange<int>(1, 999)));
		_crossbowmanBaseMaxProgress = BindSynced(_mainConfig, configSync, "Hunter Technique System - General", "Crossbowman Base Max Progress", 5, new ConfigDescription("Base number of successful hits required to ready the Crossbowman technique.", new AcceptableValueRange<int>(1, 999)));
		_enableTechniqueFx = BindSynced(_mainConfig, configSync, "Hunter Technique System - General", "Enable Technique FX", defaultValue: true, "Enable visual and sound effects triggered by Hunter Techniques.");
		_activationSourcesConfig = BindSynced(_mainConfig, configSync, "Hunter Technique System - Sources", "Technique Sources Editor", BuildDefaultActivationSourcesConfig(), new ConfigDescription("Configure sources that activate Hunter Techniques.", null, new ConfigurationManagerAttributes
		{
			DispName = "",
			HideSettingName = true,
			HideDefaultButton = true,
			CustomDrawer = (ConfigEntryBase _) =>
			{
				DrawCombinedSourcesConfig();
			}
		}));
		_progressModifierSourcesConfig = BindSynced(_mainConfig, configSync, "Hunter Technique System - Sources", "Technique Progress Modifier Sources", BuildDefaultProgressModifierSourcesConfig(), new ConfigDescription("Configure sources that modify the number of successful hits required to ready Hunter Techniques.", null, new ConfigurationManagerAttributes
		{
			Browsable = false
		}));
		_onProcStatusEffectSourcesConfig = BindSynced(_mainConfig, configSync, "Hunter Technique System - Sources", "Technique On-Proc Status Effect Sources", BuildDefaultOnProcStatusEffectSourcesConfig(), new ConfigDescription("Configure sources that apply additional status effects when Hunter Techniques proc.", null, new ConfigurationManagerAttributes
		{
			Browsable = false
		}));
		_enableCustomUi = BindSynced(_mainConfig, configSync, "Hunter Technique System - UI", "Enable Custom UI", defaultValue: true, "Enable the custom Hunter Technique UI.", synchronizedSetting: false);
		_uiPosX = BindSynced(_mainConfig, configSync, "Hunter Technique System - UI", "UI Position X", 330f, "Horizontal position of the Hunter Technique UI.", synchronizedSetting: false);
		_uiPosY = BindSynced(_mainConfig, configSync, "Hunter Technique System - UI", "UI Position Y", 180f, "Vertical position of the Hunter Technique UI.", synchronizedSetting: false);
		_uiIconScale = BindSynced(_mainConfig, configSync, "Hunter Technique System - UI", "UI Icon Scale", 1.5f, "Scale of the Hunter Technique icon.", synchronizedSetting: false);
		_uiTextOffsetX = BindSynced(_mainConfig, configSync, "Hunter Technique System - UI", "UI Text Offset X", 0f, "Horizontal offset of the Hunter Technique progress text.", synchronizedSetting: false);
		_uiTextOffsetY = BindSynced(_mainConfig, configSync, "Hunter Technique System - UI", "UI Text Offset Y", -49f, "Vertical offset of the Hunter Technique progress text.", synchronizedSetting: false);
		_uiTextFontSize = BindSynced(_mainConfig, configSync, "Hunter Technique System - UI", "UI Text Font Size", 11, "Font size of the Hunter Technique progress text.", synchronizedSetting: false);
		_uiTextColor = BindSynced(_mainConfig, configSync, "Hunter Technique System - UI", "UI Text Color", "#FFFFFF", "Color of the Hunter Technique progress text.", synchronizedSetting: false);
		_enableHunterTechniqueSystem.SettingChanged += (object _, EventArgs _) =>
		{
			RebuildDefinitionsFromConfig();
		};
		_archerBaseMaxProgress.SettingChanged += (object _, EventArgs _) =>
		{
			RebuildDefinitionsFromConfig();
		};
		_crossbowmanBaseMaxProgress.SettingChanged += (object _, EventArgs _) =>
		{
			RebuildDefinitionsFromConfig();
		};
		_enableTechniqueFx.SettingChanged += (object _, EventArgs _) =>
		{
			RebuildDefinitionsFromConfig();
		};
		_activationSourcesConfig.SettingChanged += (object _, EventArgs _) =>
		{
			RebuildDefinitionsFromConfig();
		};
		_progressModifierSourcesConfig.SettingChanged += (object _, EventArgs _) =>
		{
			RebuildDefinitionsFromConfig();
		};
		_onProcStatusEffectSourcesConfig.SettingChanged += (object _, EventArgs _) =>
		{
			RebuildDefinitionsFromConfig();
		};
		RebuildDefinitionsFromConfig();
		_initialized = true;
		Log("HunterTechniqueSystemConfigs initialized.");
	}

	public static bool IsInitialized()
	{
		return _initialized;
	}

	public static bool IsSystemEnabled()
	{
		if (_initialized && _enableHunterTechniqueSystem != null)
		{
			return _enableHunterTechniqueSystem.Value;
		}
		return false;
	}

	public static bool IsTechniqueFxEnabled()
	{
		if (_initialized && _enableTechniqueFx != null)
		{
			return _enableTechniqueFx.Value;
		}
		return false;
	}

	public static bool IsCustomUiEnabled()
	{
		if (_initialized && _enableCustomUi != null)
		{
			return _enableCustomUi.Value;
		}
		return false;
	}

	public static float GetUiPosX()
	{
		return _uiPosX?.Value ?? 330f;
	}

	public static float GetUiPosY()
	{
		return _uiPosY?.Value ?? 180f;
	}

	public static float GetUiIconScale()
	{
		return _uiIconScale?.Value ?? 1.5f;
	}

	public static float GetUiTextOffsetX()
	{
		return _uiTextOffsetX?.Value ?? 0f;
	}

	public static float GetUiTextOffsetY()
	{
		return _uiTextOffsetY?.Value ?? (-49f);
	}

	public static int GetUiTextFontSize()
	{
		return Mathf.Clamp(_uiTextFontSize?.Value ?? 11, 1, 128);
	}

	public static string GetUiTextColor()
	{
		return _uiTextColor?.Value ?? "#FFFFFF";
	}

	public static IReadOnlyList<HunterTechniqueDef> GetTechniqueDefs()
	{
		return TechniqueDefs;
	}

	public static IReadOnlyList<HunterTechniqueActivationSourceDef> GetActivationSourceDefs()
	{
		return ActivationSourceDefs;
	}

	public static IReadOnlyList<HunterTechniqueProgressModifierSourceDef> GetProgressModifierSourceDefs()
	{
		return ProgressModifierSourceDefs;
	}

	public static IReadOnlyList<HunterTechniqueOnProcStatusEffectSourceDef> GetOnProcStatusEffectSourceDefs()
	{
		return OnProcStatusEffectSourceDefs;
	}

	public static HunterTechniqueDef GetTechniqueDef(HunterTechniqueType techniqueType)
	{
		for (int i = 0; i < TechniqueDefs.Count; i++)
		{
			HunterTechniqueDef hunterTechniqueDef = TechniqueDefs[i];
			if (hunterTechniqueDef != null && hunterTechniqueDef.TechniqueType == techniqueType)
			{
				return hunterTechniqueDef;
			}
		}
		return null;
	}

	private static void RebuildDefinitionsFromConfig()
	{
		TechniqueDefs.Clear();
		ActivationSourceDefs.Clear();
		ProgressModifierSourceDefs.Clear();
		OnProcStatusEffectSourceDefs.Clear();
		BuildTechniqueDefinitions(TechniqueDefs);
		List<HunterTechniqueActivationSourceDef> list = new List<HunterTechniqueActivationSourceDef>();
		ParseActivationSourcesConfig(_activationSourcesConfig?.Value, list);
		AddActivationSourcesWithDuplicateProtection(list, ActivationSourceDefs);
		List<HunterTechniqueProgressModifierSourceDef> list2 = new List<HunterTechniqueProgressModifierSourceDef>();
		ParseProgressModifierSourcesConfig(_progressModifierSourcesConfig?.Value, list2);
		AddProgressModifierSourcesWithDuplicateProtection(list2, ProgressModifierSourceDefs);
		List<HunterTechniqueOnProcStatusEffectSourceDef> list3 = new List<HunterTechniqueOnProcStatusEffectSourceDef>();
		ParseOnProcStatusEffectSourcesConfig(_onProcStatusEffectSourcesConfig?.Value, list3);
		AddOnProcSourcesWithDuplicateProtection(list3, OnProcStatusEffectSourceDefs);
		Log("Definitions rebuilt. " + $"Techniques={TechniqueDefs.Count}, " + $"ActivationSources={ActivationSourceDefs.Count}, " + $"ProgressModifierSources={ProgressModifierSourceDefs.Count}, " + $"OnProcStatusEffectSources={OnProcStatusEffectSourceDefs.Count}.");
		DefinitionsChanged?.Invoke();
	}

	private static void BuildTechniqueDefinitions(List<HunterTechniqueDef> output)
	{
		if (output != null)
		{
			output.Add(new HunterTechniqueDef
			{
				TechniqueType = HunterTechniqueType.Archer,
				OwnerNameKey = "$hunter_technique_owner_archer_DO",
				TechniqueNameKey = "$hunter_technique_phantom_arrow_DO",
				IconAssetName = "Class_Archer_DO",
				ReadyIconAssetName = "Class_Archer_Ready_DO",
				BaseMaxProgress = ClampProgress(_archerBaseMaxProgress?.Value ?? 5)
			});
			output.Add(new HunterTechniqueDef
			{
				TechniqueType = HunterTechniqueType.Crossbowman,
				OwnerNameKey = "$hunter_technique_owner_crossbowman_DO",
				TechniqueNameKey = "$hunter_technique_rapid_reload_DO",
				IconAssetName = "Class_Crossbowman_DO",
				ReadyIconAssetName = "Class_Crossbowman_Ready_DO",
				BaseMaxProgress = ClampProgress(_crossbowmanBaseMaxProgress?.Value ?? 5)
			});
		}
	}

	private static string BuildDefaultActivationSourcesConfig()
	{
		return string.Join("\n", "# Format: DisplayName|SourceType|SourceName|TechniqueType", "# SourceType: StatusEffect or Item", "# TechniqueType: Archer, Crossbowman", "Forest Sentinel Armor|StatusEffect|SE_ForestSentinelArmor_DO|Archer", "Frostpeak Harrier Armor|StatusEffect|SE_FrostpeakHarrierArmor_DO|Archer", "Golden Strider Armor|StatusEffect|SE_GoldenStriderArmor_DO|Archer", "Nocturne Arrow Armor|StatusEffect|SE_NocturneArrowArmor_DO|Archer", "Sapphire Falcon Armor|StatusEffect|SE_SapphireFalconArmor_DO|Archer", "Ashen Exile Armor|StatusEffect|SE_AshenExileArmor_DO|Archer", "Grave Mercenary Armor|StatusEffect|SE_GraveMercenaryArmor_DO|Crossbowman", "Dread Renegade Armor|StatusEffect|SE_DreadRenegadeArmor_DO|Crossbowman", "Demon Hunter Armor|StatusEffect|SE_DemonHunterArmor_DO|Crossbowman");
	}

	private static string BuildDefaultProgressModifierSourcesConfig()
	{
		return string.Join("\n", "# Format: DisplayName|SourceType|SourceName|TechniqueType|MaxProgressModifier", "# SourceType: StatusEffect or Item", "# TechniqueType: Archer, Crossbowman", "# Negative values make the technique activate faster. Positive values make it slower.", "# Example: Swift Hunter Ring|Item|RingSwiftHunter_DO|Archer|-1", "Forest Sentinel Quiver|Item|ArmorForestSentinelQuiver_DO|Archer|-1", "Frostpeak Harrier Quiver|Item|ArmorFrostpeakHarrierQuiver_DO|Archer|-1", "Golden Strider Quiver|Item|ArmorGoldenStriderQuiver_DO|Archer|-1", "Nocturne Arrow Quiver|Item|ArmorNocturneArrowQuiver_DO|Archer|-2", "Sapphire Falcon Quiver|Item|ArmorSapphireFalconQuiver_DO|Archer|-1", "Ashen Exile Quiver|Item|ArmorAshenExileQuiver_DO|Archer|-1", "Sapphire Falcon Utility|Item|ArmorSapphireFalconUtility_DO|Archer|-1", "Sapphire Falcon Utility|Item|ArmorSapphireFalconUtility_DO|Crossbowman|-1", "Grave Mercenary Quiver|Item|ArmorGraveMercenaryQuiver_DO|Crossbowman|-1", "Dread Renegade Quiver|Item|ArmorDreadRenegadeQuiver_DO|Crossbowman|-1", "Demon Hunter Quiver|Item|ArmorDemonHunterQuiver_DO|Crossbowman|-1");
	}

	private static string BuildDefaultOnProcStatusEffectSourcesConfig()
	{
		return string.Join("\n", "# Format: DisplayName|SourceType|SourceName|TriggerTechnique|StatusEffectName", "# SourceType: StatusEffect or Item", "# TriggerTechnique: Any, Archer, Crossbowman", "# Example: Swift Hunt Ring|Item|RingSwiftHunt_DO|Any|SE_SwiftHunt_DO", "# Example: Windshot Ring|Item|RingWindshot_DO|Archer|SE_Windshot_DO", "# Example: Grave Mechanism|Item|RingGraveMechanism_DO|Crossbowman|SE_GraveMechanism_DO", "Frostpeak Harrier Trinket|Item|ArmorFrostpeakHarrierTrinket_DO|Any|SE_FrostpeakHarrierTrinket_DO", "Ashen Exile Trinket|Item|ArmorAshenExileTrinket_DO|Any|SE_AshenExileTrinket_DO", "Demon Hunter Trinket|Item|ArmorDemonHunterTrinket_DO|Any|SE_DemonHunterTrinket_DO");
	}

	private static void ParseActivationSourcesConfig(string raw, List<HunterTechniqueActivationSourceDef> output)
	{
		if (output == null || string.IsNullOrWhiteSpace(raw))
		{
			return;
		}
		string[] array = raw.Split(new char[2] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i]?.Trim() ?? string.Empty;
			if (ShouldSkipConfigLine(text))
			{
				continue;
			}
			string[] array2 = text.Split('|');
			if (array2.Length < 4)
			{
				Log($"Skipped invalid activation source line. Expected 4 fields, got {array2.Length}: {text}");
				continue;
			}
			string displayName = array2[0].Trim();
			string raw2 = array2[1].Trim();
			string text2 = array2[2].Trim();
			string raw3 = array2[3].Trim();
			if (TryParseSourceType(raw2, out var sourceType, text) && TryParseConcreteTechniqueType(raw3, out var techniqueType, text))
			{
				if (string.IsNullOrWhiteSpace(text2))
				{
					Log("Skipped activation source with empty SourceName: " + text);
					continue;
				}
				output.Add(new HunterTechniqueActivationSourceDef
				{
					DisplayName = displayName,
					SourceType = sourceType,
					SourceName = text2,
					TechniqueType = techniqueType
				});
			}
		}
	}

	private static void ParseProgressModifierSourcesConfig(string raw, List<HunterTechniqueProgressModifierSourceDef> output)
	{
		if (output == null || string.IsNullOrWhiteSpace(raw))
		{
			return;
		}
		string[] array = raw.Split(new char[2] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i]?.Trim() ?? string.Empty;
			if (ShouldSkipConfigLine(text))
			{
				continue;
			}
			string[] array2 = text.Split('|');
			if (array2.Length < 5)
			{
				Log($"Skipped invalid progress modifier source line. Expected 5 fields, got {array2.Length}: {text}");
				continue;
			}
			string displayName = array2[0].Trim();
			string raw2 = array2[1].Trim();
			string text2 = array2[2].Trim();
			string raw3 = array2[3].Trim();
			string raw4 = array2[4].Trim();
			if (!TryParseSourceType(raw2, out var sourceType, text) || !TryParseConcreteTechniqueType(raw3, out var techniqueType, text))
			{
				continue;
			}
			if (string.IsNullOrWhiteSpace(text2))
			{
				Log("Skipped progress modifier source with empty SourceName: " + text);
				continue;
			}
			int num = ParseIntFlexible(raw4, 0);
			if (num == 0)
			{
				Log("Skipped progress modifier source with 0 modifier: " + text);
				continue;
			}
			output.Add(new HunterTechniqueProgressModifierSourceDef
			{
				DisplayName = displayName,
				SourceType = sourceType,
				SourceName = text2,
				TechniqueType = techniqueType,
				MaxProgressModifier = num
			});
		}
	}

	private static void ParseOnProcStatusEffectSourcesConfig(string raw, List<HunterTechniqueOnProcStatusEffectSourceDef> output)
	{
		if (output == null || string.IsNullOrWhiteSpace(raw))
		{
			return;
		}
		string[] array = raw.Split(new char[2] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i]?.Trim() ?? string.Empty;
			if (ShouldSkipConfigLine(text))
			{
				continue;
			}
			string[] array2 = text.Split('|');
			if (array2.Length < 5)
			{
				Log($"Skipped invalid on-proc status effect source line. Expected 5 fields, got {array2.Length}: {text}");
				continue;
			}
			string displayName = array2[0].Trim();
			string raw2 = array2[1].Trim();
			string text2 = array2[2].Trim();
			string raw3 = array2[3].Trim();
			string text3 = array2[4].Trim();
			if (TryParseSourceType(raw2, out var sourceType, text) && TryParseTriggerTechniqueType(raw3, out var techniqueType, text))
			{
				if (string.IsNullOrWhiteSpace(text2))
				{
					Log("Skipped on-proc source with empty SourceName: " + text);
					continue;
				}
				if (string.IsNullOrWhiteSpace(text3))
				{
					Log("Skipped on-proc source with empty StatusEffectName: " + text);
					continue;
				}
				output.Add(new HunterTechniqueOnProcStatusEffectSourceDef
				{
					DisplayName = displayName,
					SourceType = sourceType,
					SourceName = text2,
					TriggerTechnique = techniqueType,
					StatusEffectName = text3
				});
			}
		}
	}

	private static void AddActivationSourcesWithDuplicateProtection(List<HunterTechniqueActivationSourceDef> input, List<HunterTechniqueActivationSourceDef> output)
	{
		if (input == null || output == null)
		{
			return;
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		for (int i = 0; i < input.Count; i++)
		{
			HunterTechniqueActivationSourceDef hunterTechniqueActivationSourceDef = input[i];
			if (hunterTechniqueActivationSourceDef != null && !string.IsNullOrWhiteSpace(hunterTechniqueActivationSourceDef.SourceName))
			{
				string text = $"{hunterTechniqueActivationSourceDef.SourceType}:{hunterTechniqueActivationSourceDef.SourceName}:{hunterTechniqueActivationSourceDef.TechniqueType}";
				if (!hashSet.Add(text))
				{
					Log("Skipped duplicate activation source '" + text + "'.");
				}
				else
				{
					output.Add(hunterTechniqueActivationSourceDef);
				}
			}
		}
	}

	private static void AddProgressModifierSourcesWithDuplicateProtection(List<HunterTechniqueProgressModifierSourceDef> input, List<HunterTechniqueProgressModifierSourceDef> output)
	{
		if (input == null || output == null)
		{
			return;
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		for (int i = 0; i < input.Count; i++)
		{
			HunterTechniqueProgressModifierSourceDef hunterTechniqueProgressModifierSourceDef = input[i];
			if (hunterTechniqueProgressModifierSourceDef != null && !string.IsNullOrWhiteSpace(hunterTechniqueProgressModifierSourceDef.SourceName))
			{
				string text = $"{hunterTechniqueProgressModifierSourceDef.SourceType}:{hunterTechniqueProgressModifierSourceDef.SourceName}:{hunterTechniqueProgressModifierSourceDef.TechniqueType}";
				if (!hashSet.Add(text))
				{
					Log("Skipped duplicate progress modifier source '" + text + "'.");
				}
				else
				{
					output.Add(hunterTechniqueProgressModifierSourceDef);
				}
			}
		}
	}

	private static void AddOnProcSourcesWithDuplicateProtection(List<HunterTechniqueOnProcStatusEffectSourceDef> input, List<HunterTechniqueOnProcStatusEffectSourceDef> output)
	{
		if (input == null || output == null)
		{
			return;
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		for (int i = 0; i < input.Count; i++)
		{
			HunterTechniqueOnProcStatusEffectSourceDef hunterTechniqueOnProcStatusEffectSourceDef = input[i];
			if (hunterTechniqueOnProcStatusEffectSourceDef != null && !string.IsNullOrWhiteSpace(hunterTechniqueOnProcStatusEffectSourceDef.SourceName) && !string.IsNullOrWhiteSpace(hunterTechniqueOnProcStatusEffectSourceDef.StatusEffectName))
			{
				string text = $"{hunterTechniqueOnProcStatusEffectSourceDef.SourceType}:{hunterTechniqueOnProcStatusEffectSourceDef.SourceName}:{hunterTechniqueOnProcStatusEffectSourceDef.TriggerTechnique}:{hunterTechniqueOnProcStatusEffectSourceDef.StatusEffectName}";
				if (!hashSet.Add(text))
				{
					Log("Skipped duplicate on-proc source '" + text + "'.");
				}
				else
				{
					output.Add(hunterTechniqueOnProcStatusEffectSourceDef);
				}
			}
		}
	}

	private static bool ShouldSkipConfigLine(string line)
	{
		if (string.IsNullOrWhiteSpace(line))
		{
			return true;
		}
		return line.StartsWith("#", StringComparison.Ordinal);
	}

	private static bool TryParseSourceType(string raw, out HunterTechniqueSourceType sourceType, string fullLine)
	{
		if (Enum.TryParse<HunterTechniqueSourceType>(raw, ignoreCase: true, out sourceType))
		{
			return true;
		}
		Log("Skipped line with invalid SourceType '" + raw + "'. Use StatusEffect or Item. Line: " + fullLine);
		return false;
	}

	private static bool TryParseConcreteTechniqueType(string raw, out HunterTechniqueType techniqueType, string fullLine)
	{
		if (Enum.TryParse<HunterTechniqueType>(raw, ignoreCase: true, out techniqueType) && techniqueType != HunterTechniqueType.None && techniqueType != HunterTechniqueType.Any)
		{
			return true;
		}
		techniqueType = HunterTechniqueType.None;
		Log("Skipped line with invalid TechniqueType '" + raw + "'. Use Archer or Crossbowman. Line: " + fullLine);
		return false;
	}

	private static bool TryParseTriggerTechniqueType(string raw, out HunterTechniqueType techniqueType, string fullLine)
	{
		if (Enum.TryParse<HunterTechniqueType>(raw, ignoreCase: true, out techniqueType) && techniqueType != HunterTechniqueType.None)
		{
			return true;
		}
		techniqueType = HunterTechniqueType.None;
		Log("Skipped line with invalid TriggerTechnique '" + raw + "'. Use Any, Archer, or Crossbowman. Line: " + fullLine);
		return false;
	}

	private static int ParseIntFlexible(string raw, int fallback)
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

	private static float ParseFloatFlexible(string raw, float fallback)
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

	private static int ClampProgress(int value)
	{
		return Mathf.Clamp(value, 1, 999);
	}

	private static void DrawCombinedSourcesConfig()
	{
		GUILayout.BeginVertical("box");
		GUILayout.Label(T("hl_editor_hunter_technique_sources"), new GUIStyle(GUI.skin.label)
		{
			fontStyle = FontStyle.Bold
		});
		GUILayout.Space(4f);
		DrawActivationSourcesConfig(_activationSourcesConfig, BuildDefaultActivationSourcesConfig());
		GUILayout.Space(6f);
		DrawProgressModifierSourcesConfig(_progressModifierSourcesConfig, BuildDefaultProgressModifierSourcesConfig());
		GUILayout.Space(6f);
		DrawOnProcSourcesConfig(_onProcStatusEffectSourcesConfig, BuildDefaultOnProcStatusEffectSourcesConfig());
		GUILayout.EndVertical();
	}

	private static void DrawActivationSourcesConfig(ConfigEntryBase entry, string defaultRaw)
	{
		List<EditableActivationRow> list = ParseEditableActivationRows((entry?.BoxedValue as string) ?? string.Empty);
		Dictionary<string, EditableActivationRow> dictionary = BuildActivationRowsByKey(defaultRaw);
		bool flag = false;
		GUILayout.BeginVertical("box");
		GUILayout.BeginHorizontal();
		GUILayout.Label(T("vc_editor_activation_sources"));
		GUILayout.FlexibleSpace();
		if (GUILayout.Button(T("vc_editor_restore_all_defaults"), GUILayout.Width(150f)))
		{
			entry.BoxedValue = defaultRaw ?? string.Empty;
			ExpandedActivationRows.Clear();
			RebuildDefinitionsFromConfig();
			GUILayout.EndHorizontal();
			GUILayout.EndVertical();
			return;
		}
		GUILayout.EndHorizontal();
		for (int i = 0; i < list.Count; i++)
		{
			EditableActivationRow editableActivationRow = list[i];
			string text = "activation_" + i;
			bool flag2 = ExpandedActivationRows.Contains(text);
			string key = BuildActivationRowKey(editableActivationRow);
			bool flag3 = dictionary.TryGetValue(key, out var value);
			bool isModifiedRow = flag3 && !EditableActivationRowsEqual(editableActivationRow, value);
			bool flag4 = !flag3;
			string text2 = (string.IsNullOrWhiteSpace(editableActivationRow.DisplayName) ? editableActivationRow.SourceName : editableActivationRow.DisplayName);
			string header = EditorName(text2) + "  |  " + GetSourceTypeDisplayName(editableActivationRow.SourceTypeRaw) + "  |  " + TechniqueName(NormalizeConcreteTechniqueRaw(editableActivationRow.TechniqueRaw));
			header = ApplyRowHeaderColor(header, flag4, isModifiedRow);
			GUILayout.BeginHorizontal("box");
			if (GUILayout.Button(flag2 ? "▼" : "▶", GUILayout.Width(28f)))
			{
				SetExpandedState(ExpandedActivationRows, text, !flag2);
			}
			GUILayout.Label(header, new GUIStyle(GUI.skin.label)
			{
				richText = true
			});
			if (!flag4 && GUILayout.Button(T("vc_editor_reset"), GUILayout.Width(64f)))
			{
				CopyActivationRow(value, editableActivationRow);
				flag = true;
			}
			if (GUILayout.Button(T("vc_editor_remove"), GUILayout.Width(68f)))
			{
				list.RemoveAt(i);
				ExpandedActivationRows.Remove(text);
				flag = true;
				i--;
				GUILayout.EndHorizontal();
				continue;
			}
			GUILayout.EndHorizontal();
			if (flag2)
			{
				GUILayout.BeginVertical("box");
				flag |= DrawStringField(T("vc_editor_display_name"), ref editableActivationRow.DisplayName, displayName: true);
				flag |= DrawSourceTypeField(ref editableActivationRow.SourceTypeRaw);
				flag |= DrawStringField(T("vc_editor_source_name"), ref editableActivationRow.SourceName);
				flag |= DrawConcreteTechniqueField(ref editableActivationRow.TechniqueRaw);
				GUILayout.EndVertical();
			}
		}
		GUILayout.Space(4f);
		if (GUILayout.Button(T("vc_editor_add_activation_source")))
		{
			list.Add(new EditableActivationRow
			{
				DisplayName = "New Activation Source",
				SourceTypeRaw = "StatusEffect",
				SourceName = "SourceNameHere",
				TechniqueRaw = "Archer"
			});
			flag = true;
		}
		GUILayout.EndVertical();
		if (flag)
		{
			entry.BoxedValue = SerializeEditableActivationRows(list);
		}
	}

	private static void DrawProgressModifierSourcesConfig(ConfigEntryBase entry, string defaultRaw)
	{
		List<EditableProgressModifierRow> list = ParseEditableProgressModifierRows((entry?.BoxedValue as string) ?? string.Empty);
		Dictionary<string, EditableProgressModifierRow> dictionary = BuildProgressModifierRowsByKey(defaultRaw);
		bool flag = false;
		GUILayout.BeginVertical("box");
		GUILayout.BeginHorizontal();
		GUILayout.Label(T("vc_editor_progress_modifiers"));
		GUILayout.FlexibleSpace();
		if (GUILayout.Button(T("vc_editor_restore_all_defaults"), GUILayout.Width(150f)))
		{
			entry.BoxedValue = defaultRaw ?? string.Empty;
			ExpandedProgressModifierRows.Clear();
			RebuildDefinitionsFromConfig();
			GUILayout.EndHorizontal();
			GUILayout.EndVertical();
			return;
		}
		GUILayout.EndHorizontal();
		for (int i = 0; i < list.Count; i++)
		{
			EditableProgressModifierRow editableProgressModifierRow = list[i];
			string text = "progress_" + i;
			bool flag2 = ExpandedProgressModifierRows.Contains(text);
			string key = BuildProgressModifierRowKey(editableProgressModifierRow);
			bool flag3 = dictionary.TryGetValue(key, out var value);
			bool isModifiedRow = flag3 && !EditableProgressModifierRowsEqual(editableProgressModifierRow, value);
			bool flag4 = !flag3;
			string text2 = (string.IsNullOrWhiteSpace(editableProgressModifierRow.DisplayName) ? editableProgressModifierRow.SourceName : editableProgressModifierRow.DisplayName);
			string text3 = NormalizeSignedIntText(editableProgressModifierRow.MaxProgressModifierRaw, "0");
			string header = EditorName(text2) + "  |  " + GetSourceTypeDisplayName(editableProgressModifierRow.SourceTypeRaw) + "  |  " + TechniqueName(NormalizeConcreteTechniqueRaw(editableProgressModifierRow.TechniqueRaw)) + "  |  " + T("vc_editor_required_hits", text3);
			header = ApplyRowHeaderColor(header, flag4, isModifiedRow);
			GUILayout.BeginHorizontal("box");
			if (GUILayout.Button(flag2 ? "▼" : "▶", GUILayout.Width(28f)))
			{
				SetExpandedState(ExpandedProgressModifierRows, text, !flag2);
			}
			GUILayout.Label(header, new GUIStyle(GUI.skin.label)
			{
				richText = true
			});
			if (!flag4 && GUILayout.Button(T("vc_editor_reset"), GUILayout.Width(64f)))
			{
				CopyProgressModifierRow(value, editableProgressModifierRow);
				flag = true;
			}
			if (GUILayout.Button(T("vc_editor_remove"), GUILayout.Width(68f)))
			{
				list.RemoveAt(i);
				ExpandedProgressModifierRows.Remove(text);
				flag = true;
				i--;
				GUILayout.EndHorizontal();
				continue;
			}
			GUILayout.EndHorizontal();
			if (flag2)
			{
				GUILayout.BeginVertical("box");
				flag |= DrawStringField(T("vc_editor_display_name"), ref editableProgressModifierRow.DisplayName, displayName: true);
				flag |= DrawSourceTypeField(ref editableProgressModifierRow.SourceTypeRaw);
				flag |= DrawStringField(T("vc_editor_source_name"), ref editableProgressModifierRow.SourceName);
				flag |= DrawConcreteTechniqueField(ref editableProgressModifierRow.TechniqueRaw);
				flag |= DrawStringField(T("vc_editor_progress_modifier"), ref editableProgressModifierRow.MaxProgressModifierRaw);
				GUILayout.EndVertical();
			}
		}
		GUILayout.Space(4f);
		if (GUILayout.Button(T("vc_editor_add_progress_modifier")))
		{
			list.Add(new EditableProgressModifierRow
			{
				DisplayName = "New Progress Modifier",
				SourceTypeRaw = "Item",
				SourceName = "SourceNameHere",
				TechniqueRaw = "Archer",
				MaxProgressModifierRaw = "-1"
			});
			flag = true;
		}
		GUILayout.EndVertical();
		if (flag)
		{
			entry.BoxedValue = SerializeEditableProgressModifierRows(list);
		}
	}

	private static void DrawOnProcSourcesConfig(ConfigEntryBase entry, string defaultRaw)
	{
		List<EditableOnProcRow> list = ParseEditableOnProcRows((entry?.BoxedValue as string) ?? string.Empty);
		Dictionary<string, EditableOnProcRow> dictionary = BuildOnProcRowsByKey(defaultRaw);
		bool flag = false;
		GUILayout.BeginVertical("box");
		GUILayout.BeginHorizontal();
		GUILayout.Label(T("vc_editor_on_proc_effects"));
		GUILayout.FlexibleSpace();
		if (GUILayout.Button(T("vc_editor_restore_all_defaults"), GUILayout.Width(150f)))
		{
			entry.BoxedValue = defaultRaw ?? string.Empty;
			ExpandedOnProcRows.Clear();
			RebuildDefinitionsFromConfig();
			GUILayout.EndHorizontal();
			GUILayout.EndVertical();
			return;
		}
		GUILayout.EndHorizontal();
		for (int i = 0; i < list.Count; i++)
		{
			EditableOnProcRow editableOnProcRow = list[i];
			string text = "onproc_" + i;
			bool flag2 = ExpandedOnProcRows.Contains(text);
			string key = BuildOnProcRowKey(editableOnProcRow);
			bool flag3 = dictionary.TryGetValue(key, out var value);
			bool isModifiedRow = flag3 && !EditableOnProcRowsEqual(editableOnProcRow, value);
			bool flag4 = !flag3;
			string text2 = (string.IsNullOrWhiteSpace(editableOnProcRow.DisplayName) ? editableOnProcRow.SourceName : editableOnProcRow.DisplayName);
			string header = EditorName(text2) + "  |  " + GetSourceTypeDisplayName(editableOnProcRow.SourceTypeRaw) + "  |  " + TechniqueName(NormalizeTriggerTechniqueRaw(editableOnProcRow.TriggerTechniqueRaw)) + "  |  " + FieldHint(editableOnProcRow.StatusEffectName);
			header = ApplyRowHeaderColor(header, flag4, isModifiedRow);
			GUILayout.BeginHorizontal("box");
			if (GUILayout.Button(flag2 ? "▼" : "▶", GUILayout.Width(28f)))
			{
				SetExpandedState(ExpandedOnProcRows, text, !flag2);
			}
			GUILayout.Label(header, new GUIStyle(GUI.skin.label)
			{
				richText = true
			});
			if (!flag4 && GUILayout.Button(T("vc_editor_reset"), GUILayout.Width(64f)))
			{
				CopyOnProcRow(value, editableOnProcRow);
				flag = true;
			}
			if (GUILayout.Button(T("vc_editor_remove"), GUILayout.Width(68f)))
			{
				list.RemoveAt(i);
				ExpandedOnProcRows.Remove(text);
				flag = true;
				i--;
				GUILayout.EndHorizontal();
				continue;
			}
			GUILayout.EndHorizontal();
			if (flag2)
			{
				GUILayout.BeginVertical("box");
				flag |= DrawStringField(T("vc_editor_display_name"), ref editableOnProcRow.DisplayName, displayName: true);
				flag |= DrawSourceTypeField(ref editableOnProcRow.SourceTypeRaw);
				flag |= DrawStringField(T("vc_editor_source_name"), ref editableOnProcRow.SourceName);
				flag |= DrawTriggerTechniqueField(ref editableOnProcRow.TriggerTechniqueRaw);
				flag |= DrawStringField(T("vc_editor_status_effect"), ref editableOnProcRow.StatusEffectName);
				GUILayout.EndVertical();
			}
		}
		GUILayout.Space(4f);
		if (GUILayout.Button(T("vc_editor_add_on_proc_effect")))
		{
			list.Add(new EditableOnProcRow
			{
				DisplayName = "New On-Proc Effect",
				SourceTypeRaw = "Item",
				SourceName = "SourceNameHere",
				TriggerTechniqueRaw = "Any",
				StatusEffectName = "SE_StatusEffectNameHere"
			});
			flag = true;
		}
		GUILayout.EndVertical();
		if (flag)
		{
			entry.BoxedValue = SerializeEditableOnProcRows(list);
		}
	}

	private static string TechniqueName(string raw) => raw switch
	{
		"Archer" => T("hl_editor_archer"),
		"Crossbowman" => T("hl_editor_crossbowman"),
		_ => T("vc_editor_any")
	};

	private static string EditorName(string value) => value switch
	{
		"Forest Sentinel Armor" => T("hl_row_forest_sentinel_armor"),
		"Frostpeak Harrier Armor" => T("hl_row_frostpeak_harrier_armor"),
		"Golden Strider Armor" => T("hl_row_golden_strider_armor"),
		"Nocturne Arrow Armor" => T("hl_row_nocturne_arrow_armor"),
		"Sapphire Falcon Armor" => T("hl_row_sapphire_falcon_armor"),
		"Ashen Exile Armor" => T("hl_row_ashen_exile_armor"),
		"Grave Mercenary Armor" => T("hl_row_grave_mercenary_armor"),
		"Dread Renegade Armor" => T("hl_row_dread_renegade_armor"),
		"Demon Hunter Armor" => T("hl_row_demon_hunter_armor"),
		"Forest Sentinel Quiver" => T("hl_row_forest_sentinel_quiver"),
		"Frostpeak Harrier Quiver" => T("hl_row_frostpeak_harrier_quiver"),
		"Golden Strider Quiver" => T("hl_row_golden_strider_quiver"),
		"Nocturne Arrow Quiver" => T("hl_row_nocturne_arrow_quiver"),
		"Sapphire Falcon Quiver" => T("hl_row_sapphire_falcon_quiver"),
		"Ashen Exile Quiver" => T("hl_row_ashen_exile_quiver"),
		"Sapphire Falcon Utility" => T("hl_row_sapphire_falcon_utility"),
		"Grave Mercenary Quiver" => T("hl_row_grave_mercenary_quiver"),
		"Dread Renegade Quiver" => T("hl_row_dread_renegade_quiver"),
		"Demon Hunter Quiver" => T("hl_row_demon_hunter_quiver"),
		"Frostpeak Harrier Trinket" => T("hl_row_frostpeak_harrier_trinket"),
		"Ashen Exile Trinket" => T("hl_row_ashen_exile_trinket"),
		"Demon Hunter Trinket" => T("hl_row_demon_hunter_trinket"),
		"New Activation Source" => T("hl_row_new_activation_source"),
		"New Progress Modifier" => T("hl_row_new_progress_modifier"),
		"New On-Proc Effect" => T("hl_row_new_on_proc_effect"),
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

	private static bool DrawSourceTypeField(ref string raw)
	{
		int num = (IsItemSourceTypeRaw(raw) ? 1 : 0);
		GUILayout.BeginHorizontal();
		GUILayout.Label(T("vc_editor_source_type"), GUILayout.Width(135f));
		int num2 = GUILayout.SelectionGrid(num, SourceTypeDisplayOptions.Values, 2);
		GUILayout.EndHorizontal();
		if (num2 == num)
		{
			return false;
		}
		raw = ((num2 == 1) ? "Item" : "StatusEffect");
		return true;
	}

	private static bool DrawConcreteTechniqueField(ref string raw)
	{
		int num = (string.Equals(NormalizeConcreteTechniqueRaw(raw), "Crossbowman", StringComparison.Ordinal) ? 1 : 0);
		GUILayout.BeginHorizontal();
		GUILayout.Label(T("vc_editor_technique"), GUILayout.Width(135f));
		int num2 = GUILayout.SelectionGrid(num, TechniqueDisplayOptions.Values, 2);
		GUILayout.EndHorizontal();
		if (num2 == num)
		{
			return false;
		}
		raw = ((num2 == 1) ? "Crossbowman" : "Archer");
		return true;
	}

	private static bool DrawTriggerTechniqueField(ref string raw)
	{
		string text = NormalizeTriggerTechniqueRaw(raw);
		int num = ((text == "Archer") ? 1 : ((text == "Crossbowman") ? 2 : 0));
		GUILayout.BeginHorizontal();
		GUILayout.Label(T("vc_editor_trigger_technique"), GUILayout.Width(135f));
		int num2 = GUILayout.SelectionGrid(num, TriggerTechniqueDisplayOptions.Values, 3);
		GUILayout.EndHorizontal();
		if (num2 == num)
		{
			return false;
		}
		raw = num2 switch
		{
			2 => "Crossbowman",
			1 => "Archer",
			_ => "Any",
		};
		return true;
	}

	private static void SetExpandedState(HashSet<string> set, string key, bool expanded)
	{
		if (set != null && !string.IsNullOrWhiteSpace(key))
		{
			if (expanded)
			{
				set.Add(key);
			}
			else
			{
				set.Remove(key);
			}
		}
	}

	private static string ApplyRowHeaderColor(string header, bool isCustomRow, bool isModifiedRow)
	{
		if (isCustomRow)
		{
			return "<color=#86D9FF>" + header + "</color>";
		}
		if (isModifiedRow)
		{
			return "<color=#FFD37A>" + header + "</color>";
		}
		return header;
	}

	private static string GetSourceTypeDisplayName(string raw)
	{
		if (!IsItemSourceTypeRaw(raw))
		{
			return T("vc_editor_status_effect");
		}
		return T("vc_editor_item");
	}

	private static bool IsItemSourceTypeRaw(string raw)
	{
		return string.Equals(NormalizeSourceTypeRaw(raw), "Item", StringComparison.Ordinal);
	}

	private static string NormalizeSourceTypeRaw(string raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return "StatusEffect";
		}
		string a = raw.Trim().Replace(" ", "").Replace("_", "")
			.Replace("-", "");
		if (string.Equals(a, "Item", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "ItemStat", StringComparison.OrdinalIgnoreCase))
		{
			return "Item";
		}
		return "StatusEffect";
	}

	private static string NormalizeConcreteTechniqueRaw(string raw)
	{
		if (string.Equals(raw?.Trim(), "Crossbowman", StringComparison.OrdinalIgnoreCase))
		{
			return "Crossbowman";
		}
		return "Archer";
	}

	private static string NormalizeTriggerTechniqueRaw(string raw)
	{
		if (string.Equals(raw?.Trim(), "Archer", StringComparison.OrdinalIgnoreCase))
		{
			return "Archer";
		}
		if (string.Equals(raw?.Trim(), "Crossbowman", StringComparison.OrdinalIgnoreCase))
		{
			return "Crossbowman";
		}
		return "Any";
	}

	private static string NormalizeSignedIntText(string raw, string fallback)
	{
		int fallback2 = ParseIntFlexible(fallback, 0);
		int num = ParseIntFlexible(raw, fallback2);
		if (num <= 0)
		{
			return num.ToString(CultureInfo.InvariantCulture);
		}
		return "+" + num.ToString(CultureInfo.InvariantCulture);
	}

	private static string NormalizeIntText(string raw, string fallback)
	{
		int fallback2 = ParseIntFlexible(fallback, 0);
		return ParseIntFlexible(raw, fallback2).ToString(CultureInfo.InvariantCulture);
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

	private static string BuildActivationRowKey(EditableActivationRow row)
	{
		if (row == null)
		{
			return string.Empty;
		}
		return NormalizeSourceTypeRaw(row.SourceTypeRaw) + "|" + (row.SourceName?.Trim() ?? string.Empty) + "|" + NormalizeConcreteTechniqueRaw(row.TechniqueRaw);
	}

	private static string BuildProgressModifierRowKey(EditableProgressModifierRow row)
	{
		if (row == null)
		{
			return string.Empty;
		}
		return NormalizeSourceTypeRaw(row.SourceTypeRaw) + "|" + (row.SourceName?.Trim() ?? string.Empty) + "|" + NormalizeConcreteTechniqueRaw(row.TechniqueRaw);
	}

	private static string BuildOnProcRowKey(EditableOnProcRow row)
	{
		if (row == null)
		{
			return string.Empty;
		}
		return NormalizeSourceTypeRaw(row.SourceTypeRaw) + "|" + (row.SourceName?.Trim() ?? string.Empty) + "|" + NormalizeTriggerTechniqueRaw(row.TriggerTechniqueRaw) + "|" + (row.StatusEffectName?.Trim() ?? string.Empty);
	}

	private static Dictionary<string, EditableActivationRow> BuildActivationRowsByKey(string raw)
	{
		Dictionary<string, EditableActivationRow> dictionary = new Dictionary<string, EditableActivationRow>(StringComparer.Ordinal);
		List<EditableActivationRow> list = ParseEditableActivationRows(raw);
		for (int i = 0; i < list.Count; i++)
		{
			EditableActivationRow editableActivationRow = list[i];
			string text = BuildActivationRowKey(editableActivationRow);
			if (!string.IsNullOrWhiteSpace(text))
			{
				dictionary[text] = editableActivationRow;
			}
		}
		return dictionary;
	}

	private static Dictionary<string, EditableProgressModifierRow> BuildProgressModifierRowsByKey(string raw)
	{
		Dictionary<string, EditableProgressModifierRow> dictionary = new Dictionary<string, EditableProgressModifierRow>(StringComparer.Ordinal);
		List<EditableProgressModifierRow> list = ParseEditableProgressModifierRows(raw);
		for (int i = 0; i < list.Count; i++)
		{
			EditableProgressModifierRow editableProgressModifierRow = list[i];
			string text = BuildProgressModifierRowKey(editableProgressModifierRow);
			if (!string.IsNullOrWhiteSpace(text))
			{
				dictionary[text] = editableProgressModifierRow;
			}
		}
		return dictionary;
	}

	private static Dictionary<string, EditableOnProcRow> BuildOnProcRowsByKey(string raw)
	{
		Dictionary<string, EditableOnProcRow> dictionary = new Dictionary<string, EditableOnProcRow>(StringComparer.Ordinal);
		List<EditableOnProcRow> list = ParseEditableOnProcRows(raw);
		for (int i = 0; i < list.Count; i++)
		{
			EditableOnProcRow editableOnProcRow = list[i];
			string text = BuildOnProcRowKey(editableOnProcRow);
			if (!string.IsNullOrWhiteSpace(text))
			{
				dictionary[text] = editableOnProcRow;
			}
		}
		return dictionary;
	}

	private static bool EditableActivationRowsEqual(EditableActivationRow a, EditableActivationRow b)
	{
		if (a == null || b == null)
		{
			return false;
		}
		if (string.Equals(a.DisplayName ?? string.Empty, b.DisplayName ?? string.Empty, StringComparison.Ordinal) && string.Equals(NormalizeSourceTypeRaw(a.SourceTypeRaw), NormalizeSourceTypeRaw(b.SourceTypeRaw), StringComparison.Ordinal) && string.Equals(a.SourceName ?? string.Empty, b.SourceName ?? string.Empty, StringComparison.Ordinal))
		{
			return string.Equals(NormalizeConcreteTechniqueRaw(a.TechniqueRaw), NormalizeConcreteTechniqueRaw(b.TechniqueRaw), StringComparison.Ordinal);
		}
		return false;
	}

	private static bool EditableProgressModifierRowsEqual(EditableProgressModifierRow a, EditableProgressModifierRow b)
	{
		if (a == null || b == null)
		{
			return false;
		}
		if (string.Equals(a.DisplayName ?? string.Empty, b.DisplayName ?? string.Empty, StringComparison.Ordinal) && string.Equals(NormalizeSourceTypeRaw(a.SourceTypeRaw), NormalizeSourceTypeRaw(b.SourceTypeRaw), StringComparison.Ordinal) && string.Equals(a.SourceName ?? string.Empty, b.SourceName ?? string.Empty, StringComparison.Ordinal) && string.Equals(NormalizeConcreteTechniqueRaw(a.TechniqueRaw), NormalizeConcreteTechniqueRaw(b.TechniqueRaw), StringComparison.Ordinal))
		{
			return string.Equals(NormalizeIntText(a.MaxProgressModifierRaw, "0"), NormalizeIntText(b.MaxProgressModifierRaw, "0"), StringComparison.Ordinal);
		}
		return false;
	}

	private static bool EditableOnProcRowsEqual(EditableOnProcRow a, EditableOnProcRow b)
	{
		if (a == null || b == null)
		{
			return false;
		}
		if (string.Equals(a.DisplayName ?? string.Empty, b.DisplayName ?? string.Empty, StringComparison.Ordinal) && string.Equals(NormalizeSourceTypeRaw(a.SourceTypeRaw), NormalizeSourceTypeRaw(b.SourceTypeRaw), StringComparison.Ordinal) && string.Equals(a.SourceName ?? string.Empty, b.SourceName ?? string.Empty, StringComparison.Ordinal) && string.Equals(NormalizeTriggerTechniqueRaw(a.TriggerTechniqueRaw), NormalizeTriggerTechniqueRaw(b.TriggerTechniqueRaw), StringComparison.Ordinal))
		{
			return string.Equals(a.StatusEffectName ?? string.Empty, b.StatusEffectName ?? string.Empty, StringComparison.Ordinal);
		}
		return false;
	}

	private static void CopyActivationRow(EditableActivationRow source, EditableActivationRow target)
	{
		if (source != null && target != null)
		{
			target.DisplayName = source.DisplayName;
			target.SourceTypeRaw = source.SourceTypeRaw;
			target.SourceName = source.SourceName;
			target.TechniqueRaw = source.TechniqueRaw;
		}
	}

	private static void CopyProgressModifierRow(EditableProgressModifierRow source, EditableProgressModifierRow target)
	{
		if (source != null && target != null)
		{
			target.DisplayName = source.DisplayName;
			target.SourceTypeRaw = source.SourceTypeRaw;
			target.SourceName = source.SourceName;
			target.TechniqueRaw = source.TechniqueRaw;
			target.MaxProgressModifierRaw = source.MaxProgressModifierRaw;
		}
	}

	private static void CopyOnProcRow(EditableOnProcRow source, EditableOnProcRow target)
	{
		if (source != null && target != null)
		{
			target.DisplayName = source.DisplayName;
			target.SourceTypeRaw = source.SourceTypeRaw;
			target.SourceName = source.SourceName;
			target.TriggerTechniqueRaw = source.TriggerTechniqueRaw;
			target.StatusEffectName = source.StatusEffectName;
		}
	}

	private static List<EditableActivationRow> ParseEditableActivationRows(string raw)
	{
		List<EditableActivationRow> list = new List<EditableActivationRow>();
		if (string.IsNullOrWhiteSpace(raw))
		{
			return list;
		}
		string[] array = raw.Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i]?.Trim() ?? string.Empty;
			if (!ShouldSkipConfigLine(text))
			{
				string[] array2 = text.Split('|');
				if (array2.Length >= 4)
				{
					list.Add(new EditableActivationRow
					{
						DisplayName = array2[0].Trim(),
						SourceTypeRaw = NormalizeSourceTypeRaw(array2[1]),
						SourceName = array2[2].Trim(),
						TechniqueRaw = NormalizeConcreteTechniqueRaw(array2[3])
					});
				}
			}
		}
		return list;
	}

	private static List<EditableProgressModifierRow> ParseEditableProgressModifierRows(string raw)
	{
		List<EditableProgressModifierRow> list = new List<EditableProgressModifierRow>();
		if (string.IsNullOrWhiteSpace(raw))
		{
			return list;
		}
		string[] array = raw.Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i]?.Trim() ?? string.Empty;
			if (!ShouldSkipConfigLine(text))
			{
				string[] array2 = text.Split('|');
				if (array2.Length >= 5)
				{
					list.Add(new EditableProgressModifierRow
					{
						DisplayName = array2[0].Trim(),
						SourceTypeRaw = NormalizeSourceTypeRaw(array2[1]),
						SourceName = array2[2].Trim(),
						TechniqueRaw = NormalizeConcreteTechniqueRaw(array2[3]),
						MaxProgressModifierRaw = NormalizeIntText(array2[4], "0")
					});
				}
			}
		}
		return list;
	}

	private static List<EditableOnProcRow> ParseEditableOnProcRows(string raw)
	{
		List<EditableOnProcRow> list = new List<EditableOnProcRow>();
		if (string.IsNullOrWhiteSpace(raw))
		{
			return list;
		}
		string[] array = raw.Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i]?.Trim() ?? string.Empty;
			if (!ShouldSkipConfigLine(text))
			{
				string[] array2 = text.Split('|');
				if (array2.Length >= 5)
				{
					list.Add(new EditableOnProcRow
					{
						DisplayName = array2[0].Trim(),
						SourceTypeRaw = NormalizeSourceTypeRaw(array2[1]),
						SourceName = array2[2].Trim(),
						TriggerTechniqueRaw = NormalizeTriggerTechniqueRaw(array2[3]),
						StatusEffectName = array2[4].Trim()
					});
				}
			}
		}
		return list;
	}

	private static string SerializeEditableActivationRows(List<EditableActivationRow> rows)
	{
		if (rows == null || rows.Count == 0)
		{
			return string.Empty;
		}
		List<string> list = new List<string>();
		for (int i = 0; i < rows.Count; i++)
		{
			EditableActivationRow editableActivationRow = rows[i];
			if (editableActivationRow != null)
			{
				string text = SanitizeConfigField(editableActivationRow.SourceName);
				if (!string.IsNullOrWhiteSpace(text))
				{
					string text2 = SanitizeConfigField(string.IsNullOrWhiteSpace(editableActivationRow.DisplayName) ? text : editableActivationRow.DisplayName);
					list.Add(text2 + "|" + NormalizeSourceTypeRaw(editableActivationRow.SourceTypeRaw) + "|" + text + "|" + NormalizeConcreteTechniqueRaw(editableActivationRow.TechniqueRaw));
				}
			}
		}
		return string.Join("\n", list);
	}

	private static string SerializeEditableProgressModifierRows(List<EditableProgressModifierRow> rows)
	{
		if (rows == null || rows.Count == 0)
		{
			return string.Empty;
		}
		List<string> list = new List<string>();
		for (int i = 0; i < rows.Count; i++)
		{
			EditableProgressModifierRow editableProgressModifierRow = rows[i];
			if (editableProgressModifierRow == null)
			{
				continue;
			}
			string text = SanitizeConfigField(editableProgressModifierRow.SourceName);
			if (!string.IsNullOrWhiteSpace(text))
			{
				string text2 = NormalizeIntText(editableProgressModifierRow.MaxProgressModifierRaw, "0");
				if (!(text2 == "0"))
				{
					string text3 = SanitizeConfigField(string.IsNullOrWhiteSpace(editableProgressModifierRow.DisplayName) ? text : editableProgressModifierRow.DisplayName);
					list.Add(text3 + "|" + NormalizeSourceTypeRaw(editableProgressModifierRow.SourceTypeRaw) + "|" + text + "|" + NormalizeConcreteTechniqueRaw(editableProgressModifierRow.TechniqueRaw) + "|" + text2);
				}
			}
		}
		return string.Join("\n", list);
	}

	private static string SerializeEditableOnProcRows(List<EditableOnProcRow> rows)
	{
		if (rows == null || rows.Count == 0)
		{
			return string.Empty;
		}
		List<string> list = new List<string>();
		for (int i = 0; i < rows.Count; i++)
		{
			EditableOnProcRow editableOnProcRow = rows[i];
			if (editableOnProcRow != null)
			{
				string text = SanitizeConfigField(editableOnProcRow.SourceName);
				string text2 = SanitizeConfigField(editableOnProcRow.StatusEffectName);
				if (!string.IsNullOrWhiteSpace(text) && !string.IsNullOrWhiteSpace(text2))
				{
					string text3 = SanitizeConfigField(string.IsNullOrWhiteSpace(editableOnProcRow.DisplayName) ? text : editableOnProcRow.DisplayName);
					list.Add(text3 + "|" + NormalizeSourceTypeRaw(editableOnProcRow.SourceTypeRaw) + "|" + text + "|" + NormalizeTriggerTechniqueRaw(editableOnProcRow.TriggerTechniqueRaw) + "|" + text2);
				}
			}
		}
		return string.Join("\n", list);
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
}
