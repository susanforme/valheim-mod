using HarmonyLib;
using UnityEngine;

namespace EpicLoot;

[HarmonyPatch(typeof(StoreGui), "Show")]
public static class StoreGui_Show_RecoverFromVisibleDesync
{
	[HarmonyPrefix]
	public static void Prefix(StoreGui __instance, Trader __0)
	{
		if (!(__instance == null) && !(__0 == null) && !(__instance.m_trader != __0) && StoreGui.IsVisible())
		{
			GameObject rootPanel = __instance.m_rootPanel;
			if (!(rootPanel != null) || !rootPanel.activeInHierarchy)
			{
				EpicLoot.LogWarningForce($"[Trader] StoreGui says it is showing '{__0.m_name}' (hiddenFrames={__instance.m_hiddenFrames}) " + "while its window is not in an active hierarchy (root=" + ((rootPanel == null) ? "null" : (rootPanel.activeSelf ? "active" : "inactive")) + ", " + $"gui={__instance.gameObject.activeInHierarchy}). Show would have done nothing; forcing it to reopen.");
				__instance.m_hiddenFrames = 2;
			}
		}
	}
}
