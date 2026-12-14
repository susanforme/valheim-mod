// Adapted from OdinPlus TeleportBoats 0.1.8. See Modules.md.
using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Linq;

namespace AllInOne.Vehicles.Boats;

internal readonly struct BoatPlacementPoint(float x, float z)
{
	public float X { get; } = x;

	public float Z { get; } = z;
}

internal static class BoatPlacementSearch
{
	private readonly struct YawCandidate(float yaw, double distanceSquared, int order)
	{
		public float Yaw { get; } = yaw;

		public double DistanceSquared { get; } = distanceSquared;

		public int Order { get; } = order;
	}

	private const float Step = 2f;

	private const int PositionsPerRing = 9;

	private const float ForwardHalfAngleDegrees = 45f;

	private const float MaximumFootprintHalfExtent = 32f;

	private const float MinimumPlayerHalfExtent = 0.5f;

	private const float PlayerHullGap = 0.75f;

	private const float WaterlineRockClearance = 0.25f;

	private const float InvalidHullClearanceDepth = 1.5f;

	private const float YawDeduplicationTolerance = 0.001f;

	private static readonly float[] SideSearchAngles = new float[4] { -60f, 60f, -75f, 75f };

	private static readonly float[] LadderYawAdjustments = new float[8] { 0f, -30f, 30f, -60f, 60f, -90f, 90f, 180f };

	public static IEnumerable<BoatPlacementPoint> Candidates(float x, float z, float forwardYawDegrees, float forwardOffset, float radius, float spacing = 2f)
	{
		yield return AtDistance(x, z, forwardYawDegrees, forwardOffset, 0f);
		if (radius <= 0f)
		{
			yield break;
		}
		float searchStep = ((spacing > 0f) ? spacing : 2f);
		int rings = (int)Math.Ceiling(radius / searchStep);
		for (int ring = 1; ring <= rings; ring++)
		{
			float distance = Math.Min((float)ring * searchStep, radius);
			for (int slot = 0; slot < 9; slot++)
			{
				float forwardSearchAngle = GetForwardSearchAngle(slot);
				yield return AtDistance(x, z, forwardYawDegrees, forwardOffset + distance, forwardSearchAngle);
			}
		}
	}

	public static IEnumerable<BoatPlacementPoint> SideCandidates(float x, float z, float forwardYawDegrees, float firstDistance, float maximumDistance, float spacing = 2f)
	{
		if (!IsFinite(firstDistance) || !IsFinite(maximumDistance) || firstDistance < 0f || maximumDistance < firstDistance || !IsFinite(forwardYawDegrees))
		{
			yield break;
		}
		float searchStep = ((IsFinite(spacing) && spacing > 0f) ? spacing : 2f);
		int rings = (int)Math.Ceiling((maximumDistance - firstDistance) / searchStep);
		for (int ring = 0; ring <= rings; ring++)
		{
			float distance = Math.Min(firstDistance + (float)ring * searchStep, maximumDistance);
			for (int angleIndex = 0; angleIndex < SideSearchAngles.Length; angleIndex++)
			{
				yield return AtDistance(x, z, forwardYawDegrees, distance, SideSearchAngles[angleIndex]);
			}
		}
	}

	public static bool IsAtPreferredPoint(BoatPlacementPoint point, float x, float z, float forwardYawDegrees, float forwardOffset)
	{
		BoatPlacementPoint boatPlacementPoint = AtDistance(x, z, forwardYawDegrees, forwardOffset, 0f);
		if (Math.Abs(point.X - boatPlacementPoint.X) < 0.0001f)
		{
			return Math.Abs(point.Z - boatPlacementPoint.Z) < 0.0001f;
		}
		return false;
	}

	public static float GetFallbackRadius(float configuredRadius, float configuredForwardOffset, float clearanceOffset)
	{
		if (!(configuredRadius <= 0f))
		{
			return configuredRadius + Math.Max(0f, clearanceOffset - configuredForwardOffset);
		}
		return 0f;
	}

	public static float GetForwardClearanceOffset(float configuredForwardOffset, float halfWidth, float halfLength)
	{
		float num = Math.Max(halfWidth, halfLength);
		if (!(num > configuredForwardOffset))
		{
			return configuredForwardOffset;
		}
		return configuredForwardOffset + num;
	}

	public static bool IsSupportedFootprint(float halfWidth, float halfLength)
	{
		if (!float.IsNaN(halfWidth) && !float.IsInfinity(halfWidth) && !float.IsNaN(halfLength) && !float.IsInfinity(halfLength) && halfWidth >= 0f && halfLength >= 0f && halfWidth <= 32f)
		{
			return halfLength <= 32f;
		}
		return false;
	}

	public static float GetHullClearanceBottomRelativeToWaterline(float hullCenterRelativeToWaterline, float hullHalfHeight)
	{
		if (!IsFinite(hullCenterRelativeToWaterline) || !IsFinite(hullHalfHeight) || hullHalfHeight < 0f)
		{
			return -1.5f;
		}
		return Math.Min(hullCenterRelativeToWaterline - hullHalfHeight, 0f) - 0.25f;
	}

	public static float GetLandingRootHeight(float destinationSurface, float? sourceWaterlineOffset)
	{
		float num = ((sourceWaterlineOffset.HasValue && IsFinite(sourceWaterlineOffset.Value) && sourceWaterlineOffset.Value <= 0f) ? sourceWaterlineOffset.Value : 0f);
		return destinationSurface + num;
	}

	public static float? GetSourceWaterlineOffset(float sourceRootY, float sourceSurfaceY, float hullCenterY, float hullHalfHeight)
	{
		if (!IsFinite(sourceRootY) || !IsFinite(sourceSurfaceY) || !IsFinite(hullCenterY) || !IsFinite(hullHalfHeight) || hullHalfHeight < 0f)
		{
			return null;
		}
		double num = (double)sourceRootY + (double)hullCenterY - (double)hullHalfHeight;
		double num2 = (double)sourceRootY + (double)hullCenterY + (double)hullHalfHeight;
		if ((double)sourceSurfaceY < num - 0.25 || (double)sourceSurfaceY > num2 + 0.25)
		{
			return null;
		}
		float num3 = sourceRootY - sourceSurfaceY;
		if (!IsFinite(num3) || !(num3 <= 0f))
		{
			return null;
		}
		return num3;
	}

	public static bool FootprintsOverlapOrTooClose(float firstX, float firstZ, float firstHalfWidth, float firstHalfLength, float firstYawDegrees, float secondX, float secondZ, float secondHalfWidth, float secondHalfLength, float secondYawDegrees, float safetyGap = 0.25f)
	{
		if (!IsFinite(firstX) || !IsFinite(firstZ) || !IsFinite(firstYawDegrees) || !IsFinite(secondX) || !IsFinite(secondZ) || !IsFinite(secondYawDegrees) || !IsSupportedFootprint(firstHalfWidth, firstHalfLength) || !IsSupportedFootprint(secondHalfWidth, secondHalfLength) || firstHalfWidth <= 0f || firstHalfLength <= 0f || secondHalfWidth <= 0f || secondHalfLength <= 0f || !IsFinite(safetyGap) || safetyGap < 0f)
		{
			return true;
		}
		double num = (double)firstYawDegrees * Math.PI / 180.0;
		double num2 = (double)secondYawDegrees * Math.PI / 180.0;
		double num3 = Math.Cos(num);
		double num4 = Math.Sin(num);
		double num5 = Math.Cos(num2);
		double num6 = Math.Sin(num2);
		double deltaX = (double)secondX - (double)firstX;
		double deltaZ = (double)secondZ - (double)firstZ;
		if (!IsSeparated(deltaX, deltaZ, firstHalfWidth, firstHalfLength, num3, 0.0 - num4, num4, num3, secondHalfWidth, secondHalfLength, num5, 0.0 - num6, num6, num5, num3, 0.0 - num4, safetyGap) && !IsSeparated(deltaX, deltaZ, firstHalfWidth, firstHalfLength, num3, 0.0 - num4, num4, num3, secondHalfWidth, secondHalfLength, num5, 0.0 - num6, num6, num5, num4, num3, safetyGap) && !IsSeparated(deltaX, deltaZ, firstHalfWidth, firstHalfLength, num3, 0.0 - num4, num4, num3, secondHalfWidth, secondHalfLength, num5, 0.0 - num6, num6, num5, num5, 0.0 - num6, safetyGap))
		{
			return !IsSeparated(deltaX, deltaZ, firstHalfWidth, firstHalfLength, num3, 0.0 - num4, num4, num3, secondHalfWidth, secondHalfLength, num5, 0.0 - num6, num6, num5, num6, num5, safetyGap);
		}
		return false;
	}

	public static IEnumerable<float> CandidateYaws(float yawDegrees)
	{
		yield return NormalizeYaw(yawDegrees);
		yield return NormalizeYaw(yawDegrees - 90f);
	}

	public static IEnumerable<float> CandidateYawsForLadders(float playerX, float playerZ, BoatPlacementPoint center, float playerYaw, IReadOnlyList<BoatPlacementPoint> localLadderOffsets)
	{
		IReadOnlyList<BoatPlacementPoint> readOnlyList = localLadderOffsets ?? Array.Empty<BoatPlacementPoint>();
		List<float> list = new List<float>();
		bool flag = false;
		for (int i = 0; i < readOnlyList.Count; i++)
		{
			BoatPlacementPoint boatPlacementPoint = readOnlyList[i];
			if (IsFinite(boatPlacementPoint.X) && IsFinite(boatPlacementPoint.Z))
			{
				double num = Math.Atan2(boatPlacementPoint.X, boatPlacementPoint.Z) * 180.0 / Math.PI;
				float num2 = NormalizeYaw((float)(Math.Atan2(playerX - center.X, playerZ - center.Z) * 180.0 / Math.PI - num));
				float[] ladderYawAdjustments = LadderYawAdjustments;
				foreach (float num3 in ladderYawAdjustments)
				{
					AddUniqueYaw(list, NormalizeYaw(num2 + num3));
				}
				flag = true;
			}
		}
		AddUniqueYaw(list, NormalizeYaw(playerYaw));
		AddUniqueYaw(list, NormalizeYaw(playerYaw - 90f));
		AddUniqueYaw(list, NormalizeYaw(playerYaw + 90f));
		AddUniqueYaw(list, NormalizeYaw(playerYaw + 180f));
		if (flag)
		{
			List<YawCandidate> list2 = new List<YawCandidate>(list.Count);
			for (int k = 0; k < list.Count; k++)
			{
				list2.Add(new YawCandidate(list[k], GetLadderDistanceSquared(playerX, playerZ, center, list[k], readOnlyList), k));
			}
			list2.Sort(delegate(YawCandidate left, YawCandidate right)
			{
				int num4 = left.DistanceSquared.CompareTo(right.DistanceSquared);
				return (num4 == 0) ? left.Order.CompareTo(right.Order) : num4;
			});
			foreach (YawCandidate item in list2)
			{
				yield return item.Yaw;
			}
			yield break;
		}
		foreach (float item2 in list)
		{
			yield return item2;
		}
	}

	public static float GetProjectedHullHalfExtent(float halfWidth, float halfLength, float candidateYaw, float playerYaw)
	{
		double num = (double)(candidateYaw - playerYaw) * Math.PI / 180.0;
		return (float)(Math.Abs(Math.Sin(num)) * (double)Math.Max(0f, halfWidth) + Math.Abs(Math.Cos(num)) * (double)Math.Max(0f, halfLength));
	}

	public static double GetLadderDistanceSquared(float playerX, float playerZ, BoatPlacementPoint center, float yawDegrees, IReadOnlyList<BoatPlacementPoint> localLadderOffsets)
	{
		double num = (double)yawDegrees * Math.PI / 180.0;
		double num2 = Math.Cos(num);
		double num3 = Math.Sin(num);
		double num4 = double.PositiveInfinity;
		for (int i = 0; i < localLadderOffsets.Count; i++)
		{
			BoatPlacementPoint boatPlacementPoint = localLadderOffsets[i];
			if (IsFinite(boatPlacementPoint.X) && IsFinite(boatPlacementPoint.Z))
			{
				double num5 = (double)center.X + num2 * (double)boatPlacementPoint.X + num3 * (double)boatPlacementPoint.Z;
				double num6 = (double)center.Z - num3 * (double)boatPlacementPoint.X + num2 * (double)boatPlacementPoint.Z;
				double num7 = (double)playerX - num5;
				double num8 = (double)playerZ - num6;
				double num9 = num7 * num7 + num8 * num8;
				if (num9 < num4)
				{
					num4 = num9;
				}
			}
		}
		return num4;
	}

	private static void AddUniqueYaw(List<float> yaws, float yaw)
	{
		foreach (float yaw2 in yaws)
		{
			float num = Math.Abs(NormalizeYaw(yaw2 - yaw));
			num = Math.Min(num, 360f - num);
			if (num < 0.001f)
			{
				return;
			}
		}
		yaws.Add(yaw);
	}

	private static bool IsFinite(float value)
	{
		if (!float.IsNaN(value))
		{
			return !float.IsInfinity(value);
		}
		return false;
	}

	private static bool IsSeparated(double deltaX, double deltaZ, double firstHalfWidth, double firstHalfLength, double firstXAxisX, double firstXAxisZ, double firstZAxisX, double firstZAxisZ, double secondHalfWidth, double secondHalfLength, double secondXAxisX, double secondXAxisZ, double secondZAxisX, double secondZAxisZ, double axisX, double axisZ, double safetyGap)
	{
		double num = Math.Abs(deltaX * axisX + deltaZ * axisZ);
		double num2 = firstHalfWidth * Math.Abs(firstXAxisX * axisX + firstXAxisZ * axisZ) + firstHalfLength * Math.Abs(firstZAxisX * axisX + firstZAxisZ * axisZ);
		double num3 = secondHalfWidth * Math.Abs(secondXAxisX * axisX + secondXAxisZ * axisZ) + secondHalfLength * Math.Abs(secondZAxisX * axisX + secondZAxisZ * axisZ);
		return num > num2 + num3 + safetyGap;
	}

	public static float GetPlayerProjectedHalfExtent(float halfExtentX, float halfExtentZ, float forwardYawDegrees)
	{
		if (float.IsNaN(halfExtentX) || float.IsInfinity(halfExtentX) || float.IsNaN(halfExtentZ) || float.IsInfinity(halfExtentZ))
		{
			return 0.5f;
		}
		double num = (double)forwardYawDegrees * Math.PI / 180.0;
		float val = (float)(Math.Abs(Math.Sin(num)) * (double)Math.Max(0f, halfExtentX) + Math.Abs(Math.Cos(num)) * (double)Math.Max(0f, halfExtentZ));
		return Math.Max(0.5f, val);
	}

	public static float GetPreferredCenterDistance(float configuredForwardOffset, float boatHalfExtent, float playerHalfExtent)
	{
		return Math.Max(configuredForwardOffset, Math.Max(0f, boatHalfExtent) + Math.Max(0.5f, playerHalfExtent) + 0.75f);
	}

	public static IEnumerable<(BoatPlacementPoint Point, float Yaw)> PreferredPoses(float x, float z, float forwardYawDegrees, float forwardOffset, float halfWidth, float halfLength, float playerExtent)
	{
		float item = NormalizeYaw(forwardYawDegrees);
		float preferredCenterDistance = GetPreferredCenterDistance(forwardOffset, halfLength, playerExtent);
		float counterClockwiseDistance = GetPreferredCenterDistance(forwardOffset, halfWidth, playerExtent);
		yield return (Point: AtDistance(x, z, forwardYawDegrees, preferredCenterDistance, 0f), Yaw: item);
		yield return (Point: AtDistance(x, z, forwardYawDegrees, counterClockwiseDistance, 0f), Yaw: NormalizeYaw(forwardYawDegrees - 90f));
	}

	public static IEnumerable<(BoatPlacementPoint Point, float Yaw)> FallbackPoses(float x, float z, float forwardYawDegrees, float headingMinimumDistance, float counterClockwiseMinimumDistance, float maximumDistance)
	{
		float num = Math.Min(headingMinimumDistance, counterClockwiseMinimumDistance);
		if (maximumDistance < num)
		{
			yield break;
		}
		float headingYaw = NormalizeYaw(forwardYawDegrees);
		float counterClockwiseYaw = NormalizeYaw(forwardYawDegrees - 90f);
		foreach (float distance in SearchDistances(num, headingMinimumDistance, counterClockwiseMinimumDistance, maximumDistance))
		{
			for (int slot = 0; slot < 9; slot++)
			{
				BoatPlacementPoint point = AtDistance(x, z, forwardYawDegrees, distance, GetForwardSearchAngle(slot));
				if (distance >= headingMinimumDistance && !IsPreferredPose(point, headingYaw, x, z, forwardYawDegrees, headingMinimumDistance, headingYaw))
				{
					yield return (Point: point, Yaw: headingYaw);
				}
				if (distance >= counterClockwiseMinimumDistance && !IsPreferredPose(point, counterClockwiseYaw, x, z, forwardYawDegrees, counterClockwiseMinimumDistance, counterClockwiseYaw))
				{
					yield return (Point: point, Yaw: counterClockwiseYaw);
				}
			}
		}
	}

	public static float GetMaximumSearchDistance(float configuredRadius, float clearanceOffset, float headingMinimumDistance, float counterClockwiseMinimumDistance)
	{
		return Math.Max(clearanceOffset, Math.Max(headingMinimumDistance, counterClockwiseMinimumDistance)) + Math.Max(0f, configuredRadius);
	}

	public static float NormalizeYaw(float yawDegrees)
	{
		yawDegrees %= 360f;
		if (!(yawDegrees < 0f))
		{
			return yawDegrees;
		}
		return yawDegrees + 360f;
	}

	public static bool TryFindFirst(float x, float z, float forwardYawDegrees, float forwardOffset, float radius, Func<BoatPlacementPoint, bool> isValid, out BoatPlacementPoint result)
	{
		foreach (BoatPlacementPoint item in Candidates(x, z, forwardYawDegrees, forwardOffset, radius))
		{
			if (isValid(item))
			{
				result = item;
				return true;
			}
		}
		result = default(BoatPlacementPoint);
		return false;
	}

	private static float GetForwardSearchAngle(int slot)
	{
		if (slot == 0)
		{
			return 0f;
		}
		int num = (slot + 1) / 2;
		return ((slot % 2 == 0) ? 1f : (-1f)) * 45f * (float)num / 4f;
	}

	private static IEnumerable<float> SearchDistances(float minimumDistance, float headingMinimumDistance, float counterClockwiseMinimumDistance, float maximumDistance)
	{
		List<float> list = new List<float> { minimumDistance, headingMinimumDistance, counterClockwiseMinimumDistance };
		for (float num = minimumDistance + 2f; num < maximumDistance; num += 2f)
		{
			list.Add(num);
		}
		list.Add(maximumDistance);
		list.Sort();
		float previous = float.NegativeInfinity;
		foreach (float item in list)
		{
			if (!(item - previous < 0.0001f))
			{
				previous = item;
				yield return item;
			}
		}
	}

	private static bool IsPreferredPose(BoatPlacementPoint point, float yaw, float x, float z, float forwardYawDegrees, float preferredDistance, float preferredYaw)
	{
		BoatPlacementPoint boatPlacementPoint = AtDistance(x, z, forwardYawDegrees, preferredDistance, 0f);
		if (Math.Abs(point.X - boatPlacementPoint.X) < 0.0001f && Math.Abs(point.Z - boatPlacementPoint.Z) < 0.0001f)
		{
			return Math.Abs(NormalizeYaw(yaw) - NormalizeYaw(preferredYaw)) < 0.0001f;
		}
		return false;
	}

	private static BoatPlacementPoint AtDistance(float x, float z, float yawDegrees, float distance, float angleDegrees)
	{
		double num = (double)(yawDegrees + angleDegrees) * Math.PI / 180.0;
		return new BoatPlacementPoint(x + (float)Math.Sin(num) * distance, z + (float)Math.Cos(num) * distance);
	}
}

internal sealed class BoatPlacementSnapshot
{
	public float HalfWidth { get; }

	public float HalfLength { get; }

	public float HalfHeight { get; }

	public float HullCenterY { get; }

	public IReadOnlyList<BoatPlacementPoint> BoardingAnchors { get; }

	public string BoardingAnchorSource { get; }

	public float? SourceWaterlineOffset { get; }

	private BoatPlacementSnapshot(float halfWidth, float halfLength, float halfHeight, float hullCenterY, ReadOnlyCollection<BoatPlacementPoint> boardingAnchors, string boardingAnchorSource, float? sourceWaterlineOffset)
	{
		HalfWidth = halfWidth;
		HalfLength = halfLength;
		HalfHeight = halfHeight;
		HullCenterY = hullCenterY;
		BoardingAnchors = boardingAnchors;
		BoardingAnchorSource = boardingAnchorSource;
		SourceWaterlineOffset = sourceWaterlineOffset;
	}

	public static bool TryCreate(float halfWidth, float halfLength, float halfHeight, float hullCenterY, IEnumerable<BoatPlacementPoint>? localBoardingAnchors, string boardingAnchorSource, out BoatPlacementSnapshot snapshot, float? sourceWaterlineOffset = null)
	{
		snapshot = null;
		if (!BoatPlacementSearch.IsSupportedFootprint(halfWidth, halfLength) || !IsFinite(halfHeight) || halfHeight <= 0f || halfHeight > 32f || !IsFinite(hullCenterY))
		{
			return false;
		}
		List<BoatPlacementPoint> list = new List<BoatPlacementPoint>();
		if (localBoardingAnchors != null)
		{
			list.AddRange(localBoardingAnchors);
		}
		if (sourceWaterlineOffset.HasValue && (!IsFinite(sourceWaterlineOffset.Value) || sourceWaterlineOffset.Value > 0f))
		{
			sourceWaterlineOffset = null;
		}
		snapshot = new BoatPlacementSnapshot(halfWidth, halfLength, halfHeight, hullCenterY, list.AsReadOnly(), boardingAnchorSource ?? string.Empty, sourceWaterlineOffset);
		return true;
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
