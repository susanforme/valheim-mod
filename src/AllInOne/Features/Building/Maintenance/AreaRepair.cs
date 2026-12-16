// Preserve the pack's AzuAreaRepair behavior: nearest pieces first, costs per repaired piece.
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(Player), "Repair")]
internal static class Patch_Player_Repair_Area
{
	[System.ThreadStatic] private static Piece checkingRepair;

	// Keep vanilla station requirements and other mods' permission checks.
	private static bool CanRepair(Player player, Piece piece)
	{
		var previous = checkingRepair;
		checkingRepair = piece;
		try { return player.CheckCanRemovePiece(piece); }
		finally { checkingRepair = previous; }
	}

	// Epic Loot protects stored materials during dismantling. Repair never removes
	// the table, so skip just its storage veto for the piece currently being checked.
	[HarmonyPatch]
	private static class EpicLootTable
	{
		// An empty TargetMethods list alone falls back to attribute patching in HarmonyX.
		[HarmonyPrepare]
		private static bool AllInOne_HasStorageCheck() => AllInOne_StorageChecks().Any();

		[HarmonyTargetMethods]
		private static IEnumerable<MethodBase> AllInOne_StorageChecks()
		{
			var check = AccessTools.DeclaredMethod(typeof(Player), nameof(Player.CheckCanRemovePiece));
			var patches = Harmony.GetPatchInfo(check);
			if (patches == null) yield break;
			foreach (var patch in patches.Postfixes)
			{
				var method = patch.PatchMethod;
				if (method.DeclaringType?.FullName != "EpicLoot.CraftingV2.Player_CheckCanRemovePiece_Patch" ||
					method.Name != "Postfix" || !method.IsStatic || method.ReturnType != typeof(void)) continue;
				var args = method.GetParameters();
				if (args.Length == 3 && args[0].ParameterType == typeof(Player) && args[1].ParameterType == typeof(Piece) &&
					args[2].ParameterType == typeof(bool).MakeByRefType()) yield return method;
			}
		}

		[HarmonyPrefix]
		private static bool AllInOne_ProtectTableOnRemoval(Player __0, Piece __1) =>
			!checkingRepair || !ReferenceEquals(checkingRepair, __1) || !ReferenceEquals(__0, Player.m_localPlayer);
	}

	internal static bool IsAreaRepair(Player player, ItemDrop.ItemData tool)
	{
		if (tool == null) return false;
		var selected = player.GetSelectedPiece();
		// InRepairMode also includes removal. Seasons and ship kits reuse repair actions.
		if (!selected || !selected.m_repairPiece || selected.m_removePiece || selected.m_name == "$seasons_clear_snow") return false;
		return tool.m_shared.m_name == "$item_hammer" || !tool.m_dropPrefab || tool.m_dropPrefab.name != "IT_ShipRepairKit";
	}

	internal static Vector3 Center(Player player)
	{
		var target = player.GetHoveringPiece();
		return target ? target.transform.position : player.transform.position;
	}

	[HarmonyPrefix, HarmonyPriority(Priority.Low)]
	private static bool AllInOne_RepairArea(Player __instance, ItemDrop.ItemData toolItem, bool __runOriginal)
	{
		// Seasons routes the hoe's snow-clearing action through a repair piece.
		if (!__runOriginal) return false;
		float radius = AllInOnePlugin.AreaRepairRadius.Value;
		if (!Settings.Ready || radius <= 0f || __instance != Player.m_localPlayer ||
			!IsAreaRepair(__instance, toolItem)) return true;

		var center = Center(__instance);
		var pieces = new List<Piece>();
		Piece.GetAllPiecesInRadius(center, radius, pieces);
		pieces.Sort((a, b) => (a.transform.position - center).sqrMagnitude.CompareTo((b.transform.position - center).sqrMagnitude));
		var tool = toolItem.m_shared;
		int repaired = 0;
		foreach (var piece in pieces)
		{
			if (!__instance.HaveStamina(tool.m_attack.m_attackStamina) ||
				(tool.m_useDurability && toolItem.m_durability <= 0f)) break;
			if (!piece || !__instance.InPlaceMode() || !CanRepair(__instance, piece) ||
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
