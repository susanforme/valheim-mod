// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using UnityEngine;

namespace AllInOne.RecipePins;

internal static class InputHelper
{
	public static bool IsInputBlocked()
	{
		if (GroupNameDialog.IsDialogOpen)
		{
			return true;
		}
		if (ConfirmDialog.IsDialogOpen)
		{
			return true;
		}
		if (PinCountPanel.IsOpen)
		{
			return true;
		}
		if (Console.IsVisible())
		{
			return true;
		}
		if (Menu.IsVisible())
		{
			return true;
		}
		if (Chat.instance != null && Chat.instance.HasFocus())
		{
			return true;
		}
		if (TextInput.IsVisible())
		{
			return true;
		}
		if (Minimap.InTextInput())
		{
			return true;
		}
		Hud instance = Hud.instance;
		if (instance != null && instance.m_buildUi != null && instance.m_buildUi.SearchFieldFocused)
		{
			return true;
		}
		return false;
	}

	public static bool IsMouseOverRect(RectTransform rect, bool logHit = true)
	{
		if (rect == null)
		{
			DebugLogger.Verbose("IsMouseOverRect: rect is null");
			return false;
		}
		bool num = RectTransformUtility.RectangleContainsScreenPoint(rect, Input.mousePosition);
		if (num && logHit)
		{
			DebugLogger.Verbose("Mouse over rect: " + rect.gameObject.name);
		}
		return num;
	}
}
