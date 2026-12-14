using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Jotunn;
using Jotunn.Managers;
using UnityEngine;

namespace PlanBuild.Plans;

internal class PlanDB
{
	private class PieceRequirements
	{
		private readonly Dictionary<string, int> requirements;

		public PieceRequirements(Dictionary<string, int> requirements)
		{
			this.requirements = requirements;
		}

		public override int GetHashCode()
		{
			int num = 13;
			IOrderedEnumerable<KeyValuePair<string, int>> orderedEnumerable = requirements.OrderBy((KeyValuePair<string, int> kvp) => kvp.Key);
			foreach (KeyValuePair<string, int> item in orderedEnumerable)
			{
				num = num * 7 + item.Key.GetHashCode();
				num = num * 7 + item.Value.GetHashCode();
			}
			return num;
		}

		public override bool Equals(object obj)
		{
			if (!(obj is PieceRequirements pieceRequirements))
			{
				return false;
			}
			if (requirements.Count == pieceRequirements.requirements.Count)
			{
				return !requirements.Except(pieceRequirements.requirements).Any();
			}
			return false;
		}

		public override string ToString()
		{
			return string.Join(", ", requirements.Select((KeyValuePair<string, int> x) => x.Key + ":" + x.Value));
		}
	}

	private static PlanDB _instance;

	public readonly Dictionary<string, Piece> PlanToOriginalMap = new Dictionary<string, Piece>();

	public readonly Dictionary<string, PlanPiecePrefab> OriginalToPlanMap = new Dictionary<string, PlanPiecePrefab>();

	public Dictionary<string, List<Piece>> NamePiecePrefabMapping = new Dictionary<string, List<Piece>>();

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
		Jotunn.Logger.LogDebug("Scanning PieceTables for Pieces");
		PieceTable pieceTable = PieceManager.Instance.GetPieceTable("_PlanHammerPieceTable");
		if (!pieceTable || !ZNetScene.instance) return;
		IEnumerable<PieceTable> enumerable = Resources.FindObjectsOfTypeAll<PieceTable>().Where(IsValidPieceTable);
		HashSet<string> hashSet = new HashSet<string>();
		foreach (PieceTable item in enumerable)
		{
			foreach (GameObject piece in item.m_pieces)
			{
				if (!piece)
				{
					Jotunn.Logger.LogWarning("Invalid prefab in " + item.name + " PieceTable");
					continue;
				}
				Piece component = piece.GetComponent<Piece>();
				if (!component)
				{
					Jotunn.Logger.LogWarning("Prefab " + piece.name + " has no Piece?!");
				}
				else
				{
					if (component.name == "piece_repair" || component.name == "piece_remove_feaster")
					{
						continue;
					}
					if (hashSet.Contains(component.name))
					{
						Jotunn.Logger.LogDebug("Multiple prefabs with name: " + component.name);
					}
					else
					{
						hashSet.Add(component.name);
					}
					try
					{
						if (OriginalToPlanMap.TryGetValue(component.name, out var value))
						{
							value.Piece.m_enabled = component.m_enabled;
							value.Piece.m_icon = component.m_icon;
						}
						else if (CanCreatePlan(component) && EnsurePrefabRegistered(component))
						{
							PlanPiecePrefab planPiecePrefab = new PlanPiecePrefab(component);
							PrefabManager.Instance.RegisterToZNetScene(planPiecePrefab.PiecePrefab);
							PieceManager.Instance.AddPiece(planPiecePrefab);
							PlanToOriginalMap.Add(planPiecePrefab.PiecePrefab.name, planPiecePrefab.OriginalPiece);
							OriginalToPlanMap.Add(component.name, planPiecePrefab);
							if (!NamePiecePrefabMapping.TryGetValue(component.m_name, out var value2))
							{
								value2 = new List<Piece>();
								NamePiecePrefabMapping.Add(component.m_name, value2);
							}
							value2.Add(component);
						}
					}
					catch (Exception arg)
					{
						Jotunn.Logger.LogWarning($"Error while creating plan of {component.name}: {arg}");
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
					global::MVBP.MorePrefabs.AllowsBlueprint(plan.OriginalPiece.gameObject, PlanAuthority.Admin);
				if (plan.Piece.m_enabled) pieceTable.m_pieces.Add(plan.PiecePrefab);
				// Existing worlds may still contain a plan for a disabled recipe.
				if (!ZNetScene.instance.GetPrefab(plan.PiecePrefab.name))
					PrefabManager.Instance.RegisterToZNetScene(plan.PiecePrefab);
			}
			catch (Exception arg2)
			{
				Jotunn.Logger.LogWarning($"Error while adding plan {key} to table: {arg2}");
			}
		}
		WarnDuplicatesWithDifferentResources();
	}

	private void WarnDuplicatesWithDifferentResources()
	{
		Dictionary<string, IEnumerable<IGrouping<PieceRequirements, Piece>>> dictionary = new Dictionary<string, IEnumerable<IGrouping<PieceRequirements, Piece>>>();
		foreach (KeyValuePair<string, List<Piece>> item in NamePiecePrefabMapping)
		{
			List<Piece> value = item.Value;
			if (value.Count != 1)
			{
				IEnumerable<IGrouping<PieceRequirements, Piece>> enumerable = from x in value
					group x by GetResourceMap(x);
				if (enumerable.Count() > 1)
				{
					dictionary[item.Key] = enumerable;
				}
			}
		}
		if (!dictionary.Any())
		{
			return;
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("Warning for mod developers:\nMultiple pieces with the same m_name but different resource requirements, this will cause issues with Player.m_knownRecipes!");
		foreach (KeyValuePair<string, IEnumerable<IGrouping<PieceRequirements, Piece>>> item2 in dictionary)
		{
			stringBuilder.AppendLine("Piece.m_name: " + item2.Key);
			foreach (IGrouping<PieceRequirements, Piece> item3 in item2.Value)
			{
				stringBuilder.AppendLine($" Requirements: {item3.Key}");
				stringBuilder.AppendLine(" Pieces: " + string.Join(", ", item3.Select((Piece x) => x.name)) + "\n");
			}
		}
		Jotunn.Logger.LogWarning(stringBuilder.ToString());
	}

	private PieceRequirements GetResourceMap(Piece y)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		Piece.Requirement[] array = y.m_resources ?? Array.Empty<Piece.Requirement>();
		foreach (Piece.Requirement requirement in array)
		{
			if (!(requirement?.m_resItem == null))
			{
				dictionary[requirement.m_resItem.m_itemData.m_shared.m_name] = requirement.m_amount;
			}
		}
		return new PieceRequirements(dictionary);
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
		Jotunn.Logger.LogWarning("Piece " + piece.name + " in Hammer not fully registered? Could not find prefab " + piece.gameObject.name);
		if (!ZNetScene.instance.m_prefabs.Contains(piece.gameObject))
		{
			Jotunn.Logger.LogWarning(" Not registered in ZNetScene.m_prefabs! Adding now");
			ZNetScene.instance.m_prefabs.Add(piece.gameObject);
		}
		if (!ZNetScene.instance.m_namedPrefabs.ContainsKey(piece.gameObject.name.GetStableHashCode()))
		{
			Jotunn.Logger.LogWarning(" Not registered in ZNetScene.m_namedPrefabs! Adding now");
			ZNetScene.instance.m_namedPrefabs[piece.gameObject.name.GetStableHashCode()] = piece.gameObject;
		}
		GameObject gameObject = piece.gameObject.transform.parent?.gameObject;
		if (!gameObject)
		{
			Jotunn.Logger.LogWarning(" Prefab has no parent?! Adding to Jotunn");
			PrefabManager.Instance.AddPrefab(piece.gameObject);
		}
		else if (gameObject.scene.buildIndex != -1)
		{
			Jotunn.Logger.LogWarning(" Prefab container not marked as DontDestroyOnLoad! Marking now");
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
		}
		return PrefabManager.Instance.GetPrefab(piece.gameObject.name) != null;
	}

	internal bool FindOriginalByPrefabName(string name, out Piece originalPiece)
	{
		return PlanToOriginalMap.TryGetValue(name, out originalPiece);
	}

	internal bool FindOriginalByPieceName(string m_name, out List<Piece> originalPieces)
	{
		return NamePiecePrefabMapping.TryGetValue(m_name, out originalPieces);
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
