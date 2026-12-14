using AdventureBackpacks.Extensions;
using BepInEx.Configuration;
using UnityEngine;
using Vapok.Common.Managers.Configuration;

namespace AdventureBackpacks.Assets.Effects;

public class Demister : EffectsBase
{
	private static Heightmap.Biome _previouseBiome;

	private static ConfigEntry<KeyboardShortcut> WisplightKeyToggle;

	private static ConfigEntry<bool> WisplightBiomeLogic;

	public override bool RequiresPerFrameToggle => true;

	public Demister(string effectName, string effectDesc)
		: base(effectName, effectDesc)
	{
	}

	public override void ToggleEffect()
	{
		if (Player.m_localPlayer == null || ZNetScene.instance == null || WisplightBiomeLogic == null || WisplightKeyToggle == null)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if ((localPlayer.m_currentBiome.Equals(Heightmap.Biome.Mistlands) && WisplightBiomeLogic.Value) || !WisplightBiomeLogic.Value)
		{
			if (Player.m_localPlayer.IsBackpackEquipped())
			{
				if (_previouseBiome != Heightmap.Biome.Mistlands && WisplightBiomeLogic.Value)
				{
					SetEffectSwitch(switchValue: true);
					localPlayer.UpdateEquipmentStatusEffects();
				}
				if (ZInput.instance != null && ZInput.GetKeyDown(WisplightKeyToggle.Value.MainKey) && IsEffectActive(Player.m_localPlayer))
				{
					ToggleEffectSwitch();
					localPlayer.UpdateEquipmentStatusEffects();
				}
			}
		}
		else if (CurrectSwitchSetting() && WisplightBiomeLogic.Value && IsEffectActive(Player.m_localPlayer))
		{
			SetEffectSwitch(switchValue: false);
			localPlayer.UpdateEquipmentStatusEffects();
		}
		_previouseBiome = localPlayer.GetCurrentBiome();
	}

	public override void LoadStatusEffect()
	{
		if (CurrectSwitchSetting())
		{
			SetStatusEffect("Demister");
		}
	}

	public override bool HasActiveStatusEffect(Humanoid human, out StatusEffect statusEffect)
	{
		if (!CurrectSwitchSetting())
		{
			statusEffect = null;
			return false;
		}
		SetStatusEffect("Demister");
		return base.HasActiveStatusEffect(human, out statusEffect);
	}

	public override void RegisterEffectConfiguration()
	{
		base.RegisterEffectConfiguration();
		ConfigSyncBase.UnsyncedConfig("Wisplight Client Settings", "Wisplight Effect Key Toggle", new KeyboardShortcut(KeyCode.L), new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 1
		}), ref WisplightKeyToggle);
		ConfigSyncBase.UnsyncedConfig("Wisplight Client Settings", "Wisplight Biome Logic", value: true, new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Order = 2
		}), ref WisplightBiomeLogic);
	}
}
