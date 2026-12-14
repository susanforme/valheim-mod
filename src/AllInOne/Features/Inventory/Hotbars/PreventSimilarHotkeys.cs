using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace AllInOne.InventoryFeatures;

public static class PreventSimilarHotkeys
{
	[HarmonyPatch(typeof(ZInput), "GetButtonUp")]
	private static class ZInput_GetButtonUp_PreventSimilarHotkeys
	{
		private static void Prefix()
		{
			ZInput_TryGetButtonState_PreventSimilarHotkeys.skipCheck = true;
		}
	}

	[HarmonyPatch(typeof(ZInput), "GetButton")]
	private static class ZInput_GetButton_PreventSimilarHotkeys
	{
		private static void Prefix()
		{
			ZInput_TryGetButtonState_PreventSimilarHotkeys.checkForHeld = true;
		}
	}

	[HarmonyPatch(typeof(ZInput), "GetMouseButton")]
	private static class ZInput_GetMouseButton_PreventSimilarHotkeys
	{
		private static void Prefix()
		{
			ZInput_TryGetButtonState_PreventSimilarHotkeys.checkForHeld = true;
		}
	}

	[HarmonyPatch(typeof(ZInput), "GetMouseButtonUp")]
	private static class ZInput_GetMouseButtonUp_PreventSimilarHotkeys
	{
		private static void Prefix()
		{
			ZInput_TryGetButtonState_PreventSimilarHotkeys.skipCheck = true;
		}
	}

	[HarmonyPatch(typeof(ZInput), "TryGetButtonState")]
	private static class ZInput_TryGetButtonState_PreventSimilarHotkeys
	{
		internal static bool checkForHeld;

		internal static bool skipCheck;

		private static void Postfix(string name, ref bool __result)
		{
			bool flag = checkForHeld;
			bool flag2 = skipCheck;
			checkForHeld = false;
			skipCheck = false;
			if ((!flag2 & __result) && similarName.Contains(name))
			{
				__result = !IsAnyExtraSlotsHotkeyDown(flag);
			}
		}
	}

	[HarmonyPatch(typeof(ZInput), "GetKey")]
	private static class ZInput_GetKey_PreventSimilarHotkeys
	{
		private static void Prefix()
		{
			ZInput_TryGetKeyStateLowLevel_PreventSimilarHotkeys.checkForHeld = true;
		}
	}

	[HarmonyPatch(typeof(ZInput), "GetKeyUp")]
	private static class ZInput_GetKeyUp_PreventSimilarHotkeys
	{
		private static void Prefix()
		{
			ZInput_TryGetKeyStateLowLevel_PreventSimilarHotkeys.skipCheck = true;
		}
	}

	[HarmonyPatch(typeof(ZInput), "TryGetKeyStateLowLevel")]
	private static class ZInput_TryGetKeyStateLowLevel_PreventSimilarHotkeys
	{
		internal static bool checkForHeld;

		internal static bool skipCheck;

		private static void Postfix(KeyCode keyCode, ref bool __result)
		{
			bool flag = checkForHeld;
			bool flag2 = skipCheck;
			checkForHeld = false;
			skipCheck = false;
			if (((!SkipPrevention && !flag2) & __result) && similarKeyCode.Contains(keyCode))
			{
				__result = !IsAnyExtraSlotsHotkeyDown(flag);
			}
		}
	}

	[HarmonyPatch]
	public static class ZInput_InternalUpdate_ResetSimilarHotkeyState
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(ZInput), "InternalUpdate");
			yield return AccessTools.Method(typeof(ZInput), "InternalUpdateFixed");
		}

		private static void Finalizer()
		{
			ResetHotkeyState();
		}
	}

	[HarmonyPatch]
	public static class ZInput_SimilarHotkeyOnBind
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(ZInput), "ResetKBMButtons");
			yield return AccessTools.Method(typeof(ZInput), "UpdateGamepadInputLayout");
			yield return AccessTools.Method(typeof(ZInput), "Reset");
			yield return AccessTools.Method(typeof(ZInput), "OnRebindComplete");
			yield return AccessTools.Method(typeof(ZInput), "ResetToDefault");
			yield return AccessTools.Method(typeof(ZInput), "Load");
		}

		private static void Finalizer(ZInput __instance)
		{
			FillSimilarHotkey(__instance);
		}
	}

	[HarmonyPatch(typeof(ConnectPanel), "Update")]
	public static class ConnectPanel_Update_RebindF2
	{
		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			foreach (CodeInstruction instr in instructions)
			{
				if (instr.opcode == OpCodes.Ldc_I4 && instr.operand is int value && value == 283)
				{
					yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ConnectPanel_Update_RebindF2), "GetCustomKey"));
				}
				else
				{
					yield return instr;
				}
			}
		}

		private static KeyCode GetCustomKey()
		{
			return SlotSettings.rebindConnectPanel.Value;
		}
	}

	private static readonly HashSet<string> similarName = new HashSet<string>();

	private static readonly HashSet<KeyCode> similarKeyCode = new HashSet<KeyCode>();

	private static bool _anyExtraSlotsHotkeyDown;

	private static bool _anyExtraSlotsHotkeyHeld;

	private static int _cacheUpdatedToken = -1;

	private static int _heldCacheUpdatedToken = -1;

	private static int _skipPreventionDepth;

	private static readonly KeyCode ZInputMouse3Key = ResolveZInputMouseKey(KeyCode.Mouse3, MouseButton.Back);

	private static readonly KeyCode ZInputMouse4Key = ResolveZInputMouseKey(KeyCode.Mouse4, MouseButton.Forward);

	private static bool SkipPrevention => _skipPreventionDepth > 0;

	private static KeyCode ResolveZInputMouseKey(KeyCode shortcutKey, MouseButton expectedButton)
	{
		if (ZInput.TryKeyCodeToMouseButton(shortcutKey, out var result) && result == expectedButton)
		{
			return shortcutKey;
		}
		KeyCode keyCode = ((shortcutKey == KeyCode.Mouse3) ? KeyCode.Mouse4 : KeyCode.Mouse3);
		return (ZInput.TryKeyCodeToMouseButton(keyCode, out result) && result == expectedButton) ? keyCode : shortcutKey;
	}

	internal static KeyCode ToZInputKey(KeyCode key)
	{
		return key switch
		{
			KeyCode.Mouse3 => ZInputMouse3Key,
			KeyCode.Mouse4 => ZInputMouse4Key,
			_ => key,
		};
	}

	public static bool IsShortcutDown(KeyboardShortcut shortcut)
	{
		return IsShortcutActive(shortcut, checkForHeld: false);
	}

	public static bool IsShortcutPressed(KeyboardShortcut shortcut)
	{
		return IsShortcutActive(shortcut, checkForHeld: true);
	}

	private static bool IsShortcutActive(KeyboardShortcut shortcut, bool checkForHeld)
	{
		if (shortcut.MainKey == KeyCode.None)
		{
			return false;
		}
		_skipPreventionDepth++;
		try
		{
			KeyCode key = ToZInputKey(shortcut.MainKey);
			if (!(checkForHeld ? ZInput.GetKey(key) : ZInput.GetKeyDown(key)))
			{
				return false;
			}
			foreach (KeyCode modifier in shortcut.Modifiers)
			{
				if (!ZInput.GetKey(ToZInputKey(modifier)))
				{
					return false;
				}
			}
			return true;
		}
		finally
		{
			_skipPreventionDepth--;
		}
	}

	private static int GetCacheToken()
	{
		return (Time.frameCount << 1) | (Time.inFixedTimeStep ? 1 : 0);
	}

	private static void ResetHotkeyState()
	{
		_cacheUpdatedToken = -1;
		_heldCacheUpdatedToken = -1;
		_anyExtraSlotsHotkeyDown = false;
		_anyExtraSlotsHotkeyHeld = false;
		ZInput_TryGetButtonState_PreventSimilarHotkeys.checkForHeld = false;
		ZInput_TryGetButtonState_PreventSimilarHotkeys.skipCheck = false;
		ZInput_TryGetKeyStateLowLevel_PreventSimilarHotkeys.checkForHeld = false;
		ZInput_TryGetKeyStateLowLevel_PreventSimilarHotkeys.skipCheck = false;
	}

	public static void FillSimilarHotkey()
	{
		FillSimilarHotkey(ZInput.instance);
	}

	internal static void FillSimilarHotkey(ZInput __instance)
	{
		if (SlotSettings.IsDedicated)
		{
			return;
		}
		SanitizeShortcutsKeys();
		similarName.Clear();
		similarKeyCode.Clear();
		ResetHotkeyState();
		if (__instance?.m_buttons == null)
		{
			return;
		}
		Dictionary<string, HashSet<string>> pathToButtonNames = new Dictionary<string, HashSet<string>>();
		foreach (KeyValuePair<string, ZInput.ButtonDef> button in __instance.m_buttons)
		{
			if (button.Value?.ButtonAction == null)
			{
				continue;
			}
			foreach (InputBinding binding in button.Value.ButtonAction.bindings)
			{
				AddButtonPath(binding.effectivePath, button.Key);
				AddButtonPath(binding.path, button.Key);
			}
		}
		Slots.Slot[] slots = Slots.slots;
		foreach (Slots.Slot slot in slots)
		{
			if (!slot.IsHotkeySlot)
			{
				continue;
			}
			KeyCode mainKey = slot.GetShortcut().MainKey;
			if (mainKey != KeyCode.None)
			{
				KeyCode keyCode = ToZInputKey(mainKey);
				similarKeyCode.Add(keyCode);
				string key = ZInput.KeyCodeToPath(keyCode);
				if (pathToButtonNames.TryGetValue(key, out var value))
				{
					similarName.UnionWith(value);
				}
			}
		}
		void AddButtonPath(string path, string buttonName)
		{
			if (!string.IsNullOrEmpty(path))
			{
				if (!pathToButtonNames.TryGetValue(path, out var value2))
				{
					value2 = new HashSet<string>();
					pathToButtonNames[path] = value2;
				}
				value2.Add(buttonName);
			}
		}
	}

	private static void SanitizeShortcutsKeys()
	{
		foreach (ConfigEntry<KeyboardShortcut> hotkeysConfig in SlotSettings.GetHotkeysConfigs())
		{
			KeyCode mainKey = hotkeysConfig.Value.MainKey;
			if (!ZInput.IsKeyCodeValid(mainKey) || (!IsCorrectKeyboardBind(mainKey) && !IsCorrectGamepadBind(mainKey) && !IsCorrectMouseBind(mainKey)))
			{
				if (!hotkeysConfig.Value.Equals(KeyboardShortcut.Empty))
				{
					SlotSettings.LogWarning($"Wrong bind data on {hotkeysConfig.Definition}: {hotkeysConfig.Value}. Hotkey cleared.");
				}
				hotkeysConfig.Value = KeyboardShortcut.Empty;
			}
			ReorderKeys(hotkeysConfig);
		}
	}

	private static bool IsCorrectKeyboardBind(KeyCode keyCode)
	{
		Key result;
		return ZInput.TryKeyCodeToKey(keyCode, out result) && result != Key.None;
	}

	private static bool IsCorrectMouseBind(KeyCode keyCode)
	{
		MouseButton result;
		return ZInput.TryKeyCodeToMouseButton(keyCode, out result) && result != MouseButton.Left && result != MouseButton.Right;
	}

	private static bool IsCorrectGamepadBind(KeyCode keyCode)
	{
		GamepadButton result;
		return ZInput.TryKeyCodeToGamepadButton(keyCode, out result);
	}

	private static void ReorderKeys(ConfigEntry<KeyboardShortcut> keyboardShortcut)
	{
		if (!IsModifier(keyboardShortcut.Value.MainKey))
		{
			return;
		}
		KeyCode key = keyboardShortcut.Value.Modifiers.FirstOrDefault((KeyCode key2) => !IsModifier(key2));
		if (key != KeyCode.None)
		{
			keyboardShortcut.Value = new KeyboardShortcut(key, keyboardShortcut.Value.Modifiers.Where((KeyCode k) => k != key).AddItem(keyboardShortcut.Value.MainKey).ToArray());
			SlotSettings.LogWarning($"Reordered bind data on {keyboardShortcut.Definition}: {keyboardShortcut.Value}.");
		}
	}

	private static bool IsModifier(KeyCode key)
	{
		return key == KeyCode.AltGr || key == KeyCode.LeftAlt || key == KeyCode.RightAlt || key == KeyCode.LeftShift || key == KeyCode.RightShift || key == KeyCode.LeftControl || key == KeyCode.RightControl || key == KeyCode.LeftMeta || key == KeyCode.RightMeta || key == KeyCode.LeftMeta || key == KeyCode.RightMeta || key == KeyCode.LeftWindows || key == KeyCode.RightWindows;
	}

	internal static bool IsAnyExtraSlotsHotkeyDown(bool checkForHeld = false)
	{
		int cacheToken = GetCacheToken();
		if (checkForHeld)
		{
			if (_heldCacheUpdatedToken == cacheToken)
			{
				return _anyExtraSlotsHotkeyHeld;
			}
			_heldCacheUpdatedToken = cacheToken;
			_anyExtraSlotsHotkeyHeld = false;
			Slots.Slot[] slots = Slots.slots;
			foreach (Slots.Slot slot in slots)
			{
				if (slot.IsHotkeySlot && slot.IsShortcutPressedWithItem())
				{
					_anyExtraSlotsHotkeyHeld = true;
					break;
				}
			}
			return _anyExtraSlotsHotkeyHeld;
		}
		if (_cacheUpdatedToken == cacheToken)
		{
			return _anyExtraSlotsHotkeyDown;
		}
		_cacheUpdatedToken = cacheToken;
		_anyExtraSlotsHotkeyDown = false;
		Slots.Slot[] slots2 = Slots.slots;
		foreach (Slots.Slot slot2 in slots2)
		{
			if (slot2.IsHotkeySlot && slot2.IsShortcutDownWithItem())
			{
				_anyExtraSlotsHotkeyDown = true;
				break;
			}
		}
		return _anyExtraSlotsHotkeyDown;
	}
}
