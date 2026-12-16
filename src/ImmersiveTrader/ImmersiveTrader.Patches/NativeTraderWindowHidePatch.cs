using HarmonyLib;
using ImmersiveTrader.Quests;
using UnityEngine;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(StoreGui), "Hide")]
internal static class NativeTraderWindowHidePatch
{
	private static void Postfix()
	{
		if (NativeTraderWindow.HasActiveHelper)
		{
			GameObject activeNpc = NativeTraderWindow.ActiveNpc;
			Player localPlayer = Player.m_localPlayer;
			float num = ((activeNpc != null && localPlayer != null) ? Vector3.Distance(activeNpc.transform.position, localPlayer.transform.position) : (-1f));
			Plugin.Log.LogDebug($"Native shop closed after {Time.frameCount - NativeTraderWindow.OpeningFrame} frames; " + $"NPC distance={num:0.0} m, helper distance={NativeTraderWindow.HelperDistance(localPlayer):0.0} m, " + $"inventory={InventoryGui.IsVisible()}, map={Minimap.IsOpen()}, " + $"dead={localPlayer != null && localPlayer.IsDead()}, cutscene={localPlayer != null && localPlayer.InCutscene()}, " + string.Format("Use={0}, Escape={1}, Back={2}.", ZInput.GetButtonDown("Use"), ZInput.GetKeyDown(KeyCode.Escape), ZInput.GetButtonDown("JoyButtonB")));
			NativeTraderWindow.Close();
			TraderDock.StoreHidden();
		}
	}
}
