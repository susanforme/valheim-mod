using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using AllInOne;
using AllInOne.Planting;

namespace AllInOne.SkillFeatures.Grid;

internal static partial class PlantGrid
{
	private static int world;
	private static bool planting;
	private static Piece pending;
	private static Player payer;

	private static bool Eligible(Player player) =>
		AllInOne.Settings.Ready && ModContext.config?.ModActive != true && player && player == Player.m_localPlayer &&
		player.IsOwner() && !player.IsDead() && !player.IsTeleporting();

	// Vanilla debits the root after TryPlacePiece. A direct PlacePiece call (e.g.
	// replanting) and a cancelled debit must never start a second planting grid.
	internal static void AfterRoot(Player player, Piece piece)
	{
		EndPlacement();
		if (!Eligible(player) || !piece) return;
		if (player.m_noPlacementCost || ZoneSystem.instance.GetGlobalKey(piece.FreeBuildKey()))
		{
			PlantGhostsWithCosts(player, piece, true);
			return;
		}
		pending = piece;
		payer = player;
	}

	internal static void AfterDebit(Player player, Piece.Requirement[] requirements, bool vanilla)
	{
		if (!pending || payer != player || pending.m_resources != requirements) return;
		var piece = pending;
		EndPlacement();
		if (Eligible(player) && (vanilla || CraftFromContainers.PlacementPaid(requirements)))
			PlantGhostsWithCosts(player, piece, false);
	}

	internal static IEnumerator PlantBatch(Player player, Piece piece, List<(Vector3, Quaternion)> targets, bool free, int session)
	{
		if (planting || session != world) yield break;
		planting = true;
		var tool = player.GetRightItem();
		try
		{
			int placed = 0;
			for (int start = 0; start < targets.Count; start += 32)
			{
				if (session != world || !Eligible(player) || !piece || player.GetRightItem() != tool) yield break;
				int count = System.Math.Min(32, targets.Count - start);
				if (!free) yield return CraftFromContainers.AuthorizePlanting(player, piece, count);
				else yield return null;
				for (int i = start; i < start + count; i++)
				{
					if (session != world || !Eligible(player) || !piece || player.GetRightItem() != tool) yield break;
					var (position, rotation) = targets[i];
					if (!TryPlant(player, piece, position, rotation, placed)) yield break;
					placed++;
				}
			}
		}
		finally
		{
			if (session == world)
			{
				planting = false;
				if (!free) CraftFromContainers.CancelPlanting(player, piece);
			}
		}
	}

	internal static void ResetPayment()
	{
		world++;
		planting = false;
		EndPlacement();
	}

	internal static void EndPlacement()
	{
		pending = null;
		payer = null;
	}
}
