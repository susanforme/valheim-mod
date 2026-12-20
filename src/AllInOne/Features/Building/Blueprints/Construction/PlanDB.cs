using System;
using System.Collections.Generic;
using System.Linq;
using Jotunn;
using Jotunn.Managers;
using UnityEngine;

namespace PlanBuild.Plans;

internal class PlanDB
{
	private static PlanDB _instance;

	public readonly Dictionary<string, Piece> PlanToOriginalMap = new Dictionary<string, Piece>();

	public readonly Dictionary<string, PlanPiecePrefab> OriginalToPlanMap = new Dictionary<string, PlanPiecePrefab>();

	public static PlanDB Instance => _instance ?? (_instance = new PlanDB());

	private static bool IsValidPieceTable(PieceTable pieceTable)
	{
		if ((bool)pieceTable)
		{
			if (!pieceTable.name.Equals("_PlanHammerPieceTable"))
			{
				return !pieceTable.name.Equals("_BlueprintPieceTable");
			}
			return false;
		}
		return false;
	}

	public void ScanPieceTables()
	{
		AllInOne.AllInOnePlugin.Log.LogDebug("Scanning PieceTables for Pieces");
		PieceTable pieceTable = PieceManager.Instance.GetPieceTable("_PlanHammerPieceTable");
		if (!pieceTable || !ZNetScene.instance) return;
		IEnumerable<PieceTable> enumerable = AllInOne.BuildingCatalog.Tables().Where(IsValidPieceTable);
		HashSet<string> hashSet = new HashSet<string>();
		foreach (PieceTable item in enumerable)
		{
			foreach (GameObject piece in item.m_pieces)
			{
				if (!piece)
				{
					AllInOne.AllInOnePlugin.Log.LogWarning("Invalid prefab in " + item.name + " PieceTable");
					continue;
				}
				Piece component = piece.GetComponent<Piece>();
				if (!component)
				{
					AllInOne.AllInOnePlugin.Log.LogWarning("Prefab " + piece.name + " has no Piece?!");
				}
				else
				{
					if (component == AllInOne.TemporaryTorch.Recipe || component.name == "piece_repair" || component.name == "piece_remove_feaster")
					{
						continue;
					}
					if (!hashSet.Add(component.name)) continue;
					try
					{
						if (OriginalToPlanMap.TryGetValue(component.name, out var value))
						{
							value.Piece.m_enabled = component.m_enabled;
							value.Piece.m_icon = PlanPiecePrefab.PlanIcon(component);
						}
						else if (CanCreatePlan(component) && EnsurePrefabRegistered(component))
						{
							PlanPiecePrefab planPiecePrefab = new PlanPiecePrefab(component);
							PrefabManager.Instance.RegisterToZNetScene(planPiecePrefab.PiecePrefab);
							PieceManager.Instance.AddPiece(planPiecePrefab);
							PlanToOriginalMap.Add(planPiecePrefab.PiecePrefab.name, planPiecePrefab.OriginalPiece);
							OriginalToPlanMap.Add(component.name, planPiecePrefab);
						}
					}
					catch (Exception arg)
					{
						AllInOne.AllInOnePlugin.Log.LogWarning($"Error while creating plan of {component.name}: {arg}");
					}
				}
			}
		}
		pieceTable.m_pieces.RemoveAll(piece => !piece || piece.name != PlanHammerPrefab.PieceDeletePlansName);
		foreach (string key in OriginalToPlanMap.Keys)
		{
			try
			{
				var plan = OriginalToPlanMap[key];
				plan.Piece.m_enabled = hashSet.Contains(key) && plan.OriginalPiece && plan.OriginalPiece.m_enabled &&
					global::BuildingPieces.PieceCatalog.AllowsBlueprint(plan.OriginalPiece.gameObject, PlanAuthority.Admin);
				if (plan.Piece.m_enabled) pieceTable.m_pieces.Add(plan.PiecePrefab);
				// Existing worlds may still contain a plan for a disabled recipe.
				if (!ZNetScene.instance.GetPrefab(plan.PiecePrefab.name))
					PrefabManager.Instance.RegisterToZNetScene(plan.PiecePrefab);
			}
			catch (Exception arg2)
			{
				AllInOne.AllInOnePlugin.Log.LogWarning($"Error while adding plan {key} to table: {arg2}");
			}
		}
		PlanManager.UpdateKnownRecipes();
	}

	internal IEnumerable<PlanPiecePrefab> GetPlanPiecePrefabs()
	{
		return OriginalToPlanMap.Values;
	}

	private bool EnsurePrefabRegistered(Piece piece)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab(piece.gameObject.name);
		if ((bool)prefab)
		{
			return true;
		}
		AllInOne.AllInOnePlugin.Log.LogWarning("Piece " + piece.name + " in Hammer not fully registered? Could not find prefab " + piece.gameObject.name);
		if (!ZNetScene.instance.m_prefabs.Contains(piece.gameObject))
		{
			AllInOne.AllInOnePlugin.Log.LogWarning(" Not registered in ZNetScene.m_prefabs! Adding now");
			ZNetScene.instance.m_prefabs.Add(piece.gameObject);
		}
		if (!ZNetScene.instance.m_namedPrefabs.ContainsKey(piece.gameObject.name.GetStableHashCode()))
		{
			AllInOne.AllInOnePlugin.Log.LogWarning(" Not registered in ZNetScene.m_namedPrefabs! Adding now");
			ZNetScene.instance.m_namedPrefabs[piece.gameObject.name.GetStableHashCode()] = piece.gameObject;
		}
		GameObject gameObject = piece.gameObject.transform.parent?.gameObject;
		if (!gameObject)
		{
			AllInOne.AllInOnePlugin.Log.LogWarning(" Prefab has no parent?! Adding to Jotunn");
			PrefabManager.Instance.AddPrefab(piece.gameObject);
		}
		else if (gameObject.scene.buildIndex != -1)
		{
			AllInOne.AllInOnePlugin.Log.LogWarning(" Prefab container not marked as DontDestroyOnLoad! Marking now");
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
		}
		return PrefabManager.Instance.GetPrefab(piece.gameObject.name) != null;
	}

	internal bool FindOriginalByPrefabName(string name, out Piece originalPiece)
	{
		return PlanToOriginalMap.TryGetValue(name, out originalPiece);
	}

	internal bool FindPlanByPrefabName(string name, out PlanPiecePrefab planPiecePrefab)
	{
		int num = name.IndexOf("(Clone)", StringComparison.Ordinal);
		if (num != -1)
		{
			name = name.Substring(0, num);
		}
		return OriginalToPlanMap.TryGetValue(name, out planPiecePrefab);
	}

	public bool CanCreatePlan(Piece piece)
	{
		if (piece.GetComponent<Plant>() == null && piece.GetComponent<TerrainOp>() == null && piece.GetComponent<TerrainModifier>() == null && piece.GetComponent<Ship>() == null && piece.GetComponent<PlanPiece>() == null && !piece.m_harvest)
		{
			return !piece.name.Equals("piece_plan_totem");
		}
		return false;
	}
}
