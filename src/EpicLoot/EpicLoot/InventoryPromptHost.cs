using System;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot;

public static class InventoryPromptHost
{
	[HarmonyPatch(typeof(InventoryGui), "Hide")]
	private static class InventoryGui_Hide_Patch
	{
		[UsedImplicitly]
		private static bool Prefix()
		{
			return _escapeFrame != Time.frameCount;
		}
	}

	private static ConfirmPrompt _active;

	private static int _escapeFrame = -1;

	public static bool IsOpen
	{
		get
		{
			if (_active == null)
			{
				_active = null;
				return false;
			}
			return true;
		}
	}

	public static bool Open(ConfirmPrompt prompt, Action onAccept, Action onDeny = null)
	{
		if (prompt == null)
		{
			return false;
		}
		if (IsOpen)
		{
			prompt.Close();
			return false;
		}
		_active = prompt;
		prompt.OnAccept = () =>
		{
			_active = null;
			onAccept?.Invoke();
		};
		prompt.OnDeny = () =>
		{
			_active = null;
			onDeny?.Invoke();
		};
		return true;
	}

	public static void Update()
	{
		if (!IsOpen)
		{
			return;
		}
		bool buttonDown = ZInput.GetButtonDown("JoyButtonA");
		bool keyDown = ZInput.GetKeyDown(KeyCode.Escape);
		bool flag = ZInput.GetButtonDown("JoyButtonB") | keyDown;
		ZInput.ResetButtonStatus("Use");
		ZInput.ResetButtonStatus("JoyUse");
		ZInput.ResetButtonStatus("JoyButtonA");
		ZInput.ResetButtonStatus("JoyButtonB");
		ZInput.ResetButtonStatus("JoyButtonX");
		ZInput.ResetButtonStatus("JoyButtonY");
		ZInput.ResetButtonStatus("Inventory");
		ConfirmPrompt active = _active;
		if (buttonDown)
		{
			active.OnAcceptClick();
		}
		else if (flag)
		{
			if (keyDown)
			{
				_escapeFrame = Time.frameCount;
			}
			active.OnDenyClick();
		}
	}

	public static void Cancel()
	{
		if (IsOpen)
		{
			ConfirmPrompt active = _active;
			_active = null;
			active.OnAccept = null;
			active.OnDeny = null;
			active.Close();
		}
	}
}
