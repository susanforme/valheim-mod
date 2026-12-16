// Preserve the pack's AzuAreaRepair behavior: nearest pieces first, costs per repaired piece.
using System.Collections.Generic;
using HarmonyLib;

namespace AllInOne;

[HarmonyPatch(typeof(Player), "Repair")]
internal static class Patch_Player_Repair_Area
{
	[HarmonyPrefix, HarmonyPriority(Priority.Low)]
	private static bool AllInOne_RepairArea(Player __instance, ItemDrop.ItemData toolItem, bool __runOriginal)
	{
		// Seasons routes the hoe's snow-clearing action through a repair piece.
		if (!__runOriginal) return false;
		float radius = AllInOnePlugin.AreaRepairRadius.Value;
		if (!Settings.Ready || radius <= 0f || __instance != Player.m_localPlayer ||
			!__instance.InRepairMode() || toolItem == null) return true;

		var target = __instance.GetHoveringPiece();
		var center = target != null ? target.transform.position : __instance.transform.position;
		var pieces = new List<Piece>();
		Piece.GetAllPiecesInRadius(center, radius, pieces);
		pieces.Sort((a, b) => (a.transform.position - center).sqrMagnitude.CompareTo((b.transform.position - center).sqrMagnitude));
		var tool = toolItem.m_shared;
		int repaired = 0;
		foreach (var piece in pieces)
		{
			if (!__instance.HaveStamina(tool.m_attack.m_attackStamina) ||
				(tool.m_useDurability && toolItem.m_durability <= 0f)) break;
			if (!piece || !__instance.InPlaceMode() || !__instance.CheckCanRemovePiece(piece) ||
				!PrivateArea.CheckAccess(piece.transform.position)) continue;
			var wear = piece.GetComponent<WearNTear>();
			if (!wear || !wear.Repair()) continue;
			__instance.FaceLookDirection();
			__instance.m_zanim.SetTrigger(tool.m_attack.m_attackAnimation);
			piece.m_placeEffect.Create(piece.transform.position, piece.transform.rotation);
			__instance.UseStamina(tool.m_attack.m_attackStamina);
			__instance.UseEitr(tool.m_attack.m_attackEitr);
			if (tool.m_useDurability) toolItem.m_durability -= tool.m_useDurabilityDrain;
			repaired++;
		}
		__instance.Message(MessageHud.MessageType.TopLeft, Loc.T("area_repaired", repaired));
		return false;
	}
}
