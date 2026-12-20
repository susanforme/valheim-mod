using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using EpicLoot.Compatibility;
using EpicLoot.Config;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EpicLoot.ShardStones;

internal static class SocketOverlayInput
{
	private const string UseButton = "Use";

	private static KeyCode _cachedMainKey;

	private static string _cachedUsePath;

	private static bool _cachedMainKeyIsUse;

	private static KeyboardShortcut Shortcut => ELConfig.SocketOverlayShortcut?.Value ?? KeyboardShortcut.Empty;

	internal static string GamepadButtonName => (ELConfig.SocketOverlayGamepadButton?.Value ?? SocketGamepadButton.None) switch
	{
		SocketGamepadButton.ButtonX => "JoyButtonX",
		SocketGamepadButton.ButtonY => "JoyButtonY",
		SocketGamepadButton.ButtonA => "JoyButtonA",
		SocketGamepadButton.RStick => "JoyRStick",
		SocketGamepadButton.LStick => "JoyLStick",
		_ => null,
	};

	private static string GamepadModifierName => (ELConfig.SocketOverlayGamepadModifier?.Value ?? SocketGamepadModifier.None) switch
	{
		SocketGamepadModifier.RTrigger => "JoyRTrigger",
		SocketGamepadModifier.LTrigger => "JoyLTrigger",
		_ => null,
	};

	internal static bool MainKeyIsUse()
	{
		KeyCode mainKey = Shortcut.MainKey;
		ZInput.ButtonDef buttonDef = ZInput.instance?.GetButtonDef("Use");
		if (mainKey == KeyCode.None || buttonDef == null)
		{
			return false;
		}
		string text = ((buttonDef.ButtonAction.bindings.Count > 0) ? buttonDef.ButtonAction.bindings[0].effectivePath : null);
		if (mainKey == _cachedMainKey && text == _cachedUsePath)
		{
			return _cachedMainKeyIsUse;
		}
		string text2 = ZInput.KeyCodeToDisplayName(mainKey);
		bool flag = false;
		foreach (InputControl control in buttonDef.ButtonAction.controls)
		{
			if (control.device is Keyboard && control.displayName == text2)
			{
				flag = true;
				break;
			}
		}
		_cachedMainKey = mainKey;
		_cachedUsePath = text;
		_cachedMainKeyIsUse = flag;
		return flag;
	}

	internal static bool KeyboardPressed()
	{
		KeyboardShortcut shortcut = Shortcut;
		KeyCode mainKey = shortcut.MainKey;
		if (mainKey == KeyCode.None)
		{
			return false;
		}
		bool buttonDown = ZInput.GetButtonDown("Use");
		if (!buttonDown && !ZInput.GetKeyDown(mainKey, logWarning: false))
		{
			return false;
		}
		if (MainKeyIsUse() ? (!buttonDown) : (!ZInput.GetKeyDown(mainKey, logWarning: false)))
		{
			return false;
		}
		foreach (KeyCode modifier in shortcut.Modifiers)
		{
			if (!ZInput.GetKey(modifier, logWarning: false))
			{
				return false;
			}
		}
		return true;
	}

	internal static bool IsBareUseShortcut()
	{
		KeyboardShortcut shortcut = Shortcut;
		if (shortcut.MainKey != KeyCode.None && !shortcut.Modifiers.Any())
		{
			return MainKeyIsUse();
		}
		return false;
	}

	internal static bool GamepadPressed()
	{
		string gamepadButtonName = GamepadButtonName;
		if (gamepadButtonName == null || !ZInput.IsGamepadActive() || !ZInput.GetButtonDown(gamepadButtonName))
		{
			return false;
		}
		string gamepadModifierName = GamepadModifierName;
		if (gamepadModifierName == null)
		{
			if (!ZInput.GetButton("JoyLTrigger"))
			{
				return !ZInput.GetButton("JoyRTrigger");
			}
			return false;
		}
		return ZInput.GetButton(gamepadModifierName);
	}

	internal static bool TryGetPressTarget(InventoryGui gui, out ItemDrop.ItemData item, out bool gamepad)
	{
		item = null;
		gamepad = false;
		if (gui == null || gui.m_playerGrid == null)
		{
			return false;
		}
		if (KeyboardPressed())
		{
			Vector3 mousePosition = Input.mousePosition;
			item = gui.m_playerGrid.GetItem(new Vector2i(Mathf.RoundToInt(mousePosition.x), Mathf.RoundToInt(mousePosition.y)));
			return true;
		}
		if (gui.m_playerGrid.m_uiGroup != null && gui.m_playerGrid.m_uiGroup.IsActive && GamepadPressed())
		{
			item = gui.m_playerGrid.GetGamepadSelectedItem();
			gamepad = true;
			return true;
		}
		return false;
	}

	internal static bool HasSockets(ItemDrop.ItemData item)
	{
		if (item != null && item.IsMagic(out var magicItem))
		{
			return magicItem.HasSockets();
		}
		return false;
	}

	internal static bool IsBlockedFor(ItemDrop.ItemData item, bool gamepad)
	{
		if (!gamepad && IsBareUseShortcut())
		{
			return ForeignItemContainers.HasContainer(item);
		}
		return false;
	}

	internal static bool IsShardSlotPress(InventoryGui gui)
	{
		if (TryGetPressTarget(gui, out var item, out var gamepad) && HasSockets(item))
		{
			return !IsBlockedFor(item, gamepad);
		}
		return false;
	}

	internal static bool IsShardSlotPress(ItemDrop.ItemData item)
	{
		if (!HasSockets(item))
		{
			return false;
		}
		if (!KeyboardPressed() || IsBlockedFor(item, gamepad: false))
		{
			return GamepadPressed();
		}
		return true;
	}

	internal static string DescribeShortcut()
	{
		KeyboardShortcut shortcut = Shortcut;
		if (shortcut.MainKey == KeyCode.None)
		{
			return null;
		}
		List<string> list = shortcut.Modifiers.Select(KeyName).ToList();
		list.Add(KeyName(shortcut.MainKey));
		return string.Join(" + ", list);
	}

	internal static string DescribeGamepad()
	{
		string gamepadButtonName = GamepadButtonName;
		if (gamepadButtonName == null)
		{
			return null;
		}
		string gamepadModifierName = GamepadModifierName;
		string text = "$KEY_" + gamepadButtonName.Substring("Joy".Length);
		if (gamepadModifierName != null)
		{
			return "$KEY_" + gamepadModifierName.Substring("Joy".Length) + " + " + text;
		}
		return text;
	}

	private static string KeyName(KeyCode key)
	{
		string text = ZInput.KeyCodeToDisplayName(key);
		if (!string.IsNullOrEmpty(text) && !text.StartsWith("$KeyCode"))
		{
			return text;
		}
		return key.ToString();
	}

	internal static KeyboardShortcut Normalize(KeyboardShortcut shortcut)
	{
		if (!IsModifier(shortcut.MainKey))
		{
			return shortcut;
		}
		KeyCode mainKey = shortcut.Modifiers.FirstOrDefault((KeyCode key) => !IsModifier(key));
		if (mainKey == KeyCode.None)
		{
			return shortcut;
		}
		return new KeyboardShortcut(mainKey, shortcut.Modifiers.Where((KeyCode key) => key != mainKey).Append(shortcut.MainKey).ToArray());
	}

	private static bool IsModifier(KeyCode key)
	{
		if ((uint)(key - 303) <= 10u)
		{
			return true;
		}
		return false;
	}
}
