using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PlanBuild.Blueprints;

internal class Selection : IEnumerable<ZDOID>, IEnumerable
{
	public const int MAX_HIGHLIGHT_PER_FRAME = 50;

	public const int MAX_GROW_PER_FRAME = 50;

	public static int GrowMask;

	private static Selection _instance;

	private readonly ZDOIDSet SelectedZDOIDs = new ZDOIDSet();

	private readonly ZDOIDSet HighlightedZDOIDs = new ZDOIDSet();

	private Coroutine UnhighlightCoroutine;

	public static Selection Instance => _instance ?? (_instance = new Selection());

	public int SnapPoints { get; internal set; }

	public int CenterMarkers { get; internal set; }

	public int TerrainMods { get; internal set; }

	public static void Init()
	{
		GrowMask = LayerMask.GetMask("Default", "piece", "piece_nonsolid");
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	public IEnumerator<ZDOID> GetEnumerator()
	{
		foreach (ZDOID item in new List<ZDOID>(SelectedZDOIDs))
		{
			yield return item;
		}
	}

	public bool Add(ZDOID zdoid)
	{
		GameObject gameObject = BlueprintManager.GetGameObject(zdoid);
		if ((bool)gameObject && gameObject.TryGetComponent<Piece>(out var component))
		{
			return AddPiece(component);
		}
		if (SelectedZDOIDs.Add(zdoid))
		{
			return true;
		}
		return false;
	}

	public bool AddPiece(Piece piece)
	{
		ZDOID? zDOID = piece.m_nview?.GetZDO()?.m_uid;
		if (zDOID.HasValue && SelectedZDOIDs.Add(zDOID.Value))
		{
			AttachListener(piece);
			Highlight(zDOID.Value, piece.gameObject);
			if (piece.name.StartsWith("piece_bpsnappoint", StringComparison.Ordinal))
			{
				SnapPoints++;
			}
			else if (piece.name.StartsWith("piece_bpcenterpoint", StringComparison.Ordinal))
			{
				CenterMarkers++;
			}
			else if (piece.name.StartsWith("piece_bpterrainmod", StringComparison.Ordinal))
			{
				TerrainMods++;
			}
			return true;
		}
		return false;
	}

	public void AddPiecesInRadius(Vector3 worldPos, float radius, bool onlyPlanned = false)
	{
		Vector2 a = new Vector2(worldPos.x, worldPos.z);
		foreach (Piece s_allPiece in Piece.s_allPieces)
		{
			Vector3 position = s_allPiece.transform.position;
			if (Vector2.Distance(a, new Vector2(position.x, position.z)) <= radius && BlueprintManager.CanCapture(s_allPiece, onlyPlanned))
			{
				AddPiece(s_allPiece);
			}
		}
	}

	public void AddPiecesBetween(Piece startPiece, Piece endPiece)
	{
		Bounds bounds = default(Bounds);
		bounds.SetMinMax(Vector3.Min(startPiece.GetCenter(), endPiece.GetCenter()), Vector3.Max(startPiece.GetCenter(), endPiece.GetCenter()));
		foreach (Piece item in Piece.s_allPieces.Where(delegate(Piece x)
		{
			Collider componentInChildren = x.GetComponentInChildren<Collider>();
			return (object)componentInChildren != null && bounds.Intersects(componentInChildren.bounds);
		}))
		{
			AddPiece(item);
		}
	}

	public bool Contains(Piece piece)
	{
		return Contains(piece?.GetZDOID());
	}

	public bool Contains(ZDOID? zdoid)
	{
		if (zdoid.HasValue)
		{
			return SelectedZDOIDs.Contains(zdoid.Value);
		}
		return false;
	}

	public bool Remove(ZDOID zdoid)
	{
		GameObject gameObject = BlueprintManager.GetGameObject(zdoid);
		if ((bool)gameObject && gameObject.TryGetComponent<Piece>(out var component))
		{
			return RemovePiece(component);
		}
		if (SelectedZDOIDs.Remove(zdoid))
		{
			return true;
		}
		return false;
	}

	public bool RemovePiece(Piece piece)
	{
		ZDOID? zDOID = piece.m_nview?.GetZDO()?.m_uid;
		if (zDOID.HasValue && SelectedZDOIDs.Remove(zDOID.Value))
		{
			Unhighlight(zDOID.Value, piece.gameObject);
			if (piece.name.StartsWith("piece_bpsnappoint", StringComparison.Ordinal))
			{
				SnapPoints--;
			}
			else if (piece.name.StartsWith("piece_bpcenterpoint", StringComparison.Ordinal))
			{
				CenterMarkers--;
			}
			else if (piece.name.StartsWith("piece_bpterrainmod", StringComparison.Ordinal))
			{
				TerrainMods--;
			}
			return true;
		}
		return false;
	}

	public void RemovePiecesInRadius(Vector3 worldPos, float radius, bool onlyPlanned = false)
	{
		Vector2 a = new Vector2(worldPos.x, worldPos.z);
		foreach (Piece s_allPiece in Piece.s_allPieces)
		{
			Vector3 position = s_allPiece.transform.position;
			if (Vector2.Distance(a, new Vector2(position.x, position.z)) <= radius && BlueprintManager.CanCapture(s_allPiece, onlyPlanned))
			{
				RemovePiece(s_allPiece);
			}
		}
	}

	public void Clear()
	{
		using (IEnumerator<ZDOID> enumerator = GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				ZDOID current = enumerator.Current;
				GameObject gameObject = BlueprintManager.GetGameObject(current);
				Unhighlight(current, gameObject);
			}
		}
		SnapPoints = 0;
		CenterMarkers = 0;
		TerrainMods = 0;
		SelectedZDOIDs.Clear();
	}

	public void AddGrowFromPiece(Piece piece)
	{
		PlanningModule.Instance.StartCoroutine(Start(piece));
		IEnumerator Start(Piece originalPiece)
		{
			yield return null;
			Queue<Piece> workingSet = new Queue<Piece>();
			workingSet.Enqueue(originalPiece);
			int n = 0;
			while (workingSet.Any())
			{
				Piece piece2 = workingSet.Dequeue();
				AddPiece(piece2);
				n++;
				foreach (Piece supportingPiece in GetSupportingPieces(piece2))
				{
					if (!Contains(supportingPiece) && !workingSet.Contains(supportingPiece))
					{
						workingSet.Enqueue(supportingPiece);
					}
				}
				if (n >= 50)
				{
					n = 0;
					yield return null;
				}
			}
		}
	}

	public void RemoveGrowFromPiece(Piece piece)
	{
		PlanningModule.Instance.StartCoroutine(RemoveGrowIterator(piece));
		IEnumerator<YieldInstruction> RemoveGrowIterator(Piece originalPiece)
		{
			yield return null;
			Queue<Piece> workingSet = new Queue<Piece>();
			workingSet.Enqueue(originalPiece);
			int n = 0;
			while (workingSet.Any())
			{
				Piece piece2 = workingSet.Dequeue();
				RemovePiece(piece2);
				n++;
				foreach (Piece supportingPiece in GetSupportingPieces(piece2))
				{
					if (Contains(supportingPiece) && !workingSet.Contains(supportingPiece))
					{
						workingSet.Enqueue(supportingPiece);
					}
				}
				if (n >= 50)
				{
					n = 0;
					yield return null;
				}
			}
		}
	}

	private HashSet<Piece> GetSupportingPieces(Piece piece)
	{
		HashSet<Piece> hashSet = new HashSet<Piece>();
		Vector3 vector = Vector3.one * Config.SelectionConnectedMarginConfig.Value;
		if (piece.TryGetComponent<WearNTear>(out var component))
		{
			if (component.m_bounds == null)
			{
				component.SetupColliders();
			}
			foreach (WearNTear.BoundData bound in component.m_bounds)
			{
				int num = Physics.OverlapBoxNonAlloc(bound.m_pos, bound.m_size + vector, WearNTear.s_tempColliders, bound.m_rot, GrowMask);
				for (int i = 0; i < num; i++)
				{
					Collider collider = WearNTear.s_tempColliders[i];
					if (!Enumerable.Contains(component.m_colliders, collider) && !(collider.attachedRigidbody != null) && !collider.isTrigger)
					{
						Piece componentInParent = collider.GetComponentInParent<Piece>();
						if (!(componentInParent == null))
						{
							hashSet.Add(componentInParent);
						}
					}
				}
			}
		}
		return hashSet;
	}

	public void StartHighlightSelection()
	{
		PlanningModule.Instance.StartCoroutine(Start());
		IEnumerator Start()
		{
			yield return null;
			if (UnhighlightCoroutine != null)
			{
				PlanningModule.Instance.StopCoroutine(UnhighlightCoroutine);
				UnhighlightCoroutine = null;
			}
			int n = 0;
			foreach (ZDOID item in new List<ZDOID>(this))
			{
				if (SelectedZDOIDs.Contains(item))
				{
					GameObject gameObject = BlueprintManager.GetGameObject(item);
					Highlight(item, gameObject);
					if (n++ >= 50)
					{
						n = 0;
						yield return null;
					}
				}
			}
		}
	}

	public void StopHighlightSelection()
	{
		if (UnhighlightCoroutine == null)
		{
			UnhighlightCoroutine = PlanningModule.Instance.StartCoroutine(Stop());
		}
		IEnumerator Stop()
		{
			yield return null;
			yield return null;
			int n = 0;
			foreach (ZDOID item in new List<ZDOID>(HighlightedZDOIDs))
			{
				GameObject gameObject = BlueprintManager.GetGameObject(item);
				Unhighlight(item, gameObject);
				if (n++ >= 50)
				{
					n = 0;
					yield return null;
				}
			}
			UnhighlightCoroutine = null;
		}
	}

	public void Highlight(ZDOID zdoid, GameObject selected)
	{
		if (!HighlightedZDOIDs.Contains(zdoid) && (bool)selected && selected.TryGetComponent<WearNTear>(out var component))
		{
			component.Highlight(Color.green);
			HighlightedZDOIDs.Add(zdoid);
		}
	}

	public void Unhighlight(ZDOID zdoid, GameObject gameObject)
	{
		if (HighlightedZDOIDs.Contains(zdoid))
		{
			if ((bool)gameObject && gameObject.TryGetComponent<WearNTear>(out var component))
			{
				component.ResetHighlight();
			}
			HighlightedZDOIDs.Remove(zdoid);
		}
	}

	public bool IsHighlighted(Piece piece)
	{
		return IsHighlighted(piece?.GetZDOID());
	}

	public bool IsHighlighted(ZDOID? zdoid)
	{
		if (zdoid.HasValue)
		{
			return HighlightedZDOIDs.Contains(zdoid.Value);
		}
		return false;
	}

	internal void OnPieceAwake(Piece piece)
	{
		ZDOID? zDOID = piece.GetZDOID();
		if (zDOID.HasValue)
		{
			bool flag = SelectedZDOIDs.Contains(zDOID.Value);
			if (flag && !IsHighlighted(piece))
			{
				Highlight(zDOID.Value, piece.gameObject);
			}
			if (flag)
			{
				AttachListener(piece);
			}
		}
	}

	private void AttachListener(Piece piece)
	{
		if (piece.TryGetComponent<WearNTear>(out var wearNTear))
		{
			WearNTear wearNTear2 = wearNTear;
			wearNTear2.m_onDestroyed = (Action)Delegate.Combine(wearNTear2.m_onDestroyed, (Action)delegate
			{
				OnWearNTearDestroyed(wearNTear);
			});
		}
	}

	internal void OnPieceUnload(Piece piece)
	{
		if (Contains(piece))
		{
			ZDOID uid = piece.m_nview.GetZDO().m_uid;
			HighlightedZDOIDs.Remove(uid);
		}
	}

	private void OnWearNTearDestroyed(WearNTear wearNTear)
	{
		ZDOID? zDOID = wearNTear.GetZDOID();
		if (!zDOID.HasValue)
		{
			return;
		}
		HighlightedZDOIDs.Remove(zDOID.Value);
		if (SelectedZDOIDs.Remove(zDOID.Value))
		{
			if (wearNTear.name.StartsWith("piece_bpsnappoint", StringComparison.Ordinal))
			{
				SnapPoints--;
			}
			else if (wearNTear.name.StartsWith("piece_bpcenterpoint", StringComparison.Ordinal))
			{
				CenterMarkers--;
			}
			else if (wearNTear.name.StartsWith("piece_bpterrainmod", StringComparison.Ordinal))
			{
				TerrainMods--;
			}
		}
	}

	public int GetPieceCount()
	{
		return this.Count() - SnapPoints - CenterMarkers - TerrainMods;
	}

	public override string ToString()
	{
		string empty = string.Empty;
		empty += Localization.instance.Localize("$piece_blueprint_select_desc", GetPieceCount().ToString());
		empty += Localization.instance.Localize("\n$piece_blueprint_select_snappoints_desc", SnapPoints.ToString());
		empty += Localization.instance.Localize("\n$piece_blueprint_select_center_desc", CenterMarkers.ToString());
		return empty + Localization.instance.Localize("\n$piece_blueprint_select_terrainmod_desc", TerrainMods.ToString());
	}
}
