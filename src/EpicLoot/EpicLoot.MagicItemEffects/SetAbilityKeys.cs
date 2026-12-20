using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using EpicLoot.Abilities;
using EpicLoot.Config;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EpicLoot.MagicItemEffects;

internal static class SetAbilityKeys
{
	private static readonly Dictionary<string, (Func<ConfigEntry<KeyCode>> Key, Func<ConfigEntry<KeyCode>> Button)> Hotkeys = new Dictionary<string, (Func<ConfigEntry<KeyCode>>, Func<ConfigEntry<KeyCode>>)>
	{
		{
			MagicEffectType.OverwhelmingLaunch,
			(() => ELConfig.OverwhelmingLaunchKey, () => ELConfig.OverwhelmingLaunchGamepadButton)
		},
		{
			MagicEffectType.Earthshaker,
			(() => ELConfig.EarthshakerKey, () => ELConfig.EarthshakerGamepadButton)
		},
		{
			MagicEffectType.EitrInfusion,
			(() => ELConfig.EitrInfusionKey, () => ELConfig.EitrInfusionGamepadButton)
		},
		{
			MagicEffectType.ShieldThrow,
			(() => ELConfig.ShieldThrowKey, () => ELConfig.ShieldThrowGamepadButton)
		},
		{
			MagicEffectType.SpiritAnimal,
			(() => ELConfig.SpiritAnimalKey, () => ELConfig.SpiritAnimalGamepadButton)
		}
	};

	internal static bool GamepadButtonDown(Player player, KeyCode button)
	{
		if (button != KeyCode.None && !player.InPlaceMode() && AbilityController.GamepadModifierHeld())
		{
			return ZInput.GetKeyDown(button, logWarning: false);
		}
		return false;
	}

	internal static bool GamepadButtonHeld(Player player, KeyCode button)
	{
		if (button != KeyCode.None && !player.InPlaceMode() && AbilityController.GamepadModifierHeld())
		{
			return ZInput.GetKey(button, logWarning: false);
		}
		return false;
	}

	internal static string ActiveLabel(KeyCode key, KeyCode button)
	{
		if ((!ZInput.IsGamepadActive() || button == KeyCode.None) && key != KeyCode.None)
		{
			return ZInput.KeyCodeToDisplayName(key);
		}
		return AbilityController.GamepadChordLabel(button);
	}

	internal static string DescribeActivationKey(MagicItemEffectDefinition definition)
	{
		if (definition == null || !TryGetBindings(definition, out var key, out var button, out var slot))
		{
			return "";
		}
		string text;
		if (Gamepad.current == null)
		{
			text = "";
		}
		else
		{
			text = ((slot >= 0) ? AbilityController.GamepadBindingLabel(slot) : AbilityController.GamepadChordLabel(button));
		}
		Localization instance = Localization.instance;
		if (key.Length > 0 && text.Length > 0)
		{
			return instance.Localize("$mod_epicloot_set_activationkey_gamepad", key, text);
		}
		if (key.Length > 0 || text.Length > 0)
		{
			return instance.Localize("$mod_epicloot_set_activationkey", (key.Length > 0) ? key : text);
		}
		return instance.Localize("$mod_epicloot_set_activationkey_none");
	}

	private static bool TryGetBindings(MagicItemEffectDefinition definition, out string key, out KeyCode button, out int slot)
	{
		key = "";
		button = KeyCode.None;
		slot = -1;
		if (Hotkeys.TryGetValue(definition.Type, out (Func<ConfigEntry<KeyCode>>, Func<ConfigEntry<KeyCode>>) value))
		{
			KeyCode keyCode = value.Item1()?.Value ?? KeyCode.None;
			key = ((keyCode == KeyCode.None) ? "" : ZInput.KeyCodeToDisplayName(keyCode));
			button = value.Item2()?.Value ?? KeyCode.None;
			return true;
		}
		if (string.IsNullOrEmpty(definition.Ability) || !AbilityDefinitions.TryGetAbilityDef(definition.Ability, out var abilityDef) || abilityDef.ActivationMode != AbilityActivationMode.Activated)
		{
			return false;
		}
		slot = AbilitySlot(definition.Ability);
		key = AbilityController.GetBindingKeycode(slot)?.ToUpperInvariant() ?? "";
		return true;
	}

	private static int AbilitySlot(string abilityId)
	{
		IReadOnlyList<Ability> readOnlyList = AbilityController._local?.CurrentAbilities;
		if (readOnlyList == null)
		{
			return 0;
		}
		for (int i = 0; i < readOnlyList.Count; i++)
		{
			if (readOnlyList[i].AbilityDef.ID == abilityId)
			{
				return i;
			}
		}
		return Mathf.Min(readOnlyList.Count, 2);
	}
}
