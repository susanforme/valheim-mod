using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dummy;

[HarmonyPatch(typeof(GameCamera), "UpdateMouseCapture")]
internal static class MouseCapturePatch
{
	private static bool Prefix()
	{
		if (!TrainingWindow.IsOpen)
		{
			return true;
		}
		ZCursor.LockState = CursorLockMode.None;
		ZCursor.Show();
		return false;
	}
}
