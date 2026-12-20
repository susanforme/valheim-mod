// Adapted from PlantEasily 2.3.1, Copyright © Advize 2022. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AllInOne.Planting;

internal static class CollisionScanner
{
	internal static readonly int CollisionMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "piece_nonsolid", "item");

	private static readonly Collider[] _primary = new Collider[50];

	private static readonly Collider[] _secondary = new Collider[50];

	private const int MaxRawColliders = 50;

	internal static IEnumerable<Transform> Scan(Vector3 origin, float spacingRadius)
	{
		int count = Physics.OverlapSphereNonAlloc(origin, spacingRadius, _primary, CollisionMask);
		for (int i = 0; i < count; i++)
		{
			yield return _primary[i].transform.root;
		}
	}

	internal static IEnumerable<Transform> ScanNeighbours(Transform primary, float expectedSpacing)
	{
		float num = Mathf.Max(expectedSpacing * 0.01f, 0.005f);
		float num2 = expectedSpacing - num;
		float num3 = expectedSpacing + num;
		float minSquared = num2 * num2;
		float maxSquared = num3 * num3;
		int neighbours = Physics.OverlapSphereNonAlloc(primary.position, num3, _secondary, CollisionMask);
		Vector3 origin = primary.position;
		for (int i = 0; i < neighbours; i++)
		{
			Transform root = _secondary[i].transform.root;
			if (!(root == primary))
			{
				float sqrMagnitude = (root.position - origin).sqrMagnitude;
				if (sqrMagnitude >= minSquared && sqrMagnitude <= maxSquared)
				{
					yield return root;
				}
			}
		}
	}
}

internal static class PlacementState
{
	internal static Vector3 BasePosition;

	internal static Vector3 RowDirection;

	internal static Vector3 ColumnDirection;

	internal static Quaternion BaseRotation;

	internal static Quaternion FixedRotation;

	internal static bool AltPlacement;

	internal static GameObject PlacementGhost;

	internal static Piece Piece;

	internal static Plant Plant;

	internal static string LastSelectedPlantName;

	internal static Vector3 SnapDirection;

	internal static Vector3 SavedRowDirection;

	internal static Vector3 SavedColumnDirection;

	internal static Quaternion? SavedBaseRotation;

	internal static void SetReferences(GameObject rootGhost)
	{
		PlacementGhost = rootGhost;
		Plant = rootGhost.GetComponent<Plant>();
		Piece = rootGhost.GetComponent<Piece>();
		if (!Plant)
		{
			return;
		}
		string selected = Utils.GetPrefabName(rootGhost);
		if (ReplantDB.Registry.ContainsKey(selected)) LastSelectedPlantName = selected;
	}

	internal static void Update(Vector3 playerPosition)
	{
		UpdateAltPlacementMode();
		UpdateBaseTransform();
		UpdateFixedRotation();
		UpdateGridDirectionsAndSnapping(playerPosition);
	}

	private static void UpdateAltPlacementMode()
	{
		if (ModContext.config.ForceAltPlacement)
		{
			AltPlacement = true;
			return;
		}
		if (ZInput.IsNonClassicFunctionality() && ZInput.IsGamepadActive())
		{
			AltPlacement = Player.m_localPlayer.m_altPlace;
			return;
		}
		bool button = ZInput.GetButton("AltPlace");
		bool flag = ZInput.GetButton("JoyAltPlace") && !ZInput.GetButton("JoyRotate");
		AltPlacement = button || flag;
	}

	private static void UpdateBaseTransform()
	{
		BasePosition = PlacementGhost.transform.position;
		BaseRotation = PlacementGhost.transform.rotation;
	}

	private static void UpdateFixedRotation()
	{
		FixedRotation = BaseRotation;
		Vector3 eulerAngles = FixedRotation.eulerAngles;
		eulerAngles.y = Mathf.Round(eulerAngles.y / 90f) * 90f;
		FixedRotation.eulerAngles = eulerAngles;
	}

	private static void UpdateGridDirectionsAndSnapping(Vector3 playerPosition)
	{
		float pieceSpacing = ModUtils.GetPieceSpacing(PlacementGhost);
		ResetGridDirections();
		if (ModContext.config.SnapActive)
		{
			if (SnapSystem.FindSnapPoints(pieceSpacing))
			{
				return;
			}
			ResetGridDirections();
		}
		RowDirection = BaseRotation * RowDirection * pieceSpacing;
		ColumnDirection = BaseRotation * ColumnDirection * pieceSpacing;
		void ResetGridDirections()
		{
			RowDirection = (ModContext.config.GloballyAlignGridDirections ? Vector3.forward : Utils.DirectionXZ(BasePosition - playerPosition));
			ColumnDirection = Vector3.Cross(Vector3.up, RowDirection);
		}
	}
}

internal class SnapPoint
{
	public Vector3 pos;

	public Vector3 rowDir;

	public Vector3 colDir;

	public Vector3 origin;

	public bool isCardinal;

	internal SnapPoint()
	{
	}

	internal SnapPoint(Vector3 pos, Vector3 row, Vector3 col, Vector3 origin)
	{
		this.pos = pos;
		rowDir = row;
		colDir = col;
		this.origin = origin;
	}
}
internal static class SnapPointGenerator
{
	private const int MaxRotations = 16;

	private static readonly Vector3[] _positionBuffer;

	private static readonly SnapPoint[] _snapBuffer;

	static SnapPointGenerator()
	{
		_positionBuffer = new Vector3[16];
		_snapBuffer = new SnapPoint[16];
		for (int i = 0; i < 16; i++)
		{
			_snapBuffer[i] = new SnapPoint();
		}
	}

	internal static bool Generate(List<SnapPoint> snapPoints, Vector3 snapFromPos, bool gridDetected)
	{
		int candidateCount = BuildCandidatePositions(snapFromPos, gridDetected);
		return ValidateCandidates(snapPoints, candidateCount, snapFromPos);
	}

	private static int BuildCandidatePositions(Vector3 snapFromPos, bool gridDetected)
	{
		Vector3 rowDirection = PlacementState.RowDirection;
		Vector3 columnDirection = PlacementState.ColumnDirection;
		int result = 0;
		if (gridDetected)
		{
			_positionBuffer[result++] = snapFromPos + rowDirection;
			_positionBuffer[result++] = snapFromPos - rowDirection;
			_positionBuffer[result++] = snapFromPos + columnDirection;
			_positionBuffer[result++] = snapFromPos - columnDirection;
			_positionBuffer[result++] = snapFromPos + rowDirection - columnDirection;
			_positionBuffer[result++] = snapFromPos + rowDirection + columnDirection;
			_positionBuffer[result++] = snapFromPos - rowDirection - columnDirection;
			_positionBuffer[result++] = snapFromPos - rowDirection + columnDirection;
		}
		else if (PlacementState.AltPlacement)
		{
			_positionBuffer[result++] = snapFromPos + rowDirection;
			_positionBuffer[result++] = snapFromPos - rowDirection;
			_positionBuffer[result++] = snapFromPos + columnDirection;
			_positionBuffer[result++] = snapFromPos - columnDirection;
		}
		else
		{
			float num = 22.5f * ((float)Math.PI / 180f);
			for (int i = 0; i < 16; i++)
			{
				float f = num * (float)i;
				float num2 = Mathf.Sin(f);
				float num3 = Mathf.Cos(f);
				Vector3 vector = new Vector3(rowDirection.x * num3 + rowDirection.z * num2, rowDirection.y, rowDirection.z * num3 - rowDirection.x * num2);
				_positionBuffer[result++] = snapFromPos + vector;
			}
		}
		return result;
	}

	private static bool ValidateCandidates(List<SnapPoint> snapPoints, int candidateCount, Vector3 snapFromPos)
	{
		Vector3 rowDirection = PlacementState.RowDirection;
		Vector3 columnDirection = PlacementState.ColumnDirection;
		int num = 0;
		bool flag = false;
		for (int i = 0; i < candidateCount; i++)
		{
			Vector3 vector = _positionBuffer[i];
			if (!ModUtils.PositionHasCollisions(vector) && (!(PlacementState.Plant != null) || ModUtils.HasGrowSpace(PlacementState.Plant, vector)))
			{
				Vector3 lhs = vector - snapFromPos;
				float magnitude = rowDirection.magnitude;
				float num2 = Mathf.Abs(Vector3.Dot(lhs, rowDirection.normalized));
				float num3 = Mathf.Abs(Vector3.Dot(lhs, columnDirection.normalized));
				float num4 = magnitude * 0.25f;
				bool flag2 = (num2 < num4 && num3 >= num4) || (num3 < num4 && num2 >= num4);
				InitSnapPoint(num++, vector, rowDirection, columnDirection, snapFromPos, flag2);
				if (flag2)
				{
					flag = true;
				}
			}
		}
		if (num == 0)
		{
			return false;
		}
		for (int j = 0; j < num; j++)
		{
			SnapPoint snapPoint = _snapBuffer[j];
			if (!ModContext.config.PreferCardinalSnapping || !flag || snapPoint.isCardinal)
			{
				snapPoints.Add(snapPoint);
			}
		}
		return snapPoints.Count > 0;
	}

	private static SnapPoint InitSnapPoint(int index, Vector3 pos, Vector3 row, Vector3 col, Vector3 origin, bool isCardinal)
	{
		SnapPoint obj = _snapBuffer[index];
		obj.pos = pos;
		obj.rowDir = row;
		obj.colDir = col;
		obj.origin = origin;
		obj.isCardinal = isCardinal;
		return obj;
	}
}
internal static class SnapSystem
{
	private const int MaxValidCollisions = 8;

	private static SnapPoint _lastSnap;

	private static bool _hasLastSnap;

	private static Quaternion _lastGhostRotation;

	internal static bool FindSnapPoints(float pieceSpacing)
	{
		if (TryGridSnaps(pieceSpacing, out var snapPoints))
		{
			ApplyGridSnap(snapPoints);
			return true;
		}
		if (TryFreeSnaps(pieceSpacing, out var snapPoints2))
		{
			ApplyFreeSnap(snapPoints2);
			return true;
		}
		PlacementState.SnapDirection = Vector3.zero;
		return false;
	}

	private static void ApplyGridSnap(List<SnapPoint> availableSnapPoints)
	{
		ApplyRotationHysteresis();
		(SnapPoint snap, float distance) tuple = FindNearestManhattan(availableSnapPoints);
		SnapPoint item = tuple.snap;
		float item2 = tuple.distance;
		item = ApplyPositionHysteresis(item, item2);
		CommitSnap(item);
		ApplyGridOrientation(item);
	}

	private static void ApplyFreeSnap(List<SnapPoint> availableSnapPoints)
	{
		SnapPoint snap = FindNearestEuclidean(availableSnapPoints);
		CommitSnap(snap);
		ApplyFreeOrientation(snap);
	}

	private static bool TryGridSnaps(float pieceSpacing, out List<SnapPoint> snapPoints)
	{
		snapPoints = new List<SnapPoint>();
		float num = Mathf.Max(pieceSpacing * 0.01f, 0.005f);
		float spacingRadius = pieceSpacing + num;
		List<(Transform, float, List<Transform>)> list = new List<(Transform, float, List<Transform>)>();
		foreach (Transform item3 in ValidPrimaryCollisions(PlacementState.BasePosition, spacingRadius))
		{
			float sqrMagnitude = (item3.position - PlacementState.BasePosition).sqrMagnitude;
			float pieceSpacing2 = ModUtils.GetPieceSpacing(item3.gameObject);
			List<Transform> list2 = new List<Transform>(8);
			foreach (Transform item4 in CollisionScanner.ScanNeighbours(item3, pieceSpacing2))
			{
				if (ModUtils.IsPlantOrPickable(item4.gameObject))
				{
					list2.Add(item4);
				}
			}
			list.Add((item3, sqrMagnitude, list2));
		}
		list.Sort(delegate((Transform transform, float distance, List<Transform> neighbours) a, (Transform transform, float distance, List<Transform> neighbours) b)
		{
			int num3 = a.distance.CompareTo(b.distance);
			return (num3 != 0) ? num3 : a.neighbours.Count.CompareTo(b.neighbours.Count);
		});
		foreach (var item5 in list)
		{
			Transform item = item5.Item1;
			List<Transform> item2 = item5.Item3;
			Transform transform = item;
			int num2 = 0;
			foreach (Transform item6 in item2)
			{
				if (++num2 > 8)
				{
					break;
				}
				if (TryDetectGrid(transform.position, item6.position, pieceSpacing) && SnapPointGenerator.Generate(snapPoints, transform.position, gridDetected: true))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool TryDetectGrid(Vector3 primary, Vector3 neighbour, float pieceSpacing)
	{
		Vector3 vector = Utils.DirectionXZ(neighbour - primary);
		if (vector.sqrMagnitude < 1E-06f)
		{
			return false;
		}
		vector = PlacementState.FixedRotation * vector;
		PlacementState.RowDirection = vector * pieceSpacing;
		PlacementState.ColumnDirection = Vector3.Cross(Vector3.up, vector).normalized * pieceSpacing;
		return true;
	}

	private static bool TryFreeSnaps(float pieceSpacing, out List<SnapPoint> snapPoints)
	{
		snapPoints = new List<SnapPoint>();
		float num = Mathf.Max(pieceSpacing * 0.01f, 0.005f);
		float spacingRadius = pieceSpacing + num;
		foreach (Transform item in ValidPrimaryCollisions(PlacementState.BasePosition, spacingRadius))
		{
			ComputeFreeDirections(item.position, pieceSpacing);
			if (SnapPointGenerator.Generate(snapPoints, item.position, gridDetected: false))
			{
				return true;
			}
		}
		return false;
	}

	private static void ComputeFreeDirections(Vector3 target, float pieceSpacing)
	{
		Vector3 vector = Utils.DirectionXZ(PlacementState.BasePosition - target);
		PlacementState.RowDirection = PlacementState.FixedRotation * vector * pieceSpacing;
		if (!PlacementState.AltPlacement)
		{
			float y = Mathf.Round(Vector3.SignedAngle(Vector3.forward, vector, Vector3.up) / 22.5f) * 22.5f;
			PlacementState.RowDirection = PlacementState.FixedRotation * Quaternion.Euler(0f, y, 0f) * Vector3.forward * pieceSpacing;
		}
		PlacementState.ColumnDirection = Vector3.Cross(Vector3.up, PlacementState.RowDirection);
	}

	private static IEnumerable<Transform> ValidPrimaryCollisions(Vector3 origin, float spacingRadius)
	{
		int count = 0;
		foreach (Transform item in CollisionScanner.Scan(origin, spacingRadius))
		{
			if (ModUtils.IsPlantOrPickable(item.gameObject))
			{
				int num = count + 1;
				count = num;
				if (num > 8)
				{
					yield break;
				}
				yield return item;
			}
		}
	}

	private static (SnapPoint snap, float distance) FindNearestManhattan(List<SnapPoint> snapPoints)
	{
		SnapPoint snapPoint = snapPoints[0];
		float num = ManhattanDistance(snapPoint.pos, PlacementState.BasePosition, snapPoint.rowDir, snapPoint.colDir);
		for (int i = 1; i < snapPoints.Count; i++)
		{
			SnapPoint snapPoint2 = snapPoints[i];
			float num2 = ManhattanDistance(snapPoint2.pos, PlacementState.BasePosition, snapPoint2.rowDir, snapPoint2.colDir);
			if (num2 < num)
			{
				snapPoint = snapPoint2;
				num = num2;
			}
		}
		return (snap: snapPoint, distance: num);
	}

	private static SnapPoint FindNearestEuclidean(List<SnapPoint> snapPoints)
	{
		SnapPoint snapPoint = snapPoints[0];
		float num = (snapPoint.pos - PlacementState.BasePosition).sqrMagnitude;
		for (int i = 1; i < snapPoints.Count; i++)
		{
			SnapPoint snapPoint2 = snapPoints[i];
			float sqrMagnitude = (snapPoint2.pos - PlacementState.BasePosition).sqrMagnitude;
			if (sqrMagnitude < num)
			{
				snapPoint = snapPoint2;
				num = sqrMagnitude;
			}
		}
		return snapPoint;
	}

	private static float ManhattanDistance(Vector3 snapPos, Vector3 basePos, Vector3 rowDir, Vector3 colDir)
	{
		Vector3 lhs = snapPos - basePos;
		float num = Mathf.Abs(Vector3.Dot(lhs, rowDir));
		float num2 = Mathf.Abs(Vector3.Dot(lhs, colDir));
		return num + num2;
	}

	private static void CommitSnap(SnapPoint snap)
	{
		_lastSnap = snap;
		_hasLastSnap = true;
		_lastGhostRotation = PlacementState.PlacementGhost.transform.rotation;
		Quaternion valueOrDefault = PlacementState.SavedBaseRotation.GetValueOrDefault();
		if (!PlacementState.SavedBaseRotation.HasValue)
		{
			valueOrDefault = _lastGhostRotation;
			PlacementState.SavedBaseRotation = valueOrDefault;
		}
		// Keep the native hit on the root until the grid projects its final coordinates.
		PlacementState.BasePosition = new Vector3(snap.pos.x, PlacementState.BasePosition.y, snap.pos.z);
		PlacementState.SnapDirection = (snap.origin - snap.pos).normalized;
	}

	private static void ApplyRotationHysteresis()
	{
		if (_hasLastSnap && Quaternion.Angle(PlacementState.FixedRotation, _lastGhostRotation) > 1f)
		{
			_hasLastSnap = false;
		}
		Quaternion? savedBaseRotation = PlacementState.SavedBaseRotation;
		if (savedBaseRotation.HasValue)
		{
			Quaternion valueOrDefault = savedBaseRotation.GetValueOrDefault();
			if (Quaternion.Angle(valueOrDefault, _lastGhostRotation) > 1f)
			{
				ResetSavedOrientation();
			}
		}
	}

	private static SnapPoint ApplyPositionHysteresis(SnapPoint nearestSnap, float nearestGridDistance)
	{
		if (_hasLastSnap && _lastSnap.origin == nearestSnap.origin)
		{
			float num = ManhattanDistance(_lastSnap.pos, PlacementState.BasePosition, _lastSnap.rowDir, _lastSnap.colDir);
			if (nearestGridDistance > num - 0.0025000002f)
			{
				return _lastSnap;
			}
		}
		return nearestSnap;
	}

	private static void ApplyGridOrientation(SnapPoint snap)
	{
		if (ModContext.config.GridSnappingStyle != GridSnappingStyle.Intelligent)
		{
			return;
		}
		Vector3 vector = snap.rowDir;
		Vector3 vector2 = snap.colDir;
		if (ModContext.config.Rows > 1)
		{
			vector = ChooseDirection(snap.pos, vector);
		}
		if (ModContext.config.Columns > 1)
		{
			vector2 = ChooseDirection(snap.pos, vector2);
		}
		PlacementState.RowDirection = vector;
		PlacementState.ColumnDirection = vector2;
		if (!(PlacementState.SavedRowDirection != Vector3.zero))
		{
			PlacementState.SavedRowDirection = PlacementState.RowDirection.normalized;
			PlacementState.SavedColumnDirection = PlacementState.ColumnDirection.normalized;
		}
		else
		{
			Vector3 normalized = PlacementState.RowDirection.normalized;
			float num = Mathf.Abs(Vector3.Dot(PlacementState.SavedRowDirection, normalized));
			float num2 = 0.05f;
			if (!(num > 1f - num2) && !(num < num2))
			{
				ResetSavedOrientation();
				PlacementState.SavedRowDirection = normalized;
				PlacementState.SavedColumnDirection = PlacementState.ColumnDirection.normalized;
			}
			else
			{
				float magnitude = PlacementState.RowDirection.magnitude;
				PlacementState.RowDirection = ChooseDirection(snap.pos, PlacementState.SavedRowDirection * magnitude);
				PlacementState.ColumnDirection = ChooseDirection(snap.pos, PlacementState.SavedColumnDirection * magnitude);
			}
		}
		if (!snap.isCardinal && ModUtils.PositionHasCollisions(snap.pos + PlacementState.RowDirection + PlacementState.ColumnDirection))
		{
			PlacementState.ColumnDirection = -PlacementState.ColumnDirection;
		}
	}

	private static void ApplyFreeOrientation(SnapPoint snap)
	{
		PlacementState.RowDirection = ChooseDirection(snap.pos, PlacementState.RowDirection);
		PlacementState.ColumnDirection = ChooseDirection(snap.pos, PlacementState.ColumnDirection);
	}

	private static Vector3 ChooseDirection(Vector3 origin, Vector3 direction)
	{
		if (!ModUtils.PositionHasCollisions(origin + direction))
		{
			return direction;
		}
		if (!ModUtils.PositionHasCollisions(origin - direction))
		{
			return -direction;
		}
		return direction;
	}

	internal static void Reset()
	{
		_hasLastSnap = false;
		_lastSnap = null;
		ResetSavedOrientation();
	}

	private static void ResetSavedOrientation()
	{
		PlacementState.SavedBaseRotation = null;
		PlacementState.SavedRowDirection = Vector3.zero;
		PlacementState.SavedColumnDirection = Vector3.zero;
	}
}
