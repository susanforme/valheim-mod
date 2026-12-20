using System.Collections.Generic;
using AllInOne.Planting;
using UnityEngine;

namespace AllInOne.SkillFeatures.Grid;

internal static class PlantGhostController
{
	private struct Neighbour
	{
		internal Vector3 pos;

		internal float growRadius;

		internal float extent;
	}

	private struct PlantCell
	{
		internal Vector3 pos;

		internal float yaw;

		internal bool valid;
	}

	internal static readonly List<GameObject> ExtraGhosts = new List<GameObject>();

	internal static readonly List<bool> GhostValid = new List<bool>();

	private static readonly PlantPreview.Pool Preview = new();

	private static readonly int _ghostLayer = LayerMask.NameToLayer("ghost");

	private static string _lastPlantName = "";

	private static bool _preservePool;

	private static readonly Collider[] _spaceBuffer = new Collider[128];

	private static readonly List<Neighbour> _neighbours = new List<Neighbour>();

	private static readonly HashSet<Plant> _neighbourSeen = new HashSet<Plant>();

	private static readonly Collider[] _neighbourBuffer = new Collider[256];

	private static readonly Dictionary<Plant, float> _neighbourExtent = new Dictionary<Plant, float>();

	private static readonly List<PlantCell> _cells = new List<PlantCell>();

	private static readonly List<Vector2> _offsets = new List<Vector2>();

	private static float[] _cellYaw = new float[0];

	private static int MaxActiveGhosts => PlantGrid.MaxToPlantAtOnce() - 1;

	private static int TotalCells => 1 + MaxActiveGhosts;

	internal static int LayoutCells
	{
		get
		{
			if (!PlantGrid.MultiplantDisabled)
			{
				return TotalCells;
			}
			return 1;
		}
	}

	internal static int Columns => Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(LayoutCells)), 1, PerkConfig.FarmingMultiplantColumnCount.Value);

	internal static int Rows => Mathf.CeilToInt((float)LayoutCells / (float)Columns);

	internal static void GetCellOffsets(List<Vector2> into)
	{
		into.Clear();
		int columns = Columns;
		int layoutCells = LayoutCells;
		float num = (PerkConfig.FarmingMultiPlantCenterRows.Value ? ((float)(Rows - 1) / 2f) : 0f);
		float num2 = (PerkConfig.FarmingMultiPlantCenterColumns.Value ? ((float)(columns - 1) / 2f) : 0f);
		for (int i = 0; i < layoutCells; i++)
		{
			into.Add(new Vector2((float)(i / columns) - num, (float)(i % columns) - num2));
		}
	}

	internal static void Prepare(GameObject rootGhost)
	{
		_neighbourExtent.Clear();
		if (rootGhost == null)
		{
			DestroyPool();
			return;
		}
		DetectPlantChange(rootGhost);
		if (!ShouldPreservePool())
		{
			DestroyPool();
		}
	}

	internal static void BuildGrid(GameObject rootGhost)
	{
		Preview.Reset();
		GrowPoolIfNeeded(rootGhost);
		InitializeGhosts(rootGhost);
		DeactivateExcess();
		RandomizeCellYaw();
		PlantGrid.GridPlantingActive = true;
	}

	internal static void DestroyPool()
	{
		foreach (GameObject extraGhost in ExtraGhosts)
		{
			if (extraGhost != null)
			{
				Object.Destroy(extraGhost);
			}
		}
		ExtraGhosts.Clear();
		GhostValid.Clear();
		_cells.Clear();
		_neighbours.Clear();
		_neighbourSeen.Clear();
		System.Array.Clear(_spaceBuffer, 0, _spaceBuffer.Length);
		System.Array.Clear(_neighbourBuffer, 0, _neighbourBuffer.Length);
		_neighbourExtent.Clear();
		PlantGrid.GridPlantingActive = false;
		PlantGridState.ResetSavedOrientation();
	}

	internal static void Update(bool confirming)
	{
		UpdateVisibility();
		if (PlantGridState.PlacementGhost && PlantGridState.PlacementGhost.activeSelf)
		{
			BuildCells();
			AssignGhosts(confirming);
		}
	}

	private static void BuildCells()
	{
		_cells.Clear();
		GetCellOffsets(_offsets);
		EnsureYawCapacity(_offsets.Count);
		float num = PlantGrid.HeldRequiredDistance * PlantGrid.HeldRequiredDistance;
		for (int i = 0; i < _offsets.Count; i++)
		{
			Vector3 vector = PlantGridState.BasePosition + PlantGridState.RowDirection * _offsets[i].x + PlantGridState.ColumnDirection * _offsets[i].y;
			bool flag = AllInOne.Planting.PlantSurface.Preview(PlantGridState.Piece, ref vector,
				PlantGridState.PlacementGhost.transform.position) && IsValidPosition(vector);
			if (flag)
			{
				for (int j = 0; j < _cells.Count; j++)
				{
					if (!_cells[j].valid)
					{
						continue;
					}
					float num2 = FlatSqrDistance(_cells[j].pos, vector);
					if (num2 < num - 0.0001f)
					{
						flag = false;
						if (Logger.DebugEnabled)
						{
							Logger.LogDebug($"[Multiplant/grid] cell {i} rejected: {Mathf.Sqrt(num2):F2}m from cell {j}, " + $"needs {PlantGrid.HeldRequiredDistance:F2}m (spacing={PlantGrid.Spacing:F2})");
						}
						break;
					}
				}
			}
			_cells.Add(new PlantCell
			{
				pos = vector,
				yaw = _cellYaw[i],
				valid = flag
			});
		}
		int num3 = 0;
		float num4 = float.MaxValue;
		for (int k = 0; k < _cells.Count; k++)
		{
			if (_cells[k].valid)
			{
				float sqrMagnitude = (_cells[k].pos - PlantGridState.BasePosition).sqrMagnitude;
				if (sqrMagnitude < num4)
				{
					num4 = sqrMagnitude;
					num3 = k;
				}
			}
		}
		if (num3 != 0)
		{
			PlantCell value = _cells[0];
			_cells[0] = _cells[num3];
			_cells[num3] = value;
		}
	}

	private static void AssignGhosts(bool confirming)
	{
		GhostValid.Clear();
		var player = Player.m_localPlayer;
		int affordable = GhostGrid.AffordableCount(player, player.GetSelectedPiece(), _cells.Count, confirming);
		Preview.Begin();
		int spent = 0;
		for (int i = 0; i < _cells.Count; i++)
		{
			PlantCell plantCell = _cells[i];
			GhostValid.Add(plantCell.valid);
			GameObject ghost = GetGhost(i);
			if (!(ghost == null))
			{
				ghost.transform.position = plantCell.pos;
				ghost.transform.rotation = Quaternion.Euler(0f, plantCell.yaw, 0f) * PlantGridState.BaseRotation;
				Status status = PlantPreview.WithBudget(plantCell.valid ? Status.Healthy : Status.Invalid,
					affordable, ref spent);
				Preview.Paint(i, ghost, status, _cells.Count > 1);
			}
		}
		// A projected cell cannot turn a denied native surface into a legal one.
		if (_cells.Count > 0 && !_cells[0].valid && Player.m_localPlayer &&
			Player.m_localPlayer.GetPlacementStatus() == Player.PlacementStatus.Valid)
			Player.m_localPlayer.m_placementStatus = Player.PlacementStatus.Invalid;
	}

	private static void EnsureYawCapacity(int count)
	{
		if (_cellYaw.Length < count)
		{
			float[] array = new float[count];
			_cellYaw.CopyTo(array, 0);
			bool value = PerkConfig.FarmingMultiPlantRandomRotation.Value;
			for (int i = _cellYaw.Length; i < count; i++)
			{
				array[i] = (value ? Random.Range(0f, 360f) : 0f);
			}
			_cellYaw = array;
		}
	}

	private static void RandomizeCellYaw()
	{
		EnsureYawCapacity(TotalCells);
		bool value = PerkConfig.FarmingMultiPlantRandomRotation.Value;
		for (int i = 0; i < _cellYaw.Length; i++)
		{
			_cellYaw[i] = (value ? Random.Range(0f, 360f) : 0f);
		}
	}

	private static void GrowPoolIfNeeded(GameObject rootGhost)
	{
		string name = rootGhost.name;
		while (ExtraGhosts.Count < MaxActiveGhosts)
		{
			GameObject gameObject = PlantPreview.Clone(rootGhost);
			gameObject.name = name;
			Transform[] componentsInChildren = gameObject.GetComponentsInChildren<Transform>();
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].gameObject.layer = _ghostLayer;
			}
			ExtraGhosts.Add(gameObject);
		}
	}

	private static void InitializeGhosts(GameObject rootGhost)
	{
		GhostValid.Clear();
		GhostValid.Add(item: true);
		Transform transform = rootGhost.transform;
		for (int i = 0; i < MaxActiveGhosts && i < ExtraGhosts.Count; i++)
		{
			GameObject gameObject = ExtraGhosts[i];
			gameObject.SetActive(value: true);
			gameObject.transform.position = transform.position;
			gameObject.transform.localScale = transform.localScale;
			GhostValid.Add(item: true);
		}
	}

	private static void DeactivateExcess()
	{
		for (int i = MaxActiveGhosts; i < ExtraGhosts.Count; i++)
		{
			ExtraGhosts[i].SetActive(value: false);
		}
	}

	private static void UpdateVisibility()
	{
		bool flag = PlantGridState.PlacementGhost != null && PlantGridState.PlacementGhost.activeSelf && !PlantGrid.MultiplantDisabled;
		for (int i = 0; i < ExtraGhosts.Count; i++)
		{
			bool flag2 = flag && i < MaxActiveGhosts;
			if (ExtraGhosts[i].activeSelf != flag2)
			{
				ExtraGhosts[i].SetActive(flag2);
				if (flag2) Preview.Reset();
			}
		}
	}

	private static GameObject GetGhost(int index)
	{
		if (index == 0)
		{
			return PlantGridState.PlacementGhost;
		}
		int num = index - 1;
		if (num >= ExtraGhosts.Count)
		{
			return null;
		}
		return ExtraGhosts[num];
	}

	internal static void RefreshNeighbours(Vector3 centre)
	{
		_neighbours.Clear();
		_neighbourSeen.Clear();
		if (PlantGridState.Plant == null)
		{
			return;
		}
		float num = Mathf.Max(PlantGrid.Spacing, 0.1f);
		float num2 = 0.5f * Mathf.Sqrt(Rows * Rows + Columns * Columns);
		float num3 = ((LayoutCells == 1) ? 3f : 1f);
		float num4 = Mathf.Max(PlantDefinitions.MaxGrowRadius + PlantGrid.HeldExtent, PlantGridState.Plant.m_growRadius + PlantDefinitions.MaxExtent);
		float radius = num * (num2 + num3) + num4;
		int num5 = Physics.OverlapSphereNonAlloc(centre, radius, _neighbourBuffer, PlantDefinitions.plantSpaceMask);
		for (int i = 0; i < num5; i++)
		{
			Collider collider = _neighbourBuffer[i];
			if (collider == null || collider.gameObject.layer == PlantDefinitions.GhostLayer)
			{
				continue;
			}
			Plant componentInParent = collider.GetComponentInParent<Plant>();
			if (!(componentInParent == null) && _neighbourSeen.Add(componentInParent))
			{
				if (!_neighbourExtent.TryGetValue(componentInParent, out var value))
				{
					value = PlantDefinitions.ExtentOf(Utils.GetPrefabName(componentInParent.gameObject));
					_neighbourExtent[componentInParent] = value;
				}
				_neighbours.Add(new Neighbour
				{
					pos = componentInParent.transform.position,
					growRadius = componentInParent.m_growRadius,
					extent = value
				});
			}
		}
	}

	private static bool CrowdsNeighbour(Vector3 pos, Plant held)
	{
		for (int i = 0; i < _neighbours.Count; i++)
		{
			Neighbour neighbour = _neighbours[i];
			float num = PlantDefinitions.RequiredDistance(held.m_growRadius, PlantGrid.HeldExtent, neighbour.growRadius, neighbour.extent);
			if (FlatSqrDistance(neighbour.pos, pos) < num * num)
			{
				return true;
			}
		}
		return false;
	}

	private static float FlatSqrDistance(Vector3 a, Vector3 b)
	{
		float num = a.x - b.x;
		float num2 = a.z - b.z;
		return num * num + num2 * num2;
	}

	internal static bool IsValidPosition(Vector3 pos)
	{
		Heightmap heightmap = Heightmap.FindHeightmap(pos);
		if (heightmap == null || PlantGridState.Plant == null)
		{
			return false;
		}
		Plant plant = PlantGridState.Plant;
		if (plant.m_needCultivatedGround && !heightmap.IsCultivated(pos))
		{
			return false;
		}
		if (Physics.OverlapSphereNonAlloc(pos, plant.m_growRadius, _spaceBuffer, PlantDefinitions.plantSpaceMask) > 0)
		{
			return false;
		}
		if (CrowdsNeighbour(pos, plant))
		{
			return false;
		}
		if (HasVineSpace(pos, plant))
		{
			return HasAttachPiece(pos, plant);
		}
		return false;
	}

	private static bool HasVineSpace(Vector3 pos, Plant held)
	{
		if (held.m_growRadiusVines <= 0f)
		{
			return true;
		}
		int num = Physics.OverlapSphereNonAlloc(pos, held.m_growRadiusVines, _spaceBuffer, PlantDefinitions.plantSpaceMask);
		for (int i = 0; i < num; i++)
		{
			Collider collider = _spaceBuffer[i];
			if (!(collider == null) && collider.gameObject.layer != PlantDefinitions.GhostLayer && collider.GetComponentInParent<Vine>() != null)
			{
				return false;
			}
		}
		return true;
	}

	private static bool HasAttachPiece(Vector3 pos, Plant held)
	{
		if (held.m_attachDistance <= 0f)
		{
			return true;
		}
		Vector3 pos2;
		Quaternion rot;
		Vector3 normal;
		return held.GetClosestAttachPosRot(pos, out pos2, out rot, out normal);
	}

	private static void DetectPlantChange(GameObject rootGhost)
	{
		string name = rootGhost.name;
		if (name == _lastPlantName)
		{
			_preservePool = true;
			return;
		}
		_lastPlantName = name;
		_preservePool = false;
	}

	private static bool ShouldPreservePool()
	{
		if (!_preservePool || !PlantGrid.GridPlantingActive)
		{
			return false;
		}
		_preservePool = false;
		return true;
	}
}
