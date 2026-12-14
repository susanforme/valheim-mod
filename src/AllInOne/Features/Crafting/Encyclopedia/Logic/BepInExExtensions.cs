using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using VNEI.UI;

namespace VNEI.Logic;

public static class BepInExExtensions
{
	public static bool IsKeyDown(this KeyboardShortcut shortcut)
	{
		BaseUI baseUI = Plugin.GetMainUI().GetBaseUI();
		if (!baseUI || baseUI.BlockInput)
		{
			return false;
		}
		if (shortcut.MainKey == KeyCode.None || !Input.GetKeyDown(shortcut.MainKey) || !shortcut.Modifiers.All(Input.GetKey))
		{
			return false;
		}
		if (TextInput.IsVisible())
		{
			return false;
		}
		return true;
	}
}
