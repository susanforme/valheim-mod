using AdventureBackpacks.Assets;
using Bags = global::AdventureBackpacks.AdventureBackpacks;
using System;
using System.Collections.Generic;
using AdventureBackpacks.API;
using BepInEx.Configuration;
using UnityEngine;
using Vapok.Common.Abstractions;
using Vapok.Common.Managers.Configuration;
using Vapok.Common.Managers.StatusEffects;

namespace AllInOne.InventoryFeatures.Items;

internal abstract class BackpackItem : AssetItem, IBackpackItem, IAssetItem
{
	private static ConfigSyncBase _config;

	private static ILogIt _logger;

	private string _configSection;

	private string _englishSection;

	private string _localizedCategory;

	internal Dictionary<int, ConfigEntry<Vector2>> BackpackSize = new Dictionary<int, ConfigEntry<Vector2>>();

	internal ConfigEntry<float> WeightMultiplier;

	internal ConfigEntry<int> CarryBonus;

	internal ConfigEntry<float> HeatResistance;

	internal ConfigEntry<int> ArmorPerLevel;

	internal ConfigEntry<float> SpeedMod;

	internal ConfigEntry<bool> ScaleSpeedModByQuality;

	internal ConfigEntry<bool> EnableFreezing;

	internal ConfigEntry<bool> ShowBackpackStatusEffect;

	internal ConfigEntry<string> CustomStatusEffectName;

	internal ConfigEntry<BackpackBiomes> BackpackBiome;

	internal ConfigEntry<ModelStyle> ModelStyle;

	internal ConfigEntry<string> TexturePack;

	internal ConfigSyncBase Config => _config;

	protected string EnglishSection => _englishSection;

	protected string LocalizedCategory => _localizedCategory;

	internal ILogIt Log => _logger;

	protected BackpackItem(ABAPI.BackpackDefinition definition, GameObject goItem)
		: base(goItem, definition.ItemName)
	{
		_configSection = (string.IsNullOrEmpty(definition.ConfigSection) ? ("Backpack: " + definition.ItemName) : definition.ConfigSection);
		SetupLocalization();
		SetupBackpackDef();
	}

	protected BackpackItem(ABAPI.BackpackDefinition definition)
		: base(definition.AssetBundle, definition.PrefabName, definition.ItemName)
	{
		_configSection = (string.IsNullOrEmpty(definition.ConfigSection) ? ("Backpack: " + definition.ItemName) : definition.ConfigSection);
		SetupLocalization();
		SetupBackpackDef();
	}

	protected BackpackItem(string assetName, string prefabName, string itemName, string configSection = "", bool externalLocalize = false)
		: base(assetName, prefabName, itemName)
	{
		try
		{
			_configSection = (string.IsNullOrEmpty(configSection) ? ("Backpack: " + itemName) : configSection);
			_englishSection = SafeGetTranslation("English", _configSection);
			_localizedCategory = Localization.instance?.Localize(_configSection) ?? _configSection;
			SetupBackpackDef();
		}
		catch (Exception ex)
		{
			Bags.Log?.Warning("Error initializing BackpackItem '" + itemName + "': " + ex.Message);
			_englishSection = _configSection;
			_localizedCategory = _configSection;
		}
	}

	internal void SetupLocalization()
	{
		try
		{
			_englishSection = SafeGetTranslation("English", _configSection);
			_localizedCategory = Localization.instance?.Localize(_configSection) ?? _configSection;
		}
		catch (Exception ex)
		{
			Bags.Log?.Warning("Failed to localize section '" + _configSection + "': " + ex.Message);
			_englishSection = _configSection;
			_localizedCategory = _configSection;
		}
	}

	internal static string SafeGetTranslation(string language, string text)
	{
		try
		{
			return AllInOne.ExtensionSettings.BagSection(text);
		}
		catch (Exception ex)
		{
			Bags.Log.Warning("Failed to get translation for '" + text + "': " + ex.Message);
			return text;
		}
	}

	private void SetupBackpackDef()
	{
		if (base.Item != null)
		{
			base.Item.SectionName = _configSection;
		}
		BackpackSize = new Dictionary<int, ConfigEntry<Vector2>>();
	}

	internal static void SetConfig(ConfigSyncBase configSync)
	{
		_config = configSync;
	}

	internal static void SetLogger(ILogIt logger)
	{
		_logger = logger;
	}

	internal abstract void RegisterConfigSettings();

	internal virtual Vector2i GetInventorySize(int quality)
	{
		for (int level = Mathf.Clamp(quality, 1, 4); level >= 1; level--)
		{
			if (!BackpackSize.TryGetValue(level, out var entry) || entry == null) continue;
			var size = entry.Value;
			return Backpacks.ValidateMinMaxChestSizeInt(Mathf.Clamp((int)size.x, 1, 256), Mathf.Clamp((int)size.y, 1, 256));
		}
		return new Vector2i(6, 3);
	}

	internal abstract void UpdateStatusEffects(int quality, CustomSE statusEffects, List<HitData.DamageModPair> modifierList, ItemDrop.ItemData itemData);

	internal virtual void RegisterBackpackSize(int quality = 1, int x = 6, int y = 3)
	{
		ConfigEntry<Vector2> configEntry = null;
		ConfigSyncBase.SyncedConfig(_englishSection, $"Backpack Size - Level {quality}", new Vector2(x, y), new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Category = _localizedCategory,
			Order = 3
		}), ref configEntry);
		if (BackpackSize == null)
		{
			BackpackSize = new Dictionary<int, ConfigEntry<Vector2>>();
		}
		BackpackSize[quality] = configEntry;
		if (configEntry != null)
		{
			configEntry.SettingChanged += Backpacks.UpdateItemDataConfigValues;
		}
	}

	internal virtual void RegisterWeightMultiplier(float defaultValue = 0.5f)
	{
		ConfigSyncBase.SyncedConfig(_englishSection, "Weight Multiplier", defaultValue, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 1f), new ConfigurationManagerAttributes
		{
			Category = _localizedCategory,
			Order = 4
		}), ref WeightMultiplier);
		if (WeightMultiplier != null)
		{
			WeightMultiplier.SettingChanged += Backpacks.UpdateItemDataConfigValues;
		}
	}

	internal virtual void RegisterBackpackBiome(BackpackBiomes defaultValue = BackpackBiomes.None)
	{
		ConfigSyncBase.SyncedConfig(_englishSection, "Backpack Biome", defaultValue, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Category = _localizedCategory,
			Order = 5
		}), ref BackpackBiome);
		if (BackpackBiome != null)
		{
			BackpackBiome.SettingChanged += Backpacks.UpdateItemDataConfigValues;
		}
	}

	internal virtual void RegisterHeatResistance(float defaultValue = 0.1f)
	{
		ConfigSyncBase.SyncedConfig(_englishSection, "Heat Resistance", defaultValue, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(0f, 0.25f), new ConfigurationManagerAttributes
		{
			Category = _localizedCategory,
			Order = 11
		}), ref HeatResistance);
		if (HeatResistance != null)
		{
			HeatResistance.SettingChanged += Backpacks.UpdateItemDataConfigValues;
		}
	}

	internal virtual void RegisterCarryBonus(int defaultValue = 0)
	{
		ConfigSyncBase.SyncedConfig(_englishSection, "Carry Bonus", defaultValue, new ConfigDescription(string.Empty, new AcceptableValueRange<int>(0, 300), new ConfigurationManagerAttributes
		{
			Category = _localizedCategory,
			Order = 6
		}), ref CarryBonus);
		if (CarryBonus != null)
		{
			CarryBonus.SettingChanged += Backpacks.UpdateItemDataConfigValues;
		}
	}

	internal virtual void RegisterStatusEffectInfo(bool defaultShowStatus = true, string defaultEffectName = "")
	{
		ConfigSyncBase.UnsyncedConfig(_englishSection, "Show Status Effect", defaultShowStatus, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Category = _localizedCategory,
			Order = 1
		}), ref ShowBackpackStatusEffect);
		if (ShowBackpackStatusEffect != null)
		{
			ShowBackpackStatusEffect.SettingChanged += Backpacks.UpdateItemDataConfigValues;
		}
		ConfigSyncBase.UnsyncedConfig(_englishSection, "Custom Effect Name", defaultEffectName, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Category = _localizedCategory,
			Order = 2
		}), ref CustomStatusEffectName);
		if (CustomStatusEffectName != null)
		{
			CustomStatusEffectName.SettingChanged += Backpacks.UpdateItemDataConfigValues;
		}
	}

	internal virtual void RegisterArmorPerLevel(int defaultValue = 1)
	{
		ConfigSyncBase.SyncedConfig(_englishSection, "Armor Per Level", defaultValue, new ConfigDescription(string.Empty, new AcceptableValueRange<int>(0, 50), new ConfigurationManagerAttributes
		{
			Category = _localizedCategory,
			Order = 7
		}), ref ArmorPerLevel);
		if (ArmorPerLevel != null)
		{
			ArmorPerLevel.SettingChanged += delegate
			{
				ResetPrefabArmor();
			};
			ArmorPerLevel.SettingChanged += Backpacks.UpdateItemDataConfigValues;
			ResetPrefabArmor();
		}
	}

	internal virtual void RegisterSpeedMod(float defaultValue = -0.15f, bool defaultScale = true)
	{
		ConfigSyncBase.SyncedConfig(_englishSection, "Speed Modifier", defaultValue, new ConfigDescription(string.Empty, new AcceptableValueRange<float>(-1f, -0f), new ConfigurationManagerAttributes
		{
			Category = _localizedCategory,
			Order = 8
		}), ref SpeedMod);
		if (SpeedMod != null)
		{
			SpeedMod.SettingChanged += Backpacks.UpdateItemDataConfigValues;
		}
		ConfigSyncBase.SyncedConfig(_englishSection, "Scale Speed Modifier By Level", defaultScale, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Category = _localizedCategory,
			Order = 9
		}), ref ScaleSpeedModByQuality);
		if (ScaleSpeedModByQuality != null)
		{
			ScaleSpeedModByQuality.SettingChanged += Backpacks.UpdateItemDataConfigValues;
		}
	}

	internal float GetSpeedModifier(int quality)
	{
		if (SpeedMod == null)
		{
			return 0f;
		}
		if (ScaleSpeedModByQuality == null || ScaleSpeedModByQuality.Value)
		{
			if (quality <= 0)
			{
				return SpeedMod.Value;
			}
			return SpeedMod.Value / (float)quality;
		}
		return SpeedMod.Value;
	}

	internal virtual void RegisterEnableFreezing(bool defaultValue = true)
	{
		ConfigSyncBase.SyncedConfig(_englishSection, "Prevent freezing/cold?", defaultValue, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Category = _localizedCategory,
			Order = 10
		}), ref EnableFreezing);
		if (EnableFreezing != null)
		{
			EnableFreezing.SettingChanged += Backpacks.UpdateItemDataConfigValues;
		}
	}
}
