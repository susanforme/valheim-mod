using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;
using AllInOne.Vehicles.Controls;
using AllInOne.Vehicles.Timing;
using AllInOne.Vehicles.Unity;

namespace AllInOne.Vehicles.Unity
{
	internal static class ShortcutHoverText
	{
		public static string Format(KeyboardShortcut shortcut, Func<string, string> localize)
		{
			return ShortcutDisplay.Format(shortcut.MainKey.ToString(), shortcut.Modifiers.Select((KeyCode key) => key.ToString()), (string key) => DisplayName(key, localize));
		}

		private static string DisplayName(string keyName, Func<string, string> localize)
		{
			KeyCode keyCode = (KeyCode)Enum.Parse(typeof(KeyCode), keyName);
			string text = ZInput.KeyCodeToPath(keyCode);
			string text2 = text.Substring(text.LastIndexOf('/') + 1);
			if (text2.Length > 0)
			{
				text2 = char.ToLowerInvariant(text2[0]) + text2.Substring(1);
			}
			if (ZInput.s_keyLocalizationMap.TryGetValue(text2, out var value))
			{
				return localize(value);
			}
			string text3 = ZInput.KeyCodeToDisplayName(keyCode);
			if (!text3.StartsWith("$KeyCode ", StringComparison.Ordinal))
			{
				return text3;
			}
			return keyName;
		}
	}
}
namespace AllInOne.Vehicles.Timing
{
	internal sealed class TimedContextCache<TKey, TValue> where TKey : IEquatable<TKey>
	{
		private readonly double _lifetimeSeconds;

		private TKey? _key;

		private TValue? _value;

		private double _storedAt;

		private bool _hasValue;

		public TimedContextCache(double lifetimeSeconds)
		{
			_lifetimeSeconds = Math.Max(0.0, lifetimeSeconds);
		}

		public bool TryGet(TKey key, double now, out TValue value)
		{
			if (!_hasValue || !EqualityComparer<TKey>.Default.Equals(_key, key) || now < _storedAt || !(now < _storedAt + _lifetimeSeconds))
			{
				Clear();
				value = default(TValue);
				return false;
			}
			value = _value;
			return true;
		}

		public void Store(TKey key, double now, TValue value)
		{
			_key = key;
			_storedAt = now;
			_value = value;
			_hasValue = true;
		}

		public void Clear()
		{
			_key = default(TKey);
			_value = default(TValue);
			_storedAt = 0.0;
			_hasValue = false;
		}
	}
}
namespace AllInOne.Vehicles.Controls
{
	internal enum ButtonQueryKind
	{
		Down,
		Held,
		Up
	}
	internal static class ShortcutBindingMatcher
	{
		public static bool ActionContainsKeyboardKey(IEnumerable<string> controlPaths, string mainKey)
		{
			if (string.IsNullOrWhiteSpace(mainKey))
			{
				return false;
			}
			string text = NormalizeKeyName(mainKey);
			foreach (string controlPath in controlPaths)
			{
				if (NormalizeControlPath(controlPath) == text)
				{
					return true;
				}
			}
			return false;
		}

		public static bool MatchesKeyboardShortcut(IEnumerable<string> actionControlPaths, IEnumerable<string> activeControlPaths, string mainKey, bool mainKeyActive, IEnumerable<bool> modifiersHeld, bool allowMissingActiveControl = false)
		{
			bool flag = HasAnyControlPath(actionControlPaths);
			HasAnyControlPath(activeControlPaths);
			bool flag2 = ActionContainsKeyboardKey(actionControlPaths, mainKey);
			if (!mainKeyActive || (!flag2 && (!allowMissingActiveControl || flag)) || (!allowMissingActiveControl && !ActiveControlsContainKeyboardKey(activeControlPaths, mainKey)) || ActiveControlsContainNonKeyboardControl(activeControlPaths))
			{
				return false;
			}
			foreach (bool item in modifiersHeld)
			{
				if (!item)
				{
					return false;
				}
			}
			return true;
		}

		public static bool ActiveControlsContainKeyboardKey(IEnumerable<string> activeControlPaths, string mainKey)
		{
			return ActionContainsKeyboardKey(activeControlPaths, mainKey);
		}

		public static bool ActiveControlsContainNonKeyboardControl(IEnumerable<string> activeControlPaths)
		{
			foreach (string activeControlPath in activeControlPaths)
			{
				string text = (activeControlPath ?? string.Empty).Trim();
				if (text.Length != 0 && !IsKeyboardControlPath(text))
				{
					return true;
				}
			}
			return false;
		}

		public static bool HasAnyControlPath(IEnumerable<string> controlPaths)
		{
			foreach (string controlPath in controlPaths)
			{
				if (!string.IsNullOrWhiteSpace(controlPath))
				{
					return true;
				}
			}
			return false;
		}

		internal static string NormalizeControlPath(string controlPath)
		{
			string text = (controlPath ?? string.Empty).Trim();
			if (text.Length == 0)
			{
				return string.Empty;
			}
			string text2 = text.Replace("\\", "/");
			int num = text2.LastIndexOf('/');
			if (num >= 0 && num < text2.Length - 1)
			{
				text2 = text2.Substring(num + 1);
			}
			return NormalizeKeyName(text2);
		}

		private static bool IsKeyboardControlPath(string controlPath)
		{
			if (!controlPath.StartsWith("<Keyboard>", StringComparison.OrdinalIgnoreCase) && !controlPath.StartsWith("/Keyboard/", StringComparison.OrdinalIgnoreCase))
			{
				return controlPath.StartsWith("Keyboard/", StringComparison.OrdinalIgnoreCase);
			}
			return true;
		}

		internal static string NormalizeKeyName(string keyName)
		{
			string text = keyName.Trim().Replace(" ", string.Empty).ToLowerInvariant();
			return text switch
			{
				"leftshift" => "leftshift",
				"rightshift" => "rightshift",
				"leftctrl" => "leftctrl",
				"rightctrl" => "rightctrl",
				"leftcontrol" => "leftctrl",
				"rightcontrol" => "rightctrl",
				"leftalt" => "leftalt",
				"rightalt" => "rightalt",
				"return" => "enter",
				"keypadenter" => "enter",
				"alpha0" => "0",
				"alpha1" => "1",
				"alpha2" => "2",
				"alpha3" => "3",
				"alpha4" => "4",
				"alpha5" => "5",
				"alpha6" => "6",
				"alpha7" => "7",
				"alpha8" => "8",
				"alpha9" => "9",
				_ => text,
			};
		}
	}
	internal readonly struct ShortcutButtonQuery(string buttonName, string mainKeyName, ButtonQueryKind kind, int frame, bool contextEligible, bool actionMatchesShortcut, bool mainKeyPressed, bool mainKeyHeld, bool mainKeyReleased)
	{
		public string ButtonName { get; } = buttonName ?? string.Empty;

		public string MainKeyName { get; } = mainKeyName ?? string.Empty;

		public ButtonQueryKind Kind { get; } = kind;

		public int Frame { get; } = frame;

		public bool ContextEligible { get; } = contextEligible;

		public bool ActionMatchesShortcut { get; } = actionMatchesShortcut;

		public bool MainKeyPressed { get; } = mainKeyPressed;

		public bool MainKeyHeld { get; } = mainKeyHeld;

		public bool MainKeyReleased { get; } = mainKeyReleased;

		public bool IsButton(string other)
		{
			return string.Equals(ButtonName, other, StringComparison.Ordinal);
		}

		public bool IsMainKey(string other)
		{
			return string.Equals(MainKeyName, other, StringComparison.OrdinalIgnoreCase);
		}
	}
	internal sealed class ShortcutConsumptionState
	{
		private string _mainKeyName;

		private bool _awaitingMainKeyRelease;

		private int? _releaseFrame;

		public bool IsConsuming => _awaitingMainKeyRelease;

		public bool RequiresInspectionForFrame(int frame)
		{
			return _releaseFrame == frame;
		}

		public void Reset()
		{
			_mainKeyName = null;
			_awaitingMainKeyRelease = false;
			_releaseFrame = null;
		}

		public bool ShouldSuppress(ShortcutButtonQuery query)
		{
			AdvanceFrame(query);
			if (_releaseFrame == query.Frame && query.IsMainKey(_mainKeyName))
			{
				if (query.Kind == ButtonQueryKind.Up)
				{
					return query.ActionMatchesShortcut;
				}
				return false;
			}
			if (_awaitingMainKeyRelease)
			{
				if (!query.IsMainKey(_mainKeyName) || !query.ActionMatchesShortcut)
				{
					return false;
				}
				if (query.Kind == ButtonQueryKind.Up && query.MainKeyReleased)
				{
					_awaitingMainKeyRelease = false;
					_releaseFrame = query.Frame;
					return true;
				}
				if (query.Kind == ButtonQueryKind.Down || query.Kind == ButtonQueryKind.Held)
				{
					return query.MainKeyHeld;
				}
				return false;
			}
			if (query.Kind != ButtonQueryKind.Down || !query.ContextEligible || !query.ActionMatchesShortcut || !query.MainKeyPressed)
			{
				return false;
			}
			_mainKeyName = query.MainKeyName;
			_awaitingMainKeyRelease = true;
			_releaseFrame = null;
			return true;
		}

		private void AdvanceFrame(ShortcutButtonQuery query)
		{
			if (_releaseFrame.HasValue && query.Frame > _releaseFrame.Value)
			{
				Reset();
			}
			else if (_awaitingMainKeyRelease && query.IsMainKey(_mainKeyName) && !query.MainKeyHeld && !query.MainKeyReleased)
			{
				Reset();
			}
		}
	}
	internal static class ShortcutDisplay
	{
		public static string Format(string mainKey, IEnumerable<string> modifiers, Func<string, string> displayName)
		{
			List<string> list = new List<string>();
			List<string> list2 = new List<string>();
			foreach (string modifier in modifiers)
			{
				(IsModifier(modifier) ? list : list2).Add(modifier);
			}
			(IsModifier(mainKey) ? list : list2).Add(mainKey);
			list.AddRange(list2);
			return string.Join(" + ", list.ConvertAll((string key) => displayName(key)));
		}

		private static bool IsModifier(string key)
		{
			switch (key)
			{
			case "LeftApple":
			case "LeftShift":
			case "RightApple":
			case "RightShift":
			case "LeftWindows":
			case "LeftCommand":
			case "LeftControl":
			case "RightWindows":
			case "RightCommand":
			case "RightControl":
			case "LeftAlt":
			case "RightAlt":
			case "AltGr":
				return true;
			default:
				return false;
			}
		}
	}
	internal static class ShortcutInputWorkGate
	{
		public static bool ShouldInspectBindings(bool contextAllowsNewPress, bool newPressQuery, bool consuming, bool releaseFramePending)
		{
			return (contextAllowsNewPress && newPressQuery) || consuming || releaseFramePending;
		}

		public static bool ShouldCaptureContext(bool actionMatchesShortcut, bool mainKeyPressed, bool alreadyConsuming)
		{
			if (actionMatchesShortcut && mainKeyPressed)
			{
				return !alreadyConsuming;
			}
			return false;
		}

		public static bool ShouldDiscoverTransport(bool playerAlive, bool moduleEnabled, bool hotkeyConfigured, bool transitionEnabled, bool usableHoverTarget, bool uiAllowsInput)
		{
			return playerAlive && moduleEnabled && hotkeyConfigured && transitionEnabled && usableHoverTarget && uiAllowsInput;
		}
	}
	internal sealed class ShortcutPressGate
	{
		private bool _pressed;

		public bool ShouldStart(bool mainKeyDown, bool mainKeyHeld)
		{
			if (!mainKeyHeld)
			{
				_pressed = false;
				return false;
			}
			if (!mainKeyDown || _pressed)
			{
				return false;
			}
			_pressed = true;
			return true;
		}

		public void Reset()
		{
			_pressed = false;
		}
	}
	internal static class ZInputShortcutBindings
	{
		public static IReadOnlyList<string> GetEffectiveControlPaths(Func<string, object> getButtonDef, string buttonName)
		{
			object obj = getButtonDef(buttonName);
			if (obj == null)
			{
				return Array.Empty<string>();
			}
			if (!(GetMemberValue(GetMemberValue(obj, "ButtonAction"), "controls") is IEnumerable enumerable))
			{
				return Array.Empty<string>();
			}
			List<string> list = new List<string>();
			foreach (object item in enumerable)
			{
				if (GetMemberValue(item, "path") is string text && !string.IsNullOrWhiteSpace(text))
				{
					list.Add(text);
				}
			}
			return list;
		}

		public static IReadOnlyList<string> GetActiveControlPaths(Func<string, object> getButtonDef, string buttonName)
		{
			object obj = getButtonDef(buttonName);
			if (obj == null)
			{
				return Array.Empty<string>();
			}
			if (!(GetMemberValue(GetMemberValue(GetMemberValue(obj, "ButtonAction"), "activeControl"), "path") is string text) || string.IsNullOrWhiteSpace(text))
			{
				return Array.Empty<string>();
			}
			return new string[1] { text };
		}

		private static object GetMemberValue(object instance, string memberName)
		{
			if (instance == null)
			{
				return null;
			}
			Type type = instance.GetType();
			PropertyInfo property = type.GetProperty(memberName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (property != null)
			{
				return property.GetValue(instance);
			}
			return (type.GetField(memberName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) ?? type.GetField("<" + memberName + ">k__BackingField", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))?.GetValue(instance);
		}
	}
}
