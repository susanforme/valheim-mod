using Jotunn.Managers;
using UnityEngine;

namespace Vapok.Common.Tools;

internal class KeyPressTool
{
	public static bool IgnoreKeyPresses(bool extra = false)
	{
		if (GUIManager.IsHeadless())
		{
			return true;
		}
		if (ZNetScene.instance == null || Player.m_localPlayer == null)
		{
			return true;
		}
		if (Minimap.IsOpen() || Console.IsVisible() || TextInput.IsVisible() || Menu.IsVisible())
		{
			return true;
		}
		if (ZNet.instance != null && ZNet.instance.InPasswordDialog())
		{
			return true;
		}
		if (Chat.instance != null && Chat.instance.HasFocus())
		{
			return true;
		}
		if (extra)
		{
			if (StoreGui.IsVisible() || InventoryGui.IsVisible())
			{
				return true;
			}
			if (TextViewer.instance != null && TextViewer.instance.IsVisible())
			{
				return true;
			}
		}
		return false;
	}

	public static bool CheckKeyDown(KeyCode value)
	{
		try
		{
			return Input.GetKeyDown(value);
		}
		catch
		{
			return false;
		}
	}

	public static bool CheckKeyHeld(KeyCode value, bool req = true)
	{
		try
		{
			return Input.GetKey(value);
		}
		catch
		{
			return !req;
		}
	}
}
