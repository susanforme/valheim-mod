// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class AreaRepair
{
	private static readonly List<Piece> Pieces = new List<Piece>();

	private static AccessTools.FieldRef<WearNTear, ZNetView> _nview;

	private static AccessTools.FieldRef<WearNTear, float> _lastRepair;

	private static AccessTools.FieldRef<Player, bool> _noCost;

	private static MethodInfo _buildStamina;

	internal static void AfterRepair(Player player, ItemDrop.ItemData tool)
	{
		if (AllInOnePlugin.AreaRepairRadius == null)
		{
			return;
		}
		float value = AllInOnePlugin.AreaRepairRadius.Value;
		if (value <= 0f || player == null || player != Player.m_localPlayer || tool == null)
		{
			return;
		}
		Piece hoveringPiece = player.GetHoveringPiece();
		if (hoveringPiece == null)
		{
			return;
		}
		if (_nview == null)
		{
			_nview = AccessTools.FieldRefAccess<WearNTear, ZNetView>("m_nview");
			_lastRepair = AccessTools.FieldRefAccess<WearNTear, float>("m_lastRepair");
			_noCost = AccessTools.FieldRefAccess<Player, bool>("m_noPlacementCost");
			_buildStamina = AccessTools.Method(typeof(Player), "GetBuildStamina");
		}
		WearNTear component = hoveringPiece.GetComponent<WearNTear>();
		bool flag = component != null && Mathf.Approximately(_lastRepair(component), Time.time);
		if (!flag && !CanTouch(player, hoveringPiece))
		{
			return;
		}
		Pieces.Clear();
		Piece.GetAllPiecesInRadius(hoveringPiece.transform.position, value, Pieces);
		int num = 0;
		for (int i = 0; i < Pieces.Count; i++)
		{
			Piece piece = Pieces[i];
			if (piece == null || piece == hoveringPiece)
			{
				continue;
			}
			WearNTear component2 = piece.GetComponent<WearNTear>();
			if (!(component2 == null))
			{
				ZNetView zNetView = _nview(component2);
				if (!(zNetView == null) && zNetView.IsValid() && !(zNetView.GetZDO().GetFloat(ZDOVars.s_health, component2.m_health) >= component2.m_health) && CanTouch(player, piece) && component2.Repair())
				{
					num++;
				}
			}
		}
		Pieces.Clear();
		if (num == 0)
		{
			return;
		}
		if (!flag)
		{
			player.UseStamina((_buildStamina != null) ? ((float)_buildStamina.Invoke(player, null)) : 0f);
			player.UseEitr(tool.m_shared.m_attack.m_attackEitr);
			if (tool.m_shared.m_useDurability)
			{
				tool.m_durability -= tool.m_shared.m_useDurabilityDrain * Game.m_durabilityRate;
			}
			hoveringPiece.m_placeEffect.Create(hoveringPiece.transform.position, hoveringPiece.transform.rotation, null, 1f, -1, player.GetZDOID());
		}
		player.Message(MessageHud.MessageType.TopLeft, string.Format(Loc.T("area_repaired", "Repaired {0} pieces nearby"), num));
	}

	private static bool CanTouch(Player player, Piece piece)
	{
		if (piece.m_craftingStation != null && !_noCost(player) && !CraftingStation.HaveBuildStationInRange(piece.m_craftingStation.m_name, player.transform.position) && !ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoWorkbench))
		{
			return false;
		}
		return PrivateArea.CheckAccess(piece.transform.position, 0f, flash: false);
	}
}

[HarmonyPatch(typeof(Player), "Repair")]
internal static class Patch_Player_Repair_Area
{
	private static void Postfix(Player __instance, ItemDrop.ItemData toolItem)
	{
		AreaRepair.AfterRepair(__instance, toolItem);
	}
}
