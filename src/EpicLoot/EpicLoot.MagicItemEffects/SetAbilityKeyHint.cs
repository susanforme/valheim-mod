using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using EpicLoot.Abilities;
using TMPro;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

internal class SetAbilityKeyHint
{
	private readonly string _entryName;

	private readonly string _labelToken;

	private readonly Func<bool> _available;

	private readonly Func<ConfigEntry<KeyCode>> _key;

	private readonly Func<ConfigEntry<KeyCode>> _button;

	private KeyHints _hints;

	private GameObject _keyboardEntry;

	private GameObject _gamepadEntry;

	private KeyCode _keyboardShownKey;

	private KeyCode _gamepadShownKey;

	private string _gamepadShownModifierPath = "";

	internal SetAbilityKeyHint(string entryName, string labelToken, Func<bool> available, Func<ConfigEntry<KeyCode>> key, Func<ConfigEntry<KeyCode>> button)
	{
		_entryName = entryName;
		_labelToken = labelToken;
		_available = available;
		_key = key;
		_button = button;
	}

	internal void Refresh(KeyHints hints)
	{
		if (hints.m_combatHints == null || !hints.m_combatHints.activeSelf)
		{
			return;
		}
		if (_hints != hints)
		{
			_hints = hints;
			_keyboardEntry = CloneEntry(hints.m_secondaryAttackKB, "Block");
			_gamepadEntry = CloneEntry(hints.m_secondaryAttackGP, "Text - Block");
			_keyboardShownKey = KeyCode.None;
			_gamepadShownKey = KeyCode.None;
			_gamepadShownModifierPath = "";
		}
		bool flag = _available();
		KeyCode keyCode = (flag ? (_key()?.Value ?? KeyCode.None) : KeyCode.None);
		KeyCode keyCode2 = (flag ? (_button()?.Value ?? KeyCode.None) : KeyCode.None);
		if (_keyboardEntry != null && keyCode != _keyboardShownKey)
		{
			_keyboardShownKey = keyCode;
			if (keyCode != KeyCode.None)
			{
				SetKeyboardText(_keyboardEntry, ZInput.KeyCodeToDisplayName(keyCode));
			}
			_keyboardEntry.SetActive(keyCode != KeyCode.None);
		}
		string text = ((keyCode2 != KeyCode.None && AbilityController.UseGamepadModifier) ? (AbilityController.GamepadModifierPath() ?? "") : "");
		if (!(_gamepadEntry != null) || (keyCode2 == _gamepadShownKey && !(text != _gamepadShownModifierPath)))
		{
			return;
		}
		_gamepadShownKey = keyCode2;
		_gamepadShownModifierPath = text;
		if (keyCode2 != KeyCode.None)
		{
			TMP_Text componentInChildren = _gamepadEntry.GetComponentInChildren<TMP_Text>(includeInactive: true);
			if (componentInChildren != null)
			{
				string text2 = ((text.Length > 0) ? ZInput.instance.GetBoundKeyString("JoyAltKeys", emptyStringOnMissing: true) : "");
				string text3 = ((text2.Length > 0) ? (text2 + " + " + GamepadGlyph(keyCode2)) : GamepadGlyph(keyCode2));
				componentInChildren.text = Localization.instance.Localize(_labelToken) + " <mspace=0.6em> " + text3 + "</mspace>";
			}
		}
		_gamepadEntry.SetActive(keyCode2 != KeyCode.None);
	}

	private GameObject CloneEntry(GameObject secondaryAttackHint, string templateName)
	{
		Transform transform = ((!(secondaryAttackHint != null)) ? null : secondaryAttackHint.transform.parent?.Find(templateName));
		if (transform == null)
		{
			return null;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(transform.gameObject, transform.parent, worldPositionStays: false);
		gameObject.name = _entryName;
		gameObject.transform.SetSiblingIndex(transform.GetSiblingIndex());
		gameObject.SetActive(value: false);
		return gameObject;
	}

	private void SetKeyboardText(GameObject entry, string keyText)
	{
		TMP_Text[] componentsInChildren = entry.GetComponentsInChildren<TMP_Text>(includeInactive: true);
		foreach (TMP_Text obj in componentsInChildren)
		{
			obj.text = ((obj.name == "Key") ? keyText : Localization.instance.Localize(_labelToken));
		}
	}

	private static string GamepadGlyph(KeyCode button)
	{
		ZInput instance = ZInput.instance;
		if (instance != null)
		{
			string text = ZInput.KeyCodeToPath(button, false);
			foreach (KeyValuePair<string, ZInput.ButtonDef> button2 in instance.m_buttons)
			{
				ZInput.ButtonDef value = button2.Value;
				if (value?.ButtonAction != null && value.ButtonAction.bindings.Count != 0 && value.Source == ZInput.InputSource.Gamepad && !(value.GetActionPath() != text))
				{
					string boundKeyString = instance.GetBoundKeyString(button2.Key, emptyStringOnMissing: true);
					if (!string.IsNullOrEmpty(boundKeyString))
					{
						return boundKeyString;
					}
				}
			}
		}
		return ZInput.KeyCodeToDisplayName(button);
	}
}
