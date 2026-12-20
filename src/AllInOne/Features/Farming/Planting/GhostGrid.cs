// Adapted from PlantEasily 2.3.1, Copyright © Advize 2022. See Modules.md.
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Planting;

internal sealed class GhostCache : MonoBehaviour
{
	internal Piece piece;

	internal Plant plant;

	public void Init()
	{
		piece = GetComponent<Piece>();
		plant = GetComponent<Plant>();
	}
}
internal static class GhostStatus
{
	private static readonly Dictionary<Heightmap.Biome, Status> TemperatureBiomeStatus = new Dictionary<Heightmap.Biome, Status>
	{
		{
			Heightmap.Biome.AshLands,
			Status.TooHot
		},
		{
			Heightmap.Biome.DeepNorth,
			Status.TooCold
		},
		{
			Heightmap.Biome.Mountain,
			Status.TooCold
		}
	};

	internal static Status EvaluateStatus(GameObject ghost)
	{
		Piece piece;
		Plant plant;
		if (ghost == PlacementState.PlacementGhost)
		{
			piece = PlacementState.Piece;
			plant = PlacementState.Plant;
		}
		else
		{
			GhostCache component = ghost.GetComponent<GhostCache>();
			piece = component.piece;
			plant = component.plant;
		}
		Vector3 position = ghost.transform.position;
		Heightmap heightmap = Heightmap.FindHeightmap(position);
		if (heightmap == null || !PlacementController.Allowed(position))
		{
			return Status.Invalid;
		}
		if ((piece.m_cultivatedGroundOnly || plant && plant.m_needCultivatedGround) && !heightmap.IsCultivated(position))
		{
			return Status.NotCultivated;
		}
		Heightmap.Biome biome = plant ? CropRules.Biome(plant.m_biome) : piece.m_onlyInBiome;
		Heightmap.Biome biome2 = heightmap.GetBiome(position);
		if (biome != Heightmap.Biome.None && (biome2 & biome) == 0)
		{
			return Status.WrongBiome;
		}
		if ((bool)plant)
		{
			if (!ModUtils.HasGrowSpace(plant, position))
			{
				return Status.NoSpace;
			}
			if (plant.HaveRoof())
			{
				return Status.NoSun;
			}
			if (plant.m_attachDistance > 0f && !plant.GetClosestAttachPosRot(out plant.m_attachPos, out plant.m_attachRot, out plant.m_attachNormal))
			{
				return Status.NoAttachPiece;
			}
			if (TemperatureBiomeStatus.TryGetValue(biome2, out var value) && value switch
			{
				Status.TooHot => plant.m_tolerateHeat ? 1 : 0,
				Status.TooCold => plant.m_tolerateCold ? 1 : 0,
				_ => 1,
			} == 0 && !ShieldGenerator.IsInsideShield(position))
			{
				return value;
			}
		}
		else if (ModContext.config.PreventOverlappingPlacements && ModUtils.PositionHasCollisions(position))
		{
			return Status.NoSpace;
		}
		return Status.Healthy;
	}
}

internal static class GhostGrid
{
	internal static readonly List<GameObject> ExtraGhosts = new List<GameObject>();

	internal static readonly List<GameObject> ValidExtraGhosts = new List<GameObject>();

	internal static readonly List<Status> GhostPlacementStatus = new List<Status>();

	internal static GameObject DirectionRenderer;

	internal static List<LineRenderer> LineRenderers = new List<LineRenderer>();

	private static readonly int ghostLayer = LayerMask.NameToLayer("ghost");

	// Keep the site result even while a cell is waiting for more seeds.
	private static readonly List<Status> SiteStatus = new();
	private static readonly PlantPreview.Pool Preview = new();
	private static int nextCell = 1;
	private static int visibleGhosts;
	internal static int Affordable { get; private set; }
	private static string _lastPieceName;


	internal static int MaxActiveGhosts => Mathf.Min(ModContext.config.Rows * ModContext.config.Columns - 1, ModContext.config.MaxConcurrentPlacements - 1);

	private static int TotalCells => 1 + MaxActiveGhosts;

	internal static bool Rebuilding => GhostPlacementStatus.Count != TotalCells || ExtraGhosts.Count < MaxActiveGhosts;

	private static int ActualRows => (TotalCells + ModContext.config.Columns - 1) / ModContext.config.Columns;

	private static int ActualColumns => Mathf.Min(ModContext.config.Columns, TotalCells);

	internal static void Reset()
	{
		CraftFromContainers.ResetPlantPreview();
		DestroyExtraGhosts();
		GhostPlacementStatus.Clear();
		SiteStatus.Clear();
		ValidExtraGhosts.Clear();
		PlacementState.PlacementGhost = null;
		PlacementState.LastSelectedPlantName = null;
		PlacementState.Piece = null;
		PlacementState.Plant = null;
		SnapSystem.Reset();
		LineRenderers.Clear();
		if (DirectionRenderer) UnityEngine.Object.Destroy(DirectionRenderer);
		DirectionRenderer = null;
		_lastPieceName = null;
	}

	internal static void ResizeGrid()
	{
		GhostPlacementStatus.Clear();
	}

	internal static void BuildGrid(GameObject rootGhost)
	{
		nextCell = 1;
		Preview.Reset();
		Affordable = TotalCells;
		GrowPoolIfNeeded(rootGhost);
		GhostPlacementStatus.Clear();
		SiteStatus.Clear();
		InitializeGhosts(rootGhost);
	}

	internal static void PrepareGhostPool(GameObject currentPlacementGhost)
	{
		if (DirectionRenderer) DirectionRenderer.SetActive(false);
		PlacementState.PlacementGhost = null;
		PlacementState.Piece = null;
		PlacementState.Plant = null;
		var next = currentPlacementGhost ? currentPlacementGhost.name : null;
		if (!ModContext.config.ModActive || next == null || next != _lastPieceName)
		{
			DestroyExtraGhosts();
			SnapSystem.Reset();
		}
		_lastPieceName = next;
	}

	private static void GrowPoolIfNeeded(GameObject rootGhost)
	{
		int i = ExtraGhosts.Count;
		string name = rootGhost.name;
		for (; i < MaxActiveGhosts && i < ModContext.config.MaxConcurrentPlacements - 1; i++)
		{
			GameObject gameObject = PlantPreview.Clone(rootGhost);
			gameObject.AddComponent<GhostCache>().Init();
			gameObject.name = name;
			Transform[] componentsInChildren = gameObject.GetComponentsInChildren<Transform>();
			for (int j = 0; j < componentsInChildren.Length; j++)
			{
				componentsInChildren[j].gameObject.layer = ghostLayer;
			}
			ExtraGhosts.Add(gameObject);
		}
	}

	private static void InitializeGhosts(GameObject rootGhost)
	{
		PlacementState.SetReferences(rootGhost);
		visibleGhosts = MaxActiveGhosts;
		SiteStatus.Add(Status.Invalid);
		GhostPlacementStatus.Add(Status.Invalid);
		for (int i = 0; i < ExtraGhosts.Count; i++)
		{
			GameObject preview = ExtraGhosts[i];
			preview.SetActive(i < visibleGhosts);
			if (i >= visibleGhosts) continue;
			preview.transform.position = rootGhost.transform.position;
			preview.transform.localScale = rootGhost.transform.localScale;
			SiteStatus.Add(Status.Invalid);
			GhostPlacementStatus.Add(Status.Invalid);
		}
	}

	private static void DestroyExtraGhosts()
	{
		foreach (GameObject extraGhost in ExtraGhosts)
		{
			UnityEngine.Object.Destroy(extraGhost);
		}
		ExtraGhosts.Clear();
		visibleGhosts = 0;
	}

	internal static void Update(Player player, bool confirming)
	{
		UpdateVisibility();
		if (ModContext.config.ShowGridDirections && DirectionRenderer)
		{
			ShowGridDirections();
		}
		if (!PlacementState.PlacementGhost || !PlacementState.PlacementGhost.activeSelf) return;
		int total = TotalCells;
		int previous = Affordable;
		Affordable = AffordableCount(player, player.GetSelectedPiece(), total, confirming);
		int count = confirming ? MaxActiveGhosts : Mathf.Min(ModContext.config.GhostUpdateBatchSize, MaxActiveGhosts);
		// The click must evaluate every cell at the final snapped pose, before
		// vanilla creates the first plant. Only idle preview work may span frames.
		if (confirming || nextCell > MaxActiveGhosts) nextCell = 1;
		bool changed = UpdateGhost(0, player.GetPlacementStatus() != Player.PlacementStatus.Valid);
		int end = Mathf.Min(nextCell + count, total);
		while (nextCell < end) changed |= UpdateGhost(nextCell++, false);

		// A changed site or seed count can affect later cells outside the
		// physics batch. Otherwise only vanilla's root needs repainting.
		if (!Preview.Begin() && !changed && previous == Affordable)
		{
			Preview.Paint(0, PlacementState.PlacementGhost, GhostPlacementStatus[0], total > 1);
			return;
		}
		int spent = 0;
		for (int i = 0; i < total; ++i)
		{
			Status status = PlantPreview.WithBudget(SiteStatus[i], Affordable, ref spent);
			GhostPlacementStatus[i] = status;
			Preview.Paint(i, i == 0 ? PlacementState.PlacementGhost : ExtraGhosts[i - 1], status, total > 1);
		}
	}

	// Use the live prefab that vanilla checks, not the copy on the preview object.
	internal static int AffordableCount(Player player, Piece piece, int total, bool confirming = false)
	{
		if (!piece) return 0;
		if (player.m_noPlacementCost || ZoneSystem.instance.GetGlobalKey(piece.FreeBuildKey())) return total;
		if (piece.m_resources.Length == 0) return total;

		return confirming ? CraftFromContainers.PlantingLimit(player, piece.m_resources, total) :
			CraftFromContainers.PreviewPlantingLimit(player, piece.m_resources, total);
	}

	private static void UpdateVisibility()
	{
		// During a batch placement the controller hides individual cells,
		// then rebuilds the pool before returning control to this preview.
		int count = PlacementState.PlacementGhost && PlacementState.PlacementGhost.activeSelf ? MaxActiveGhosts : 0;
		if (count == visibleGhosts) return;
		if (count > visibleGhosts) Preview.Reset();
		for (int i = Mathf.Min(count, visibleGhosts); i < Mathf.Max(count, visibleGhosts); i++)
			ExtraGhosts[i].SetActive(i < count);
		visibleGhosts = count;
	}

	private static void ShowGridDirections()
	{
		DirectionRenderer.SetActive(PlacementState.PlacementGhost.activeSelf);
		Vector3 vector = PlacementState.BasePosition + Vector3.up * 0.5f;
		LineRenderers[0].SetPosition(0, vector);
		LineRenderers[0].SetPosition(1, vector + PlacementState.RowDirection * (ActualRows - 1));
		LineRenderers[1].SetPosition(0, vector);
		LineRenderers[1].SetPosition(1, vector + PlacementState.ColumnDirection * (ActualColumns - 1));
		LineRenderers[2].gameObject.SetActive(ModContext.config.ShowSnapDirection);
		LineRenderers[2].SetPosition(0, vector);
		LineRenderers[2].SetPosition(1, vector + PlacementState.SnapDirection * PlacementState.RowDirection.magnitude);
	}

	private static bool UpdateGhost(int index, bool blocked)
	{
		int row = index / ModContext.config.Columns;
		int column = index % ModContext.config.Columns;
		var ghost = index == 0 ? PlacementState.PlacementGhost : ExtraGhosts[index - 1];
		Vector3 position = PlacementState.BasePosition + PlacementState.RowDirection * row + PlacementState.ColumnDirection * column;
		if (index == 0 ? !PlantSurface.Preview(PlacementState.Piece, ref position, ghost.transform.position)
			: !PlantSurface.Project(PlacementState.Piece, ref position)) blocked = true;
		ghost.transform.position = position;
		ghost.transform.rotation = PlacementState.BaseRotation;
		var status = blocked ? Status.Invalid : GhostStatus.EvaluateStatus(ghost);
		if (SiteStatus[index] == status) return false;
		SiteStatus[index] = status;
		return true;
	}
}
