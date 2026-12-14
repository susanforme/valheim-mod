using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class PlantingCategory
{
	private struct Original
	{
		public Piece.PieceCategory Category;

		public Piece.UsageTagFlags Usage;
	}

	[HarmonyPatch(typeof(PieceTable), "UpdateAvailable")]
	private static class PieceTable_UpdateAvailable_Patch
	{
		private static void Prefix(PieceTable __instance)
		{
			bool flag = _hasCategory && Selection_Patches.IsHoeTable(__instance);
			if (flag && (!LandscapeTools.Enabled || !LandscapeSettings.enablePlanting.Value))
			{
				__instance.m_pieces.RemoveAll((GameObject prefab) => prefab != null && IsPlantingPiece(prefab.GetComponent<Piece>()));
				flag = false;
			}
			if (flag)
			{
				Sync(__instance);
			}
			foreach (KeyValuePair<Piece, Original> original in Originals)
			{
				Piece key = original.Key;
				if (!(key == null))
				{
					if (flag)
					{
						key.m_category = _category;
						key.m_usage = PieceManager.Instance.FindUsageTagFlags(key, guessUsage: false);
					}
					else
					{
						key.m_category = original.Value.Category;
						key.m_usage = original.Value.Usage;
					}
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UpdatePlacement")]
	private static class Player_UpdatePlacement_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static void Prefix(Player __instance, PieceTable ___m_buildPieces, out Skills.SkillType? __state)
		{
			__state = null;
			if (!(__instance != Player.m_localPlayer) && Selection_Patches.IsHoeTable(___m_buildPieces) && IsPlantingPiece(___m_buildPieces.GetSelectedPiece()))
			{
				__state = ___m_buildPieces.m_skill;
				___m_buildPieces.m_skill = PlantingSkill();
			}
		}

		private static void Finalizer(PieceTable ___m_buildPieces, Skills.SkillType? __state)
		{
			if (__state.HasValue && ___m_buildPieces != null)
			{
				___m_buildPieces.m_skill = __state.Value;
			}
		}
	}

	internal const string CategoryName = "Planting";

	private const string CultivatorName = "Cultivator";

	private static readonly Dictionary<Piece, Original> Originals = new Dictionary<Piece, Original>();

	private static readonly List<GameObject> Planting = new List<GameObject>();

	private static Piece.PieceCategory _category;

	private static bool _hasCategory;

	internal static void Register()
	{
		PieceTable pieceTable = PieceManager.Instance.GetPieceTable("_DirtyHoePieceTable");
		if (!(pieceTable == null))
		{
			_category = PieceManager.Instance.AddPieceCategory("Planting");
			_hasCategory = true;
			if (LandscapeSettings.enablePlanting.Value)
			{
				Sync(pieceTable);
			}
		}
	}

	internal static bool IsPlantingPiece(Piece piece)
	{
		if (piece != null)
		{
			return Originals.ContainsKey(piece);
		}
		return false;
	}

	private static PieceTable CultivatorTable()
	{
		GameObject gameObject = ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab("Cultivator") : null);
		if (gameObject == null)
		{
			gameObject = PrefabManager.Cache.GetPrefab<GameObject>("Cultivator");
		}
		if (!(gameObject == null))
		{
			return gameObject.GetComponent<ItemDrop>()?.m_itemData.m_shared.m_buildPieces;
		}
		return null;
	}

	internal static void Sync(PieceTable hoeTable)
	{
		PieceTable pieceTable = CultivatorTable();
		if (pieceTable == null)
		{
			return;
		}
		Planting.Clear();
		foreach (GameObject piece2 in pieceTable.m_pieces)
		{
			Piece piece = ((piece2 == null) ? null : piece2.GetComponent<Piece>());
			if (piece == null || piece2.GetComponent<TerrainOp>() != null || Planting.Contains(piece2))
			{
				continue;
			}
			if (!Originals.ContainsKey(piece))
			{
				if (hoeTable.m_pieces.Contains(piece2))
				{
					continue;
				}
				Originals[piece] = new Original
				{
					Category = piece.m_category,
					Usage = piece.m_usage
				};
			}
			Planting.Add(piece2);
		}
		int num = hoeTable.m_pieces.Count - Planting.Count;
		if (num < 0 || !hoeTable.m_pieces.GetRange(num, Planting.Count).SequenceEqual(Planting))
		{
			hoeTable.m_pieces.RemoveAll((GameObject prefab) => Planting.Contains(prefab));
			hoeTable.m_pieces.AddRange(Planting);
		}
	}

	private static Skills.SkillType PlantingSkill()
	{
		PieceTable pieceTable = CultivatorTable();
		if (!(pieceTable != null) || pieceTable.m_skill == Skills.SkillType.None)
		{
			return Skills.SkillType.Farming;
		}
		return pieceTable.m_skill;
	}
}
