// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

// Only gameplay dialogs own the cursor. ConfigurationManager controls its own input.
internal static class GameplayWindows
{
	internal static bool DialogOpen => RecipePins.PinModule.DialogOpen || PortalListModule.IsOpen || PlayerListWindow.IsOpen ||
		BlueprintTool.ConfirmOpen || BlueprintTool.SelectOpen || Logistics.NearbyStorageWindow.IsOpen || Wardrobe.IsOpen;
	internal static bool AnyOpen => DialogOpen || ConfigActions.ManagerOpen;

	internal static void UpdateCursor()
	{
		if (!DialogOpen) return;
		ZCursor.LockState = CursorLockMode.None;
		ZCursor.Show();
	}

	private static Font _unicodeFont;
	private static GUIStyle _desc, _label, _button, _window;
	private static Texture2D _windowBg;
	private static float _bgOpacity = -1f;
	private static string _styleLanguage, _fontLanguage;

	internal static GUIStyle LabelStyle => _label;
	internal static GUIStyle DescStyle => _desc;
	internal static GUIStyle ButtonStyle => _button;
	internal static GUIStyle WindowStyle => _window;

	internal static void EnsureStyles()
	{
		EnsureWindowStyle();
		if (_label == null || _styleLanguage != Loc.CurrentLanguage)
		{
			_styleLanguage = Loc.CurrentLanguage;
			bool num = Loc.CurrentLanguage != "English";
			if (num && (_unicodeFont == null || _fontLanguage != Loc.CurrentLanguage))
			{
				_fontLanguage = Loc.CurrentLanguage;
				_unicodeFont = LoadOSFont();
			}
			Font font = (num ? _unicodeFont : null);
			_desc = new GUIStyle(GUI.skin.label);
			_desc.normal.textColor = new Color(0.72f, 0.72f, 0.72f);
			_desc.wordWrap = true;
			_desc.fontSize = 11;
			if (font != null)
			{
				_desc.font = font;
			}
			_label = new GUIStyle(GUI.skin.label);
			_label.fontSize = 13;
			if (font != null)
			{
				_label.font = font;
			}
			_button = new GUIStyle(GUI.skin.button);
			_button.fontSize = 13;
			if (font != null)
			{
				_button.font = font;
			}
		}
	}

	private static Font LoadOSFont()
	{
		string[] array = { "Microsoft YaHei", "Microsoft JhengHei", "SimHei", "PingFang SC", "Noto Sans CJK SC", "Noto Sans CJK TC" };
		string[] array2 = { "Segoe UI", "Arial", "Tahoma", "Arial Unicode MS", "DejaVu Sans", "Noto Sans", "Liberation Sans" };
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		try
		{
			string[] oSInstalledFontNames = Font.GetOSInstalledFontNames();
			if (oSInstalledFontNames != null)
			{
				hashSet.UnionWith(oSInstalledFontNames);
			}
		}
		catch
		{
		}
		List<string> list = new List<string>();
		string[] array3 = array;
		foreach (string item in array3)
		{
			if (hashSet.Contains(item) && !list.Contains(item))
			{
				list.Add(item);
			}
		}
		array3 = array2;
		foreach (string item2 in array3)
		{
			if (hashSet.Contains(item2) && !list.Contains(item2))
			{
				list.Add(item2);
			}
		}
		if (list.Count == 0)
		{
			return null;
		}
		try
		{
			return Font.CreateDynamicFontFromOSFont(list.ToArray(), 14);
		}
		catch
		{
			return null;
		}
	}

	private static void EnsureWindowStyle()
	{
		float num = ((AllInOnePlugin.WindowOpacity != null) ? AllInOnePlugin.WindowOpacity.Value : 0.8f);
		if (_window == null || !Mathf.Approximately(_bgOpacity, num))
		{
			_bgOpacity = num;
			if (_windowBg == null)
			{
				_windowBg = new Texture2D(1, 1);
				_windowBg.wrapMode = TextureWrapMode.Repeat;
			}
			_windowBg.SetPixel(0, 0, new Color(0.07f, 0.09f, 0.12f, num));
			_windowBg.Apply();
			_window = new GUIStyle(GUI.skin.window);
			_window.normal.background = _windowBg;
			_window.onNormal.background = _windowBg;
			_window.focused.background = _windowBg;
			_window.onFocused.background = _windowBg;
			_window.normal.textColor = new Color(1f, 0.83f, 0.45f);
			_window.onNormal.textColor = new Color(1f, 0.83f, 0.45f);
		}
	}
}
