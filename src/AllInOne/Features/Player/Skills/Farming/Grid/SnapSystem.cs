using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.SkillFeatures.Grid;

internal static class SnapSystem
{
	private const int MaxPrimaries = 16;

	private const int FreeCellSearch = 2;

	private static readonly List<Transform> _nearbyPlants = new List<Transform>();

	private static readonly HashSet<Transform> _scanSeen = new HashSet<Transform>();

	private static readonly Collider[] _scanBuffer = new Collider[512];

	private static readonly List<Vector2> _snapOffsets = new List<Vector2>();

	private static int ScanMask => PlantDefinitions.plantSpaceMask;

	internal static bool FindSnapPoints(string plantName, float pieceSpacing)
	{
		if (PerkConfig.FarmingSnapStyle?.Value == "Legacy")
		{
			return TryFreeSnap(plantName, pieceSpacing);
		}
		return TryGridSnap(plantName, pieceSpacing);
	}

	private static bool TryFreeSnap(string plantName, float pieceSpacing)
	{
		if (ScanForPlants(PlantGridState.BasePosition, PerkConfig.PlantingSnapDistance.Value, plantName) == 0)
		{
			return false;
		}
		Transform transform = SortByDistance(_nearbyPlants, PlantGridState.BasePosition);
		ComputeFreeDirections(transform.position, pieceSpacing);
		List<SnapPoint> list = new List<SnapPoint>();
		if (!GenerateCandidates(list, transform.position))
		{
			return false;
		}
		CommitSnap(FindNearestEuclidean(list));
		return true;
	}

	private static void ComputeFreeDirections(Vector3 target, float pieceSpacing)
	{
		Vector3 vector = Flatten(PlantGridState.BasePosition - target);
		if (vector.sqrMagnitude < 0.001f)
		{
			vector = Vector3.forward;
		}
		else
		{
			vector.Normalize();
			if (!PlantGridState.AltPlacement)
			{
				float num = Vector3.SignedAngle(Vector3.forward, vector, Vector3.up);
				vector = Quaternion.Euler(0f, Mathf.Round(num / 90f) * 90f, 0f) * Vector3.forward;
			}
		}
		PlantGridState.RowDirection = PlantGridState.FixedRotation * vector * pieceSpacing;
		PlantGridState.ColumnDirection = Vector3.Cross(Vector3.up, PlantGridState.RowDirection);
	}

	private static bool TryGridSnap(string plantName, float heldSpacing)
	{
		if (heldSpacing <= 0.001f)
		{
			return false;
		}
		Vector3 basePosition = PlantGridState.BasePosition;
		if (ScanForPlants(basePosition, ScanRadius(heldSpacing), plantName) == 0)
		{
			return false;
		}
		Vector3 vector = Flatten(PlantGridState.RowDirection);
		if (vector.sqrMagnitude < 1E-06f)
		{
			vector = Vector3.forward;
		}
		vector.Normalize();
		Vector3 vector2 = Vector3.Cross(Vector3.up, vector);
		Transform transform = _nearbyPlants[0];
		Vector3 position = transform.position;
		Plant componentInChildren = transform.GetComponentInChildren<Plant>();
		float num = SpacingForAnchor(transform, heldSpacing);
		float num2 = heldSpacing;
		if (componentInChildren != null && PlantGridState.Plant != null)
		{
			num2 = Mathf.Max(num2, PlantDefinitions.RequiredDistance(PlantGridState.Plant.m_growRadius, PlantGrid.HeldExtent, componentInChildren.m_growRadius, PlantDefinitions.ExtentOf(Utils.GetPrefabName(componentInChildren.gameObject))) + 0.05f);
		}
		if (num < num2 - 0.001f)
		{
			return false;
		}
		float num3 = num;
		PlantGridState.RowDirection = vector * num3;
		PlantGridState.ColumnDirection = vector2 * num3;
		PlantGhostController.GetCellOffsets(_snapOffsets);
		if (_snapOffsets.Count == 0)
		{
			return false;
		}
		Vector2 vector3 = _snapOffsets[0];
		Vector3 vector4 = (vector * vector3.x + vector2 * vector3.y) * num3;
		Vector3 lhs = Flatten(basePosition + vector4 - position);
		int nc = Mathf.RoundToInt(Vector3.Dot(lhs, vector) / num3);
		int mc = Mathf.RoundToInt(Vector3.Dot(lhs, vector2) / num3);
		if (_snapOffsets.Count == 1)
		{
			FindFreeCell(position, vector, vector2, num3, vector4, basePosition, ref nc, ref mc);
		}
		Vector3 pos = position + (vector * nc + vector2 * mc) * num3 - vector4;
		pos.y = basePosition.y;
		CommitSnap(new SnapPoint(pos, PlantGridState.RowDirection, PlantGridState.ColumnDirection, position));
		return true;
	}

	private static void FindFreeCell(Vector3 anchorPos, Vector3 axisRow, Vector3 axisCol, float step, Vector3 refToBase, Vector3 cursor, ref int nc, ref int mc)
	{
		if (TryCell(nc, mc, out _))
		{
			return;
		}
		int num = nc;
		int num2 = mc;
		float num3 = float.MaxValue;
		bool flag = false;
		for (int i = -2; i <= 2; i++)
		{
			for (int j = -2; j <= 2; j++)
			{
				if (i == 0 && j == 0)
				{
					continue;
				}
				if (TryCell(nc + i, mc + j, out var vector))
				{
					float num4 = FlatSqrDistance(vector, cursor);
					if (num4 < num3)
					{
						num3 = num4;
						num = nc + i;
						num2 = mc + j;
						flag = true;
					}
				}
			}
		}
		if (flag)
		{
			nc = num;
			mc = num2;
		}
		bool TryCell(int n, int m, out Vector3 point)
		{
			point = anchorPos + (axisRow * n + axisCol * m) * step - refToBase;
			point.y = cursor.y;
			return AllInOne.Planting.PlantSurface.Project(PlantGridState.Piece, ref point) &&
				PlantGhostController.IsValidPosition(point);
		}
	}

	private static float ScanRadius(float spacing)
	{
		float num = (float)Mathf.Max(PlantGhostController.Rows, PlantGhostController.Columns) * 0.5f;
		float num2 = ((PlantGhostController.LayoutCells == 1) ? 2f : 1f);
		return spacing * (num + num2) + Mathf.Max(0f, PerkConfig.PlantingSnapDistance.Value);
	}

	private static float SpacingForAnchor(Transform anchorRoot, float fallback)
	{
		Plant componentInChildren = anchorRoot.GetComponentInChildren<Plant>();
		if (componentInChildren == null)
		{
			return fallback;
		}
		float num = PlantDefinitions.SpacingFor(componentInChildren.m_growRadius, PlantDefinitions.ExtentOf(Utils.GetPrefabName(componentInChildren.gameObject)));
		if (!(num <= 0.001f))
		{
			return num;
		}
		return fallback;
	}

	private static bool GenerateCandidates(List<SnapPoint> snapPoints, Vector3 fromPos)
	{
		Vector3 rowDirection = PlantGridState.RowDirection;
		Vector3 columnDirection = PlantGridState.ColumnDirection;
		Vector3[] obj = new Vector3[4]
		{
			fromPos + rowDirection,
			fromPos - rowDirection,
			fromPos + columnDirection,
			fromPos - columnDirection
		};
		float magnitude = rowDirection.magnitude;
		bool flag = false;
		List<(Vector3, bool)> list = new List<(Vector3, bool)>();
		Vector3[] array = obj;
		foreach (Vector3 vector in array)
		{
			if (PlantGhostController.IsValidPosition(vector))
			{
				Vector3 lhs = vector - fromPos;
				bool flag2 = Mathf.Abs(Vector3.Dot(lhs, rowDirection.normalized)) < magnitude * 0.25f || Mathf.Abs(Vector3.Dot(lhs, columnDirection.normalized)) < magnitude * 0.25f;
				list.Add((vector, flag2));
				if (flag2)
				{
					flag = true;
				}
			}
		}
		if (list.Count == 0)
		{
			return false;
		}
		bool flag3 = PerkConfig.FarmingSnapPreferCardinal?.Value ?? true;
		foreach (var (pos, flag4) in list)
		{
			if (!flag3 || !flag || flag4)
			{
				snapPoints.Add(new SnapPoint(pos, rowDirection, columnDirection, fromPos));
			}
		}
		return snapPoints.Count > 0;
	}

	private static void CommitSnap(SnapPoint snap)
	{
		// Keep the native hit on the root until the grid projects its final coordinates.
		PlantGridState.BasePosition = new Vector3(snap.pos.x, PlantGridState.BasePosition.y, snap.pos.z);
	}

	private static SnapPoint FindNearestEuclidean(List<SnapPoint> snaps)
	{
		SnapPoint snapPoint = snaps[0];
		float num = DistanceXZ(snapPoint.pos, PlantGridState.BasePosition);
		for (int i = 1; i < snaps.Count; i++)
		{
			float num2 = DistanceXZ(snaps[i].pos, PlantGridState.BasePosition);
			if (num2 < num)
			{
				num = num2;
				snapPoint = snaps[i];
			}
		}
		return snapPoint;
	}

	private static Vector3 Flatten(Vector3 v)
	{
		v.y = 0f;
		return v;
	}

	private static float DistanceXZ(Vector3 a, Vector3 b)
	{
		float num = a.x - b.x;
		float num2 = a.z - b.z;
		return Mathf.Sqrt(num * num + num2 * num2);
	}

	private static float FlatSqrDistance(Vector3 a, Vector3 b)
	{
		float num = a.x - b.x;
		float num2 = a.z - b.z;
		return num * num + num2 * num2;
	}

	private static int ScanForPlants(Vector3 origin, float radius, string plantName)
	{
		_nearbyPlants.Clear();
		_scanSeen.Clear();
		int num = Physics.OverlapSphereNonAlloc(origin, radius, _scanBuffer, ScanMask);
		for (int i = 0; i < num; i++)
		{
			Collider collider = _scanBuffer[i];
			if (!(collider == null) && collider.gameObject.layer != PlantDefinitions.GhostLayer && !(collider.GetComponent<Plant>() == null) && (PerkConfig.EnableSnappingToOtherPlants.Value || !(Utils.GetPrefabName(collider.gameObject) != plantName)))
			{
				Transform root = collider.transform.root;
				if (!(DistanceXZ(root.position, origin) > radius) && _scanSeen.Add(root))
				{
					_nearbyPlants.Add(root);
				}
			}
		}
		_nearbyPlants.Sort(delegate(Transform a, Transform b)
		{
			int num2 = FlatSqrDistance(a.position, origin).CompareTo(FlatSqrDistance(b.position, origin));
			if (num2 != 0)
			{
				return num2;
			}
			num2 = a.position.x.CompareTo(b.position.x);
			return (num2 == 0) ? a.position.z.CompareTo(b.position.z) : num2;
		});
		return _nearbyPlants.Count;
	}

	private static Transform SortByDistance(List<Transform> list, Vector3 origin)
	{
		Transform result = list[0];
		float num = float.MaxValue;
		foreach (Transform item in list)
		{
			float num2 = DistanceXZ(item.position, origin);
			if (num2 < num)
			{
				result = item;
				num = num2;
			}
		}
		return result;
	}
}
