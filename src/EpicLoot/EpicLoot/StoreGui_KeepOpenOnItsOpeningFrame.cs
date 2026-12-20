using HarmonyLib;
using UnityEngine;

namespace EpicLoot;

[HarmonyPatch(typeof(StoreGui))]
public static class StoreGui_KeepOpenOnItsOpeningFrame
{
	private static int _openedFrame = int.MinValue;

	private static bool _wasOpenBeforeShow;

	private static bool _reported;

	public static bool Prepare()
	{
		return AccessTools.Method(typeof(StoreGui), "Update") != null;
	}

	[HarmonyPatch("Show")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	public static void Show_Prefix(StoreGui __instance)
	{
		_wasOpenBeforeShow = IsOpen(__instance);
	}

	[HarmonyPatch("Show")]
	[HarmonyFinalizer]
	[HarmonyPriority(0)]
	public static void Show_Finalizer(StoreGui __instance)
	{
		if (!_wasOpenBeforeShow && IsOpen(__instance))
		{
			_openedFrame = Time.frameCount;
		}
	}

	[HarmonyPatch("Update")]
	[HarmonyPrefix]
	[HarmonyPriority(800)]
	public static void Update_Prefix(StoreGui __instance)
	{
		if (IsOpen(__instance) && ZInput.GetButtonDown("Use") && Time.frameCount == _openedFrame)
		{
			ZInput.ResetButtonStatus("Use");
			if (!_reported)
			{
				_reported = true;
				EpicLoot.LogWarningForce("[Trader] This client runs Player.Update before StoreGui.Update, so the Use press that opens the store is still latched when StoreGui.Update reads it, and vanilla would have closed the window in the same frame it opened -- with nothing drawn and nothing logged. Swallowing that one press so the window stays open, which is the guard InventoryGui already has and StoreGui does not. If the trader looked like it was ignoring you, this was why.");
			}
		}
	}

	private static bool IsOpen(StoreGui storeGui)
	{
		if (storeGui != null && storeGui.m_rootPanel != null)
		{
			return storeGui.m_rootPanel.activeSelf;
		}
		return false;
	}
}
