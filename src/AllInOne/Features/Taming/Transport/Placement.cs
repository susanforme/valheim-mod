// Adapted from OdinPlus TeleportCreatures 0.4.0. See Modules.md.
using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace TeleportCreatures;

internal enum CreatureArrivalAction
{
	Skip,
	MoveInstance,
	MoveOwnedRecord
}

internal static class CreatureArrivalDecision
{
	public static CreatureArrivalAction Select(bool instanceAvailable, bool recordAvailable, bool recordIsOwnedLocally)
	{
		if (instanceAvailable)
		{
			return CreatureArrivalAction.MoveInstance;
		}
		if (recordAvailable && recordIsOwnedLocally)
		{
			return CreatureArrivalAction.MoveOwnedRecord;
		}
		return CreatureArrivalAction.Skip;
	}

	public static bool ShouldPersistNetworkRecord(CreatureArrivalAction action)
	{
		if ((uint)(action - 1) <= 1u)
		{
			return true;
		}
		return false;
	}
}

internal readonly struct CreatureClearanceShape(float radius, float halfSegment, float uniformScale = 1f)
{
	private const float UniformScaleTolerance = 0.001f;

	public float Radius { get; } = radius;

	public float HalfSegment { get; } = halfSegment;

	public float UniformScale { get; } = uniformScale;

	public float Height => Radius * 2f + HalfSegment * 2f;

	public static bool TryCreate(float localRadius, float localHeight, float scaleX, float scaleY, float scaleZ, out CreatureClearanceShape shape)
	{
		shape = default(CreatureClearanceShape);
		if (!IsFinite(localRadius) || !IsFinite(localHeight) || !IsFinite(scaleX) || !IsFinite(scaleY) || !IsFinite(scaleZ) || localRadius <= 0f || localHeight <= 0f || scaleX <= 0f || scaleY <= 0f || scaleZ <= 0f)
		{
			return false;
		}
		float num = Math.Max(scaleX, Math.Max(scaleY, scaleZ));
		float num2 = Math.Min(scaleX, Math.Min(scaleY, scaleZ));
		if (num - num2 > num * 0.001f)
		{
			return false;
		}
		float num3 = localRadius * num;
		float num4 = Math.Max(0f, localHeight * 0.5f - localRadius) * num;
		if (!IsFinite(num3) || !IsFinite(num4))
		{
			return false;
		}
		shape = new CreatureClearanceShape(num3, num4, num);
		return true;
	}

	public float RootYForFloor(float floorHeight, float groundClearance, float endpointAOffsetY, float endpointBOffsetY)
	{
		return floorHeight + groundClearance - (Math.Min(endpointAOffsetY, endpointBOffsetY) - Radius);
	}

	private static bool IsFinite(float value)
	{
		if (!float.IsNaN(value))
		{
			return !float.IsInfinity(value);
		}
		return false;
	}
}

public static class CreatureEligibility
{
	public static bool IsAllowed(CreatureConfig config, string prefabName, bool isTamed)
	{
		if (!isTamed || string.IsNullOrWhiteSpace(prefabName))
		{
			return false;
		}
		if (config.Allies.Deny.Any((string pattern) => CreatureMatcher.IsMatch(pattern, prefabName)))
		{
			return false;
		}
		return config.Allies.Allow.Any((string pattern) => CreatureMatcher.IsMatch(pattern, prefabName));
	}
}

internal static class CreaturePlacementPolicy
{
	public const float FixedHeightDifference = 3f;

	public static bool IsNaturalGround(float terrainHeight, float solidHeight, float tolerance)
	{
		return Math.Abs(terrainHeight - solidHeight) <= tolerance;
	}

	public static bool CanUseConstructedFloor(bool isBasement, bool clearanceIsOpen)
	{
		return !isBasement || clearanceIsOpen;
	}

	public static bool UsesNativePlayerLevel(bool isBasement)
	{
		return isBasement;
	}

	public static float SelectLandingHeight(bool hasInteriorFloor, float interiorFloorHeight, float solidHeight)
	{
		if (!hasInteriorFloor)
		{
			return solidHeight;
		}
		return interiorFloorHeight;
	}

	public static bool IsOnPlayerLevel(float playerHeight, float floorHeight, float maximumDifference)
	{
		return Math.Abs(playerHeight - floorHeight) <= maximumDifference;
	}

	public static int FindNearestSurface(float playerHeight, float[] surfaceHeights, int count)
	{
		int result = -1;
		float num = float.MaxValue;
		for (int i = 0; i < count && i < surfaceHeights.Length; i++)
		{
			float num2 = Math.Abs(surfaceHeights[i] - playerHeight);
			if (num2 < num)
			{
				num = num2;
				result = i;
			}
		}
		return result;
	}

	public static bool CanUseDungeonFallbackHeight(float playerHeight, float solidHeight, float maximumDifference)
	{
		return IsOnPlayerLevel(playerHeight, solidHeight, maximumDifference);
	}

	public static int GetCandidateSlot(int animalIndex, int attempt, int positionsPerRing)
	{
		return animalIndex % positionsPerRing + attempt;
	}

	public static float GetForwardSearchAngle(int slot, int positionsPerRing, float halfAngleDegrees)
	{
		int num = slot % positionsPerRing;
		if (num == 0)
		{
			return 0f;
		}
		int num2 = (num + 1) / 2;
		int num3 = (positionsPerRing - 1) / 2;
		return ((num % 2 == 0) ? 1f : (-1f)) * halfAngleDegrees * (float)num2 / (float)num3;
	}

	public static bool IsClearanceFree(int collisionCount, int bufferCapacity)
	{
		if (collisionCount == 0)
		{
			return collisionCount < bufferCapacity;
		}
		return false;
	}

	public static int FilterClearanceLayerMask(int defaultMask, int excludedLayerMask)
	{
		return defaultMask & ~excludedLayerMask;
	}
}

internal enum CreaturePlacementFailure
{
	SearchRadius,
	TerrainUnavailable,
	DungeonFloorLevel,
	NaturalGround,
	BasementLevel,
	DungeonFallbackLevel,
	SlopeTooSteep,
	BlockedClearance,
	WaterPolicy,
	Spacing,
	HeightDifference
}

internal struct CreaturePlacementProbe
{
	private int _radius;

	private int _terrainUnavailable;

	private int _dungeonFloorLevel;

	private int _naturalGround;

	private int _basementLevel;

	private int _dungeonFallbackLevel;

	private int _slope;

	private int _clearance;

	private int _waterPolicy;

	private int _spacing;

	private int _heightDifference;

	private bool _hasFailure;

	private CreaturePlacementFailure _firstFailure;

	private float _candidateX;

	private float _candidateY;

	private float _candidateZ;

	private bool _hasFloorHeight;

	private float _floorHeight;

	private bool _hasClearanceCandidate;

	private float _clearanceCandidateX;

	private float _clearanceCandidateY;

	private float _clearanceCandidateZ;

	private float _clearanceFloorHeight;

	private float _clearanceCapsuleRadius;

	private float _clearanceCapsuleHeight;

	private float _blockerCandidateX;

	private float _blockerCandidateY;

	private float _blockerCandidateZ;

	private float _blockerFloorHeight;

	public object? FirstClearanceBlocker { get; private set; }

	public void RecordFailure(CreaturePlacementFailure failure, float candidateX, float candidateY, float candidateZ, float? floorHeight = null)
	{
		switch (failure)
		{
		case CreaturePlacementFailure.SearchRadius:
			_radius++;
			break;
		case CreaturePlacementFailure.TerrainUnavailable:
			_terrainUnavailable++;
			break;
		case CreaturePlacementFailure.DungeonFloorLevel:
			_dungeonFloorLevel++;
			break;
		case CreaturePlacementFailure.NaturalGround:
			_naturalGround++;
			break;
		case CreaturePlacementFailure.BasementLevel:
			_basementLevel++;
			break;
		case CreaturePlacementFailure.DungeonFallbackLevel:
			_dungeonFallbackLevel++;
			break;
		case CreaturePlacementFailure.SlopeTooSteep:
			_slope++;
			break;
		case CreaturePlacementFailure.BlockedClearance:
			_clearance++;
			break;
		case CreaturePlacementFailure.WaterPolicy:
			_waterPolicy++;
			break;
		case CreaturePlacementFailure.Spacing:
			_spacing++;
			break;
		case CreaturePlacementFailure.HeightDifference:
			_heightDifference++;
			break;
		}
		if (!_hasFailure)
		{
			_hasFailure = true;
			_firstFailure = failure;
			_candidateX = candidateX;
			_candidateY = candidateY;
			_candidateZ = candidateZ;
			if (floorHeight.HasValue)
			{
				_hasFloorHeight = true;
				_floorHeight = floorHeight.Value;
			}
		}
	}

	public void RecordClearanceFailure(float candidateX, float candidateY, float candidateZ, float floorHeight, float capsuleRadius, float capsuleHeight, object? blocker)
	{
		RecordFailure(CreaturePlacementFailure.BlockedClearance, candidateX, candidateY, candidateZ, floorHeight);
		if (!_hasClearanceCandidate)
		{
			_hasClearanceCandidate = true;
			_clearanceCandidateX = candidateX;
			_clearanceCandidateY = candidateY;
			_clearanceCandidateZ = candidateZ;
			_clearanceFloorHeight = floorHeight;
			_clearanceCapsuleRadius = capsuleRadius;
			_clearanceCapsuleHeight = capsuleHeight;
		}
		if (blocker != null && FirstClearanceBlocker == null)
		{
			FirstClearanceBlocker = blocker;
			_blockerCandidateX = candidateX;
			_blockerCandidateY = candidateY;
			_blockerCandidateZ = candidateZ;
			_blockerFloorHeight = floorHeight;
		}
	}

	public string FormatSummary()
	{
		StringBuilder stringBuilder = new StringBuilder("placement candidates rejected:");
		AppendCount(stringBuilder, "radius", _radius);
		AppendCount(stringBuilder, "terrainUnavailable", _terrainUnavailable);
		AppendCount(stringBuilder, "dungeonFloorLevel", _dungeonFloorLevel);
		AppendCount(stringBuilder, "naturalGround", _naturalGround);
		AppendCount(stringBuilder, "basementLevel", _basementLevel);
		AppendCount(stringBuilder, "dungeonFallbackLevel", _dungeonFallbackLevel);
		AppendCount(stringBuilder, "slope", _slope);
		AppendCount(stringBuilder, "clearance", _clearance);
		AppendCount(stringBuilder, "waterPolicy", _waterPolicy);
		AppendCount(stringBuilder, "spacing", _spacing);
		AppendCount(stringBuilder, "heightDifference", _heightDifference);
		if (_hasFailure)
		{
			stringBuilder.Append("; firstFailure=").Append(FailureName(_firstFailure)).Append(" candidate=(")
				.Append(Format(_candidateX))
				.Append(',')
				.Append(Format(_candidateY))
				.Append(',')
				.Append(Format(_candidateZ))
				.Append(')');
		}
		if (_hasFloorHeight)
		{
			stringBuilder.Append(" floorHeight=").Append(Format(_floorHeight));
		}
		if (_hasClearanceCandidate)
		{
			stringBuilder.Append(" firstClearanceCandidate=(").Append(Format(_clearanceCandidateX)).Append(',')
				.Append(Format(_clearanceCandidateY))
				.Append(',')
				.Append(Format(_clearanceCandidateZ))
				.Append(')')
				.Append(" firstClearanceFloorHeight=")
				.Append(Format(_clearanceFloorHeight))
				.Append(" capsuleRadius=")
				.Append(Format(_clearanceCapsuleRadius))
				.Append(" capsuleHeight=")
				.Append(Format(_clearanceCapsuleHeight));
		}
		if (FirstClearanceBlocker != null)
		{
			stringBuilder.Append(" firstBlockerCandidate=(").Append(Format(_blockerCandidateX)).Append(',')
				.Append(Format(_blockerCandidateY))
				.Append(',')
				.Append(Format(_blockerCandidateZ))
				.Append(')')
				.Append(" firstBlockerFloorHeight=")
				.Append(Format(_blockerFloorHeight));
		}
		return stringBuilder.ToString();
	}

	private static void AppendCount(StringBuilder summary, string name, int count)
	{
		if (count > 0)
		{
			summary.Append(' ').Append(name).Append('=')
				.Append(count);
		}
	}

	private static string FailureName(CreaturePlacementFailure failure)
	{
		return failure switch
		{
			CreaturePlacementFailure.SearchRadius => "radius",
			CreaturePlacementFailure.TerrainUnavailable => "terrainUnavailable",
			CreaturePlacementFailure.DungeonFloorLevel => "dungeonFloorLevel",
			CreaturePlacementFailure.NaturalGround => "naturalGround",
			CreaturePlacementFailure.BasementLevel => "basementLevel",
			CreaturePlacementFailure.DungeonFallbackLevel => "dungeonFallbackLevel",
			CreaturePlacementFailure.SlopeTooSteep => "slope",
			CreaturePlacementFailure.BlockedClearance => "clearance",
			CreaturePlacementFailure.WaterPolicy => "waterPolicy",
			CreaturePlacementFailure.Spacing => "spacing",
			CreaturePlacementFailure.HeightDifference => "heightDifference",
			_ => "unknown",
		};
	}

	private static string Format(float value)
	{
		return value.ToString("0.##", CultureInfo.InvariantCulture);
	}
}
