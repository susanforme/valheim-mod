using System.Reflection;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class Selection_Patches
{
	[HarmonyPatch(typeof(Player), "SetupPlacementGhost")]
	private static class Player_SetupPlacementGhost_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static void Postfix(Player __instance, PieceTable ___m_buildPieces)
		{
			if (_restoring || __instance != Player.m_localPlayer || !IsHoeTable(___m_buildPieces))
			{
				return;
			}
			if (_restoredFor != __instance)
			{
				_restoredFor = __instance;
				if (!Restore(__instance, ___m_buildPieces))
				{
					return;
				}
			}
			Save(__instance, ___m_buildPieces);
		}
	}

	private const string SavedPieceKey = SaveKeys.HoeLastPiece;

	private static readonly FieldInfo SelectedCategoryField = AccessTools.Field(typeof(PieceTable), "m_selectedCategory");

	private static PieceTable _hoeTable;

	private static Player _restoredFor;

	private static bool _restoring;

	private static readonly AccessTools.FieldRef<Player, PieceTable> BuildPiecesField = AccessTools.FieldRefAccess<Player, PieceTable>("m_buildPieces");

	internal static bool IsUsingHoe(Player player)
	{
		if (player != null && player.InPlaceMode())
		{
			return IsHoeTable(BuildPiecesField(player));
		}
		return false;
	}

	internal static bool IsHoeTable(PieceTable table)
	{
		if (table == null)
		{
			return false;
		}
		if (_hoeTable == null)
		{
			_hoeTable = PieceManager.Instance.GetPieceTable("_DirtyHoePieceTable");
		}
		if (_hoeTable != null)
		{
			return table == _hoeTable;
		}
		return false;
	}

	private static bool Restore(Player player, PieceTable table)
	{
		if (!player.m_customData.TryGetValue(SaveKeys.HoeLastPiece, out var value) || string.IsNullOrEmpty(value))
		{
			return true;
		}
		Piece piece = null;
		foreach (GameObject piece2 in table.m_pieces)
		{
			if (piece2 != null && piece2.name == value)
			{
				piece = piece2.GetComponent<Piece>();
				break;
			}
		}
		if (piece == null || !table.GetPieceIndex(piece, out var index, out var category))
		{
			return false;
		}
		SelectedCategoryField.SetValue(table, category);
		_restoring = true;
		try
		{
			player.SetSelectedPiece(index);
		}
		finally
		{
			_restoring = false;
		}
		return true;
	}

	private static void Save(Player player, PieceTable table)
	{
		Piece selectedPiece = table.GetSelectedPiece();
		if (selectedPiece != null)
		{
			player.m_customData[SaveKeys.HoeLastPiece] = selectedPiece.gameObject.name;
		}
	}
}
