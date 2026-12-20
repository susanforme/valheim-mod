using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using EpicLoot.Config;
using EpicLoot.GatedItemType;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch]
public static class FreeBuildGuiDisplay_Recipe_GetRequiredStation_Patch
{
	[UsedImplicitly]
	private static IEnumerable<MethodBase> TargetMethods()
	{
		yield return AccessTools.DeclaredMethod(typeof(Player), "HaveRequirements", new Type[2]
		{
			typeof(Piece),
			typeof(Player.RequirementMode)
		});
		yield return AccessTools.DeclaredMethod(typeof(Player), "CheckCanRemovePiece");
		yield return AccessTools.DeclaredMethod(typeof(Hud), "SetupPieceInfo");
	}

	[UsedImplicitly]
	private static void Prefix(out CraftingStation __state, Piece piece)
	{
		__state = null;
		if (!(piece == null) && !(Player.m_localPlayer == null) && !(ZoneSystem.instance == null) && piece.m_craftingStation != null && piece.m_craftingStation.name != null && Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.FreeBuild, out var _) && CanBeFreeBuilt(piece))
		{
			__state = piece.m_craftingStation;
			piece.m_craftingStation = null;
		}
	}

	[UsedImplicitly]
	private static void Finalizer(CraftingStation __state, Piece piece)
	{
		if (__state != null && piece != null)
		{
			piece.m_craftingStation = __state;
		}
	}

	private static bool CanBeFreeBuilt(Piece piece)
	{
		if (ELConfig.GatedFreebuildMode.Value == GatedPieceTypeMode.Unlimited)
		{
			return true;
		}
		string text = "";
		switch (piece.m_craftingStation.name)
		{
		case "forge":
			if (ELConfig.GatedFreebuildMode.Value == GatedPieceTypeMode.BossKillUnlocksCurrentBiomePieces)
			{
				text = "defeated_eikthyr";
			}
			else if (ELConfig.GatedFreebuildMode.Value == GatedPieceTypeMode.BossKillUnlocksNextBiomePieces)
			{
				text = "defeated_gdking";
			}
			break;
		case "piece_stonecutter":
			if (ELConfig.GatedFreebuildMode.Value == GatedPieceTypeMode.BossKillUnlocksCurrentBiomePieces)
			{
				text = "defeated_gdking";
			}
			else if (ELConfig.GatedFreebuildMode.Value == GatedPieceTypeMode.BossKillUnlocksNextBiomePieces)
			{
				text = "defeated_eikthyr";
			}
			break;
		case "piece_artisanstation":
			if (ELConfig.GatedFreebuildMode.Value == GatedPieceTypeMode.BossKillUnlocksCurrentBiomePieces)
			{
				text = "defeated_dragon";
			}
			else if (ELConfig.GatedFreebuildMode.Value == GatedPieceTypeMode.BossKillUnlocksNextBiomePieces)
			{
				text = "defeated_bonemass";
			}
			break;
		case "blackforge":
		case "piece_magetable":
			if (ELConfig.GatedFreebuildMode.Value == GatedPieceTypeMode.BossKillUnlocksCurrentBiomePieces)
			{
				text = "defeated_goblinking";
			}
			else if (ELConfig.GatedFreebuildMode.Value == GatedPieceTypeMode.BossKillUnlocksNextBiomePieces)
			{
				text = "defeated_dragon";
			}
			break;
		default:
			return true;
		}
		if (!text.IsNullOrWhiteSpace())
		{
			return ZoneSystem.instance.GetGlobalKey(text);
		}
		return true;
	}
}
