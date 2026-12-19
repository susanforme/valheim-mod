using HarmonyLib;
using UnityEngine;

namespace AllInOne;

// Intercept before vanilla dispatches to an inlet switch, the station or a workshop.
[HarmonyPatch(typeof(Player), "Interact")]
internal static class StationRename
{
	[HarmonyPrefix, HarmonyPriority(Priority.First)]
	private static bool AllInOne_RenameStation(Player __instance, GameObject go, bool hold, bool alt, bool __runOriginal)
	{
		if (!__runOriginal || !alt || __instance != Player.m_localPlayer || !PeerSession.Current ||
			!Settings.Ready || !LineSettings.Naming.Value || __instance.InAttack() || __instance.InDodge() ||
			go != __instance.GetHoverObject() || !StationToggle.Hover(out var record, naming: true)) return __runOriginal;

		// Holding the rename chord must never feed, collect or open a second prompt.
		if (!hold && (!PrivateArea.CheckAccess(record.GetPosition()) || !LineCatalog.RenameStation(record)))
			__instance.Message(MessageHud.MessageType.Center, Loc.T("line.denied"));
		return false;
	}
}
