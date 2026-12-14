// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne;

internal static class GuiKey
{
	private static readonly HashSet<KeyCode> _held = new HashSet<KeyCode>();

	internal static bool IsMouse(KeyboardShortcut sc)
	{
		if (sc.MainKey >= KeyCode.Mouse0)
		{
			return sc.MainKey <= KeyCode.Mouse6;
		}
		return false;
	}

	internal static void MarkHeld(KeyCode key)
	{
		if (key != KeyCode.None)
		{
			_held.Add(key);
		}
	}

	internal static bool Pressed(KeyboardShortcut sc)
	{
		Event current = Event.current;
		KeyCode mainKey = sc.MainKey;
		if (current == null || mainKey == KeyCode.None || IsMouse(sc))
		{
			return false;
		}
		if (!Application.isFocused)
		{
			_held.Clear();
			return false;
		}
		if (current.keyCode != mainKey)
		{
			return false;
		}
		if (current.type == EventType.KeyUp)
		{
			_held.Remove(mainKey);
			return false;
		}
		if (current.type != EventType.KeyDown)
		{
			return false;
		}
		if (!_held.Add(mainKey))
		{
			return false;
		}
		foreach (KeyCode modifier in sc.Modifiers)
		{
			if (!ModifierHeld(modifier, current))
			{
				return false;
			}
		}
		return true;
	}

	private static bool ModifierHeld(KeyCode m, Event e)
	{
		switch (m)
		{
		case KeyCode.RightShift:
		case KeyCode.LeftShift:
			return e.shift;
		case KeyCode.RightControl:
		case KeyCode.LeftControl:
			return e.control;
		case KeyCode.RightAlt:
		case KeyCode.LeftAlt:
		case KeyCode.AltGr:
			return e.alt;
		case KeyCode.RightMeta:
		case KeyCode.LeftMeta:
		case KeyCode.LeftWindows:
		case KeyCode.RightWindows:
			return e.command;
		default:
			return Input.GetKey(m);
		}
	}
}
