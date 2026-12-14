// Adapted from OdinPlus TeleportBoats 0.1.8. See Modules.md.
using System;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace AllInOne.Vehicles.Boats;

internal static class BoatTransportDiagnostics
{
	public static string Rejection(string attemptId, BoatTransitionKind transition, Player player, Ship boat, Vector3 sourceInteractionPosition, string reason)
	{
		return $"boat-transition attempt={attemptId} phase=summary outcome={reason} transition={transition}" + " | identity: player=" + SafePlayer(player) + " boat=" + SafeBoat(boat) + " boatId=" + SafeBoatId(boat) + " | source: portal=" + FormatPosition(sourceInteractionPosition) + " | native: started=False succeeded=False";
	}

	public static string Event(Player player, BoatTransitionKind transition, string outcome, Ship boat = null, Vector3? position = null)
	{
		return $"boat-transition outcome={outcome} transition={transition} | identity: player={SafePlayer(player)}" + ((boat == null) ? string.Empty : (" boat=" + SafeBoat(boat) + " boatId=" + SafeBoatId(boat))) + (position.HasValue ? (" | position: " + FormatPosition(position)) : string.Empty);
	}

	public static string Summary(BoatTransport.PendingBoatTransport pending, string outcome, Player player)
	{
		return $"boat-transition attempt={pending.Attempt.AttemptId} phase=summary outcome={outcome} transition={pending.Attempt.Transition}" + $" | identity: player={SafePlayer(player)} boat={pending.PrefabName} boatId={pending.BoatId}" + " | route: sourcePortal=" + FormatPosition(pending.SourcePortal) + " playerSource=" + FormatPosition(pending.PlayerSourcePosition) + " nativeTarget=" + FormatPosition(pending.NativeTarget) + " arrival=" + FormatPosition(pending.Arrival) + " landing=" + FormatPosition(pending.Landing) + string.Format(" | authority: nativeStarted={0} nativeSucceeded={1} sourceOwnedBeforeClaim={2} sourceOwnedAfterClaim={3} arrivalOwned={4}", new object[5]
		{
			pending.Lifecycle.NativeStarted,
			pending.Lifecycle.NativeSucceeded,
			pending.SourceOwnedBeforeClaim,
			pending.SourceOwnedAfterClaim,
			pending.ArrivalOwnership
		}) + string.Format(" | placement: water={0} tries={1} wideFanTries={2} sourceWaterlineOffset={3} landingWaterSurface={4} rejectedWater={5} waterNoGround={6} waterNoVolume={7} waterOutsideCollider={8} waterGroundTooHigh={9} waterSurfaceTooFar={10} waterInvalidSurface={11} rejectedBoatFootprint={12} rejectedBoatCollider={13} rejectedSolid={14} firstBlocker={15}:{16} blockerAt={17} blockedPose={18} blockedYaw={19} boardingAnchors={20} boardingAnchorSource={21} arrivalYaw={22} landingYaw={23} movePath={24} beforeTransform={25} beforeZdo={26}", new object[27]
		{
			pending.HasWater,
			pending.PlacementTries,
			pending.PlacementProbe.WideFanTries,
			FormatHeight(pending.SourceWaterlineOffset),
			FormatHeight(pending.LandingWaterSurface),
			pending.PlacementProbe.NoWater,
			pending.PlacementProbe.WaterNoGround,
			pending.PlacementProbe.WaterNoVolume,
			pending.PlacementProbe.WaterOutsideCollider,
			pending.PlacementProbe.WaterGroundTooHigh,
			pending.PlacementProbe.WaterSurfaceTooFar,
			pending.PlacementProbe.WaterInvalidSurface,
			pending.PlacementProbe.BoatFootprint,
			pending.PlacementProbe.BoatCollider,
			pending.PlacementProbe.Solid,
			pending.PlacementProbe.FirstBlockerKind,
			pending.PlacementProbe.FirstBlockerName,
			FormatPosition(pending.PlacementProbe.FirstBlockerPosition),
			FormatPosition(pending.PlacementProbe.FirstBlockedPose),
			FormatAngle(pending.PlacementProbe.FirstBlockedYaw),
			pending.BoardingAnchorCount,
			pending.BoardingAnchorSource,
			FormatAngle(pending.ArrivalYaw),
			FormatAngle(pending.LandingYaw),
			pending.MovePath,
			FormatPosition(pending.SourcePosition),
			FormatPosition(pending.SourceZdoPosition)
		}) + string.Format(" | verification: writtenTransform={0} writtenZdo={1} writeVerified={2} observedTransform={3} observedZdo={4} visibilityCheckpoints={5} destinationInstanceVisibleAtFollowup={6} destinationZdoAtTargetAtFollowup={7}", new object[8]
		{
			FormatPosition(pending.WrittenTransform),
			FormatPosition(pending.WrittenZdo),
			pending.WriteVerified,
			FormatPosition(pending.ObservedTransform),
			FormatPosition(pending.ObservedZdo),
			pending.ObservationCount,
			FormatVisibility(pending.DestinationInstanceVisibleAtFollowup),
			FormatVisibility(pending.DestinationZdoAtTargetAtFollowup)
		}) + " | followupPhysics: owner=" + FormatVisibility(pending.FollowupBodyOwner) + " body=" + FormatVisibility(pending.FollowupBodyPresent) + " isKinematic=" + FormatVisibility(pending.FollowupBodyIsKinematic) + " sleepingBeforeWake=" + FormatVisibility(pending.FollowupBodyWasSleeping) + " wakeUpRequested=" + FormatVisibility(pending.FollowupWakeUpRequested) + " sleepingAfterWake=" + FormatVisibility(pending.FollowupBodyIsSleepingAfterWake) + " | timing: firstDestinationInstanceVisibleAfterWrite=" + FormatElapsed(pending.BoatWriteAt, pending.FirstDestinationInstanceVisibleAt) + " firstDestinationZdoAtTargetAfterWrite=" + FormatElapsed(pending.BoatWriteAt, pending.FirstDestinationZdoAtTargetAt) + " nativeResultToArrival=" + FormatElapsed(pending.NativeResultAt, pending.ArrivalAt) + " arrivalToBoatWrite=" + FormatElapsed(pending.ArrivalAt, pending.BoatWriteAt) + " arrivalToDestinationInstanceVisible=" + FormatElapsed(pending.ArrivalAt, pending.FirstDestinationInstanceVisibleAt) + " visibilityRole=local-observer playerRole=" + ObserverRole() + " displacement=" + FormatDistance(pending.SourcePosition, pending.MovedTo);
	}

	public static string BoatDestination(BoatTransport.PendingBoatTransport pending)
	{
		return string.Format("Boat observed at destination: prefab={0} landing={1} tries={2} transition={3} attempt={4}", new object[5]
		{
			pending.PrefabName,
			FormatPosition(pending.MovedTo),
			pending.PlacementTries,
			pending.Attempt.Transition,
			pending.Attempt.AttemptId
		});
	}

	public static string Checkpoint(BoatTransport.PendingBoatTransport pending, string phase, Player player, Ship ship, ZDO record)
	{
		return "boat-transition attempt=" + pending.Attempt.AttemptId + " phase=" + phase + " observerRole=" + ObserverRole() + $" | identity: player={SafePlayer(player)} boat={pending.PrefabName} boatId={pending.BoatId}" + " | timing: sinceNativeResult=" + FormatElapsed(pending.NativeResultAt, Time.time) + " sinceArrival=" + FormatElapsed(pending.ArrivalAt, Time.time) + " sinceWrite=" + FormatElapsed(pending.BoatWriteAt, Time.time) + string.Format(" | visibility: boatInstancePresent={0} boatZdoPresent={1} destinationInstanceVisible={2} destinationZdoAtTarget={3}", new object[4]
		{
			ship != null,
			record != null,
			pending.LastDestinationInstanceVisible,
			pending.LastDestinationZdoAtTarget
		}) + " | observed: boatTransform=" + FormatPosition((ship != null) ? new Vector3?(ship.transform.position) : ((Vector3?)null)) + " boatZdo=" + FormatPosition(record?.GetPosition());
	}

	private static string ObserverRole()
	{
		if (!(ZNet.instance == null))
		{
			if (!ZNet.instance.IsServer())
			{
				return "client";
			}
			return "host-or-server";
		}
		return "unknown";
	}

	private static string FormatAngle(float angle)
	{
		return angle.ToString("0.#", CultureInfo.InvariantCulture);
	}

	private static string FormatAngle(float? angle)
	{
		if (!angle.HasValue)
		{
			return "<none>";
		}
		return FormatAngle(angle.Value);
	}

	private static string FormatHeight(float? height)
	{
		if (!height.HasValue)
		{
			return "<unavailable>";
		}
		return height.Value.ToString("0.##", CultureInfo.InvariantCulture);
	}

	private static string FormatElapsed(float? start, float? end)
	{
		if (!start.HasValue || !end.HasValue)
		{
			return "<unavailable>";
		}
		return Math.Max(0f, end.Value - start.Value).ToString("0.000", CultureInfo.InvariantCulture) + "s";
	}

	private static string FormatElapsed(float? start, float now)
	{
		if (!start.HasValue)
		{
			return "<unavailable>";
		}
		return Math.Max(0f, now - start.Value).ToString("0.000", CultureInfo.InvariantCulture) + "s";
	}

	private static string FormatVisibility(bool? visible)
	{
		if (!visible.HasValue)
		{
			return "<not-checked>";
		}
		return visible.Value.ToString();
	}

	private static string SafePlayer(Player player)
	{
		if (player == null)
		{
			return "<unknown> playerId=<unknown>";
		}
		try
		{
			return $"{player.GetPlayerName()} playerId={player.GetZDOID()}";
		}
		catch
		{
			return "<unknown> playerId=<unknown>";
		}
	}

	private static string SafeBoat(Ship boat)
	{
		try
		{
			return boat.m_nview?.GetPrefabName() ?? "<unknown>";
		}
		catch
		{
			return "<unknown>";
		}
	}

	private static string SafeBoatId(Ship boat)
	{
		try
		{
			return boat.m_nview?.GetZDO()?.m_uid.ToString() ?? "<unknown>";
		}
		catch
		{
			return "<unknown>";
		}
	}

	private static string FormatPosition(Vector3? position)
	{
		if (!position.HasValue)
		{
			return "<none>";
		}
		return FormatPosition(position.Value);
	}

	private static string FormatPosition(Vector3 position)
	{
		return "(x=" + position.x.ToString("0.##", CultureInfo.InvariantCulture) + ", y=" + position.y.ToString("0.##", CultureInfo.InvariantCulture) + ", z=" + position.z.ToString("0.##", CultureInfo.InvariantCulture) + ")";
	}

	private static string FormatDistance(Vector3 from, Vector3? to)
	{
		if (!to.HasValue)
		{
			return "0";
		}
		return Vector3.Distance(from, to.Value).ToString("0.##", CultureInfo.InvariantCulture);
	}
}
