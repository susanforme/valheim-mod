// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

// Only gameplay dialogs own the cursor. ConfigurationManager controls its own input.
internal static class GameplayWindows
{
	internal static bool DialogOpen => StationRecipeMenu.BlockInput || LineWindow.Open || RecipePins.PinModule.DialogOpen || PortalDomain.IsOpen || PlayerListWindow.IsOpen ||
		BlueprintTool.ConfirmOpen || BlueprintTool.SelectOpen || Wardrobe.IsOpen;
	internal static bool AnyOpen => DialogOpen || ConfigActions.ManagerOpen;

	internal static void UpdateCursor()
	{
		if (!DialogOpen) return;
		ZCursor.LockState = CursorLockMode.None;
		ZCursor.Show();
	}

	internal static GUIStyle LabelStyle => GUI.skin.label;
	internal static GUIStyle DescStyle => GameSkin.Description;
	internal static GUIStyle ButtonStyle => GUI.skin.button;

	internal static void EnsureStyles() => GameSkin.Ensure();

	internal static void Panel(Rect area, float opacity)
	{
		var before = GUI.color;
		GUI.color = new Color(1, 1, 1, opacity);
		GUI.Label(area, GUIContent.none, GameSkin.Wood);
		GUI.color = before;
	}

	internal static Rect Window(int id, Rect area, GUI.WindowFunction contents, string title)
	{
		var (x, y, fit) = WindowLayout.Fit(UiScale.Width, UiScale.Height, area.x, area.y, area.width, area.height);
		if (fit <= 0) return area;
		area.position = new Vector2(x, y);
		var matrix = GUI.matrix;
		try
		{
			if (fit < 1) GUI.matrix = matrix * Matrix4x4.Scale(new Vector3(fit, fit, 1));
			area = GUI.Window(id, area, windowId =>
			{
				Panel(new Rect(0, 0, area.width, area.height), AllInOnePlugin.WindowOpacity.Value);
				GUI.Label(new Rect(16, 10, area.width - 32, 40), title, GameSkin.Title);
				contents(windowId);
				GUI.DragWindow(new Rect(0, 0, area.width, 48));
			}, GUIContent.none, GUIStyle.none);
			if (area.Contains(Event.current.mousePosition)) Input.ResetInputAxes();
			return area;
		}
		finally { GUI.matrix = matrix; }
	}

	internal static void Progress(string text, string blocked, float progress)
	{
		var pointer = UiScale.Pointer();
		var style = blocked == null ? GameSkin.Center : GameSkin.Warning;
		float width = Mathf.Min(UiScale.Width, Mathf.Max(190, style.CalcSize(new GUIContent(blocked ?? text)).x + 40));
		float height = blocked == null ? 64 : 48;
		float x = pointer.x + 20 + width > UiScale.Width ? pointer.x - width - 20 : pointer.x + 20;
		x = Mathf.Clamp(x, 0, UiScale.Width - width);
		float y = Mathf.Clamp(pointer.y - height / 2, 0, Mathf.Max(0, UiScale.Height - height));
		Panel(new Rect(x, y, width, height), .96f);
		GUI.Label(new Rect(x + 12, y + 10, width - 24, 28), blocked ?? text, style);
		if (blocked != null) return;
		GUI.Label(new Rect(x + 14, y + 39, width - 28, 10), GUIContent.none, GameSkin.Inset);
		var before = GUI.color;
		GUI.color = GameSkin.Gold;
		GUI.DrawTexture(new Rect(x + 16, y + 41, (width - 32) * Mathf.Clamp01(progress), 6), Texture2D.whiteTexture);
		GUI.color = before;
	}

	internal static Font LoadOSFont()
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
}
