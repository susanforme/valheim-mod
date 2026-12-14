using System;
using System.Collections.Generic;
using AdventureBackpacks.API;
using AdventureBackpacks.Components;
using AdventureBackpacks.Configuration;
using AdventureBackpacks.Extensions;
using BepInEx.Configuration;
using Vapok.Common.Managers.Configuration;

namespace AdventureBackpacks.Assets.Effects;

public abstract class EffectsBase
{
	public ConfigEntry<bool> EnabledEffect;

	public Dictionary<BackpackBiomes, ConfigEntry<int>> BiomeQualityLevels;

	private string _configSection;

	private string _effectName;

	private string _description;

	private StatusEffect _statusEffect;

	private bool _isSetItemStatusEffect;

	private bool _effectSwitch = true;

	public string EffectName => _effectName;

	public virtual bool RequiresPerFrameToggle => false;

	public EffectsBase(string effectName, string effectDesc, bool IsItemSetStatusEffect = false)
	{
		_effectName = effectName;
		_description = (string.IsNullOrEmpty(effectDesc) ? "Enables the effect." : effectDesc);
		_configSection = "Effect: " + effectName;
		_isSetItemStatusEffect = IsItemSetStatusEffect;
		AdventureBackpacks.Waiter.StatusChanged += delegate
		{
			LoadStatusEffect();
		};
	}

	public abstract void LoadStatusEffect();

	public virtual StatusEffect GetStatusEffect()
	{
		return _statusEffect;
	}

	public virtual void SetStatusEffect(StatusEffect statusEffect)
	{
		_statusEffect = statusEffect;
	}

	public virtual void SetStatusEffect(string effectName)
	{
		if (!string.IsNullOrEmpty(effectName) && !(ObjectDB.instance == null))
		{
			_statusEffect = ((_statusEffect == null) ? ObjectDB.instance.GetStatusEffect(effectName.GetStableHashCode()) : _statusEffect);
		}
	}

	public virtual bool HasActiveStatusEffect(Humanoid human, out StatusEffect statusEffect)
	{
		statusEffect = _statusEffect;
		if (statusEffect != null && IsEffectActive(human))
		{
			return !_isSetItemStatusEffect;
		}
		return false;
	}

	public virtual bool HasActiveStatusEffect(ItemDrop.ItemData item, out StatusEffect statusEffect)
	{
		statusEffect = _statusEffect;
		if (statusEffect != null)
		{
			return IsEffectActive(item);
		}
		return false;
	}

	public virtual bool IsEffectActive(Humanoid human)
	{
		if (human == null || !(human is Player player) || player == null || player.IsDead())
		{
			return false;
		}
		BackpackComponent equippedBackpack = player.GetEquippedBackpack();
		if (equippedBackpack == null || EnabledEffect == null || !EnabledEffect.Value)
		{
			return false;
		}
		ItemDrop.ItemData item = equippedBackpack.Item;
		if (item == null || item.m_shared == null || !item.TryGetBackpackItem(out var backpack) || backpack == null || backpack.BackpackBiome == null)
		{
			return false;
		}
		BackpackBiomes value = backpack.BackpackBiome.Value;
		int num = 0;
		if (BiomeQualityLevels != null)
		{
			foreach (BackpackBiomes key in BiomeQualityLevels.Keys)
			{
				if ((value & key) != BackpackBiomes.None && BiomeQualityLevels.TryGetValue(key, out var value2) && value2 != null)
				{
					num = ((value2.Value > num) ? value2.Value : num);
				}
			}
		}
		if (num == 0)
		{
			return false;
		}
		return item.m_quality >= num;
	}

	public virtual void ToggleEffect()
	{
	}

	public virtual void OnUpdateEnvStatusEffects(Player player)
	{
	}

	public virtual void ToggleEffectSwitch()
	{
		_effectSwitch = !_effectSwitch;
	}

	public virtual void SetEffectSwitch(bool switchValue)
	{
		_effectSwitch = switchValue;
	}

	public virtual bool CurrectSwitchSetting()
	{
		return _effectSwitch;
	}

	public virtual bool IsEffectActive(ItemDrop.ItemData itemData)
	{
		if (EnabledEffect == null || !EnabledEffect.Value)
		{
			return false;
		}
		if (itemData == null || itemData.m_shared == null || !itemData.TryGetBackpackItem(out var backpack) || backpack == null || backpack.BackpackBiome == null)
		{
			return false;
		}
		BackpackBiomes value = backpack.BackpackBiome.Value;
		int num = 0;
		if (BiomeQualityLevels != null)
		{
			foreach (BackpackBiomes key in BiomeQualityLevels.Keys)
			{
				if ((value & key) != BackpackBiomes.None && BiomeQualityLevels.TryGetValue(key, out var value2) && value2 != null)
				{
					num = ((value2.Value > num) ? value2.Value : num);
				}
			}
		}
		if (num == 0)
		{
			return false;
		}
		return itemData.m_quality >= num;
	}

	public virtual void RegisterEffectConfiguration()
	{
		BiomeQualityLevels = new Dictionary<BackpackBiomes, ConfigEntry<int>>();
		ConfigSyncBase.SyncedConfig(_configSection, "Effect Enabled", value: true, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 1
		}), ref EnabledEffect);
		ConfigRegistry.Waiter.StatusChanged += delegate
		{
			AdditionalConfiguration(_configSection);
		};
	}

	public virtual void AdditionalConfiguration(string configSection)
	{
		FillBiomeSettings();
	}

	private void FillBiomeSettings()
	{
		foreach (BackpackBiomes value in Enum.GetValues(typeof(BackpackBiomes)))
		{
			RegisterEffectBiomeQuality(value);
		}
	}

	public void RegisterEffectBiomeQuality(BackpackBiomes biome, int defaultQuality = 0)
	{
		if (biome == BackpackBiomes.None)
		{
			return;
		}
		foreach (BackpackBiomes value in Enum.GetValues(typeof(BackpackBiomes)))
		{
			if ((biome & value) != BackpackBiomes.None)
			{
				ConfigEntry<int> configEntry = null;
				ConfigSyncBase.SyncedConfig(_configSection, "Effective Quality Level: " + value, defaultQuality, new ConfigDescription(string.Empty, new AcceptableValueRange<int>(0, 5), new ConfigurationManagerAttributes
				{
					Order = 2
				}), ref configEntry);
				ConfigEntry<int> configEntry2 = configEntry;
				if (!BiomeQualityLevels.ContainsKey(value) && configEntry2 != null)
				{
					BiomeQualityLevels.Add(value, configEntry2);
					configEntry2.SettingChanged += Backpacks.UpdateItemDataConfigValues;
				}
			}
		}
	}
}
