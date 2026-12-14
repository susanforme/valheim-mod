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

	internal static Status EvaluateStatus(GameObject ghost, Status baseStatus = Status.Healthy)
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
		if ((plant?.m_needCultivatedGround ?? piece.m_cultivatedGroundOnly) && !heightmap.IsCultivated(position))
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
		return baseStatus;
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

	private static int _ghostUpdateIndex;
	private static string _lastPieceName;


	internal static int MaxActiveGhosts => Mathf.Min(ModContext.config.Rows * ModContext.config.Columns - 1, ModContext.config.MaxConcurrentPlacements - 1);

	private static int TotalCells => 1 + MaxActiveGhosts;

	internal static bool Rebuilding => GhostPlacementStatus.Count != TotalCells || ExtraGhosts.Count < MaxActiveGhosts;

	private static int ActualRows => (TotalCells + ModContext.config.Columns - 1) / ModContext.config.Columns;

	private static int ActualColumns => Mathf.Min(ModContext.config.Columns, TotalCells);

	internal static void Reset()
	{
		DestroyExtraGhosts();
		GhostPlacementStatus.Clear();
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
		GrowPoolIfNeeded(rootGhost);
		GhostPlacementStatus.Clear();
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
			bool disabled = ZNetView.m_forceDisableInit;
			GameObject gameObject;
			try
			{
				ZNetView.m_forceDisableInit = true;
				gameObject = UnityEngine.Object.Instantiate(rootGhost);
				gameObject.AddComponent<GhostCache>().Init();
			}
			finally { ZNetView.m_forceDisableInit = disabled; }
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
		GhostPlacementStatus.Add(Status.Healthy);
		for (int i = 0; i < ExtraGhosts.Count; i++)
		{
			GameObject preview = ExtraGhosts[i];
			preview.SetActive(i < MaxActiveGhosts);
			if (i >= MaxActiveGhosts) continue;
			preview.transform.position = rootGhost.transform.position;
			preview.transform.localScale = rootGhost.transform.localScale;
			GhostPlacementStatus.Add(Status.Healthy);
		}
	}

	private static void DestroyExtraGhosts()
	{
		foreach (GameObject extraGhost in ExtraGhosts)
		{
			UnityEngine.Object.Destroy(extraGhost);
		}
		ExtraGhosts.Clear();
	}

	internal static void Update(Player player)
	{
		UpdateVisibility();
		if (ModContext.config.ShowGridDirections && DirectionRenderer)
		{
			ShowGridDirections();
		}
		if (!PlacementState.PlacementGhost || !PlacementState.PlacementGhost.activeSelf) return;
		int affordable = AffordableCount(player);
		UpdateGhost(0, affordable);
		int count = Mathf.Min(ModContext.config.GhostUpdateBatchSize, MaxActiveGhosts);
		for (int i = 0; i < count; i++)
		{
			_ghostUpdateIndex = 1 + _ghostUpdateIndex % MaxActiveGhosts;
			UpdateGhost(_ghostUpdateIndex, affordable);
		}
	}

	// A click may precede the final preview batch. Evaluate the actual positions before committing.
	internal static void RefreshAll(Player player)
	{
		int affordable = AffordableCount(player);
		for (int i = 0; i <= MaxActiveGhosts; i++) UpdateGhost(i, affordable);
	}

	// A requirement check may scan every nearby chest. Find the affordable count in logarithmic
	// checks and reuse it for this preview batch, then validate each actual placement separately.
	private static int AffordableCount(Player player)
	{
		Piece piece = PlacementState.Piece;
		if (player.m_noPlacementCost || ZoneSystem.instance.GetGlobalKey(piece.FreeBuildKey())) return TotalCells;
		if (!player.HaveRequirements(piece, Player.RequirementMode.CanBuild)) return 0;
		if (TotalCells == 1 || piece.m_resources.Length == 0) return TotalCells;

		var original = piece.m_resources;
		var scaled = new Piece.Requirement[original.Length];
		for (int i = 0; i < scaled.Length; ++i)
			scaled[i] = new Piece.Requirement { m_resItem = original[i].m_resItem };
		try
		{
			piece.m_resources = scaled;
			int low = 1, high = TotalCells;
			while (low < high)
			{
				int count = low + (high - low + 1) / 2;
				for (int i = 0; i < scaled.Length; ++i)
					scaled[i].m_amount = (int)System.Math.Min(int.MaxValue, (long)original[i].m_amount * count);
				if (player.HaveRequirements(piece, Player.RequirementMode.CanBuild)) low = count;
				else high = count - 1;
			}
			return low;
		}
		finally { piece.m_resources = original; }
	}

	private static void UpdateVisibility()
	{
		bool flag = (bool)PlacementState.PlacementGhost && PlacementState.PlacementGhost.activeSelf;
		for (int i = 0; i < ExtraGhosts.Count; i++)
		{
			bool flag2 = flag && i < MaxActiveGhosts;
			if (ExtraGhosts[i].activeSelf != flag2)
			{
				ExtraGhosts[i].SetActive(flag2);
			}
		}
	}

	private static void ShowGridDirections()
	{
		DirectionRenderer.SetActive(PlacementState.PlacementGhost.activeSelf);
		Vector3 vector = PlacementState.BasePosition + Vector3.up * 0.5f;
		LineRenderers[0].SetPositions(new Vector3[2]
		{
			vector,
			vector + PlacementState.RowDirection * (ActualRows - 1)
		});
		LineRenderers[1].SetPositions(new Vector3[2]
		{
			vector,
			vector + PlacementState.ColumnDirection * (ActualColumns - 1)
		});
		LineRenderers[2].gameObject.SetActive(ModContext.config.ShowSnapDirection);
		LineRenderers[2].SetPositions(new Vector3[2]
		{
			vector,
			vector + PlacementState.SnapDirection * PlacementState.RowDirection.magnitude
		});
	}

	private static void UpdateGhost(int index, int affordable)
	{
		int row = index / ModContext.config.Columns;
		int column = index % ModContext.config.Columns;
		var ghost = index == 0 ? PlacementState.PlacementGhost : ExtraGhosts[index - 1];
		Vector3 position = PlacementState.BasePosition + PlacementState.RowDirection * row + PlacementState.ColumnDirection * column;
		if (Heightmap.GetHeight(position, out float height)) position.y = height;
		ghost.transform.position = position;
		ghost.transform.rotation = PlacementState.BaseRotation;
		Status status = GhostStatus.EvaluateStatus(ghost, index < affordable ? Status.Healthy : Status.LackResources);
		ghost.GetComponent<Piece>().SetInvalidPlacementHeightlight(status != Status.Healthy);
		GhostPlacementStatus[index] = status;
		// Never overwrite Player.m_placementStatus. The game's ward and zone checks still apply.
		if (index == 0 && status == Status.Healthy && ModContext.config.HighlightRootPlacementGhost && TotalCells > 1)
		{
			MaterialMan.instance.SetValue(ghost, ShaderProps._Color, ModContext.config.RootGhostHighlightColor);
			MaterialMan.instance.SetValue(ghost, ShaderProps._EmissionColor, ModContext.config.RootGhostHighlightColor * 0.7f);
		}
	}
}
