using UnityEngine;

namespace AllInOne.SkillFeatures.Grid;

internal static class PlantGridState
{
	internal static GameObject PlacementGhost;

	internal static Plant Plant;

	internal static Piece Piece;

	internal static Vector3 BasePosition;

	internal static Quaternion BaseRotation;

	internal static Quaternion FixedRotation;

	internal static Vector3 RowDirection;

	internal static Vector3 ColumnDirection;

	internal static bool AltPlacement;

	internal static Quaternion? SavedBaseRotation;

	internal static Vector3 SavedRowDirection;

	internal static Vector3 SavedColumnDirection;

	private static bool _snapEngaged;

	private static string _dbgSig;

	internal static void SetReferences(GameObject rootGhost)
	{
		PlacementGhost = rootGhost;
		Plant = rootGhost.GetComponent<Plant>();
		Piece = rootGhost.GetComponent<Piece>();
	}

	internal static void Clear()
	{
		PlacementGhost = null;
		Plant = null;
		Piece = null;
	}

	internal static void Update()
	{
		if (!(PlacementGhost == null))
		{
			AltPlacement = ZInput.GetButton("AltPlace");
			BasePosition = PlacementGhost.transform.position;
			BaseRotation = PlacementGhost.transform.rotation;
			Vector3 eulerAngles = BaseRotation.eulerAngles;
			eulerAngles.y = Mathf.Round(eulerAngles.y / 90f) * 90f;
			FixedRotation = Quaternion.Euler(eulerAngles);
			PlantGhostController.RefreshNeighbours(BasePosition);
			UpdateDirectionsAndSnap();
			DebugTrace();
		}
	}

	private static void UpdateDirectionsAndSnap()
	{
		float spacing = PlantGrid.Spacing;
		string prefabName = Utils.GetPrefabName(PlacementGhost);
		_snapEngaged = false;
		RowDirection = BaseRotation * Vector3.forward;
		ColumnDirection = BaseRotation * Vector3.right;
		if (PerkConfig.FarmingMultiPlantSnapToExisting.Value && !AltPlacement && SnapSystem.FindSnapPoints(prefabName, spacing))
		{
			_snapEngaged = true;
			return;
		}
		if (OrientationRotatedAway())
		{
			ResetSavedOrientation();
		}
		if (PerkConfig.FarmingMultiPlantPersistOrientation.Value && !AltPlacement && SavedRowDirection != Vector3.zero)
		{
			RowDirection = SavedRowDirection * spacing;
			ColumnDirection = SavedColumnDirection * spacing;
		}
		else
		{
			RowDirection *= spacing;
			ColumnDirection *= spacing;
		}
	}

	internal static void SaveOrientation()
	{
		if (!(RowDirection.sqrMagnitude < 0.0001f) && !(ColumnDirection.sqrMagnitude < 0.0001f))
		{
			SavedRowDirection = RowDirection.normalized;
			SavedColumnDirection = ColumnDirection.normalized;
			SavedBaseRotation = BaseRotation;
		}
	}

	internal static bool OrientationRotatedAway()
	{
		if (SavedBaseRotation.HasValue)
		{
			return Quaternion.Angle(BaseRotation, SavedBaseRotation.Value) > 11f;
		}
		return false;
	}

	internal static void ResetSavedOrientation()
	{
		SavedBaseRotation = null;
		SavedRowDirection = Vector3.zero;
		SavedColumnDirection = Vector3.zero;
	}

	internal static float HeadingOf(Vector3 v)
	{
		v.y = 0f;
		if (!(v.sqrMagnitude < 1E-06f))
		{
			return Mathf.Atan2(v.x, v.z) * 57.29578f;
		}
		return 0f;
	}

	private static void DebugTrace()
	{
		if (Logger.DebugEnabled)
		{
			string arg = ((SavedRowDirection == Vector3.zero) ? "none" : $"{HeadingOf(SavedRowDirection):F0}");
			string text = $"snap={_snapEngaged} alt={AltPlacement} ghostYaw={BaseRotation.eulerAngles.y:F0} " + $"row={HeadingOf(RowDirection):F0} saved={arg} rotAway={OrientationRotatedAway()}";
			if (!(text == _dbgSig))
			{
				_dbgSig = text;
				Logger.LogDebug("[Multiplant/orient] " + text);
			}
		}
	}
}
