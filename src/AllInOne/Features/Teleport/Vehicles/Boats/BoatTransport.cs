// Adapted from OdinPlus TeleportBoats 0.1.8. See Modules.md.
using System;
using AllInOne.Vehicles.Carts;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using AllInOne.Vehicles.Controls;
using AllInOne.Vehicles.Timing;
using AllInOne.Vehicles.Unity;

namespace AllInOne.Vehicles.Boats;

internal static class BoatTransport
{
	private readonly struct BoatHoverContextKey(Player player, object session, object hover, BoatTransitionKind transition, EffectiveBoatPolicy policy) : IEquatable<BoatHoverContextKey>
	{
		private readonly Player _player = player;

		private readonly object _session = session;

		private readonly object _hover = hover;

		private readonly BoatTransitionKind _transition = transition;

		private readonly EffectiveBoatPolicy _policy = policy;

		public bool Equals(BoatHoverContextKey other)
		{
			if ((object)_player == other._player && _session == other._session && _hover == other._hover && _transition == other._transition)
			{
				return _policy == other._policy;
			}
			return false;
		}
	}

	internal enum WaterRejection
	{
		None,
		NoGround,
		NoVolume,
		InvalidSurface,
		OutsideCollider,
		GroundTooHigh,
		SurfaceTooFar
	}

	internal sealed class BoatPlacementProbe
	{
		public int NoWater { get; set; }

		public int WaterNoGround { get; private set; }

		public int WaterNoVolume { get; private set; }

		public int WaterInvalidSurface { get; private set; }

		public int WaterOutsideCollider { get; private set; }

		public int WaterGroundTooHigh { get; private set; }

		public int WaterSurfaceTooFar { get; private set; }

		public int BoatFootprint { get; set; }

		public int BoatCollider { get; set; }

		public int Solid { get; set; }

		public int WideFanTries { get; set; }

		public string FirstBlockerKind { get; private set; } = "none";

		public string FirstBlockerName { get; private set; } = "none";

		public Vector3? FirstBlockerPosition { get; private set; }

		public Vector3? FirstBlockedPose { get; private set; }

		public float? FirstBlockedYaw { get; private set; }

		public void RecordWaterRejection(WaterRejection rejection)
		{
			NoWater++;
			switch (rejection)
			{
			case WaterRejection.NoGround:
				WaterNoGround++;
				break;
			case WaterRejection.NoVolume:
				WaterNoVolume++;
				break;
			case WaterRejection.InvalidSurface:
				WaterInvalidSurface++;
				break;
			case WaterRejection.OutsideCollider:
				WaterOutsideCollider++;
				break;
			case WaterRejection.GroundTooHigh:
				WaterGroundTooHigh++;
				break;
			case WaterRejection.SurfaceTooFar:
				WaterSurfaceTooFar++;
				break;
			}
		}

		public void RecordFirstBlocker(string kind, string name, Vector3 blockerPosition, BoatPlacementPoint point, float waterSurface, float yaw)
		{
			if (!FirstBlockedPose.HasValue)
			{
				FirstBlockerKind = kind;
				FirstBlockerName = name;
				FirstBlockerPosition = blockerPosition;
				FirstBlockedPose = new Vector3(point.X, waterSurface, point.Z);
				FirstBlockedYaw = yaw;
			}
		}
	}

	internal sealed class PendingBoatTransport
	{
		public BoatTransportAttempt Attempt { get; }

		public Ship SourceInstance { get; }

		public ZDOID BoatId { get; }

		public string PrefabName { get; }

		public Vector3 SourcePosition { get; }

		public Vector3 SourceZdoPosition { get; }

		public Quaternion SourceRotation { get; }

		public Vector3 PlayerSourcePosition { get; }

		public Vector3 SourcePortal { get; }

		public bool SourceOwnedBeforeClaim { get; }

		public bool SourceOwnedAfterClaim { get; }

		public bool SourceUnoccupied { get; }

		public BoatPlacementSnapshot PlacementSnapshot { get; }

		public BoatTransportLifecycle Lifecycle { get; } = new BoatTransportLifecycle();

		public Vector3? NativeTarget { get; set; }

		public Quaternion NativeRotation { get; set; }

		public Vector3? Arrival { get; set; }

		public Vector3? Landing { get; set; }

		public float? LandingWaterSurface { get; set; }

		public float? SourceWaterlineOffset { get; set; }

		public bool HasWater { get; set; }

		public int PlacementTries { get; set; }

		internal readonly int MetricsSession = PerformanceMetrics.Session;
		internal bool Measuring => MetricsSession != 0 && MetricsSession == PerformanceMetrics.Session;
		public BoatPlacementProbe PlacementProbe { get; set; }

		public int BoardingAnchorCount { get; set; }

		public string BoardingAnchorSource { get; set; } = "none";

		public float ArrivalYaw { get; set; }

		public float LandingYaw { get; set; }

		public bool ArrivalOwnership { get; set; }

		public string MovePath { get; set; } = "none";

		public BoatTransportCompletion Completion { get; set; }

		public Vector3? MovedTo { get; set; }

		public Vector3? WrittenTransform { get; set; }

		public Vector3? WrittenZdo { get; set; }

		public bool WriteVerified { get; set; }

		public BoatLeaveBehindReason? LeaveBehindReason { get; set; }

		public Vector3? ObservedTransform { get; set; }

		public Vector3? ObservedZdo { get; set; }

		public float? NativeResultAt { get; set; }

		public float? ArrivalAt { get; set; }

		public float? BoatWriteAt { get; set; }

		public int ObservationCount { get; set; }

		public bool LastDestinationInstanceVisible { get; set; }

		public bool LastDestinationZdoAtTarget { get; set; }

		public bool? DestinationInstanceVisibleAtFollowup { get; set; }

		public bool? DestinationZdoAtTargetAtFollowup { get; set; }

		public bool? FollowupBodyOwner { get; set; }

		public bool? FollowupBodyPresent { get; set; }

		public bool? FollowupBodyIsKinematic { get; set; }

		public bool? FollowupBodyWasSleeping { get; set; }

		public bool? FollowupWakeUpRequested { get; set; }

		public bool? FollowupBodyIsSleepingAfterWake { get; set; }

		public float? FirstDestinationInstanceVisibleAt { get; set; }

		public float? FirstDestinationZdoAtTargetAt { get; set; }

		public PendingBoatTransport(BoatTransportAttempt attempt, Ship sourceInstance, ZDOID boatId, string prefabName, Vector3 sourcePosition, Vector3 sourceZdoPosition, Quaternion sourceRotation, Vector3 playerSourcePosition, Vector3 sourcePortal, bool sourceOwnedBeforeClaim, bool sourceOwnedAfterClaim, bool sourceUnoccupied, BoatPlacementSnapshot placementSnapshot)
		{
			Attempt = attempt;
			SourceInstance = sourceInstance;
			BoatId = boatId;
			PrefabName = prefabName;
			SourcePosition = sourcePosition;
			SourceZdoPosition = sourceZdoPosition;
			SourceRotation = sourceRotation;
			PlayerSourcePosition = playerSourcePosition;
			SourcePortal = sourcePortal;
			SourceOwnedBeforeClaim = sourceOwnedBeforeClaim;
			SourceOwnedAfterClaim = sourceOwnedAfterClaim;
			SourceUnoccupied = sourceUnoccupied;
			PlacementSnapshot = placementSnapshot;
		}
	}

	private const float WaterClearance = 0.25f;

	private const float MaximumWaterSurfaceHeightDifference = 3f;

	private const int MaximumPreferredLandingTurns = 12;

	private const int MaximumNearLandingTurnsPerPoint = 8;

	private const int MaximumFarLandingTurnsPerPoint = 4;

	private const int MaximumLandingPoseChecks = 1024;

	private const float NearLandingSearchDistance = 20f;

	private const float HullClearancePadding = 0.5f;

	private static bool _portalTransition;

	private static bool _dungeonTransition;

	private static PendingBoatTransport _pendingTransport;

	private static int _attemptSequence;

	private static readonly TimedContextCache<BoatHoverContextKey, bool> HoverAvailability = new TimedContextCache<BoatHoverContextKey, bool>(0.2);

	private const float ObservationDelaySeconds = 0.25f;

	private const float ArrivalTimeoutSeconds = 120f;

	private const float DestinationVisibilityTolerance = 1.5f;

	public static void EnterPortalTransition()
	{
		_portalTransition = true;
	}

	public static void ExitPortalTransition()
	{
		_portalTransition = false;
	}

	public static void EnterDungeonTransition()
	{
		_dungeonTransition = true;
	}

	public static void ExitDungeonTransition()
	{
		_dungeonTransition = false;
	}

	public static void CancelPending()
	{
		_portalTransition = false;
		_dungeonTransition = false;
		FinishPending("cancelled", null);
	}

	public static BoatTransitionKind ClassifyCurrentTransition(Player player)
	{
		if (_portalTransition)
		{
			return BoatTransitionKind.Portal;
		}
		if (_dungeonTransition)
		{
			return BoatTransitionKind.Dungeon;
		}
		if (!player.InInterior())
		{
			return BoatTransitionKind.Portal;
		}
		return BoatTransitionKind.Dungeon;
	}

	private static IEnumerable<Ship> FindBoats()
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null)
		{
			yield break;
		}
		foreach (ZNetView value in instance.m_instances.Values)
		{
			if (!(value == null))
			{
				Ship component = value.GetComponent<Ship>();
				if (component != null)
				{
					yield return component;
				}
			}
		}
	}

	public static bool HasPlayersAboard(Ship ship)
	{
		if (ship != null && ship.m_players != null)
		{
			return ship.m_players.Count > 0;
		}
		return false;
	}

	public static bool TryGetHotkeyTransition(Player player, out BoatTransitionKind kind)
	{
		kind = BoatTransitionKind.Portal;
		GameObject hovering = player.m_hovering;
		if (hovering == null)
		{
			return false;
		}
		TeleportWorld componentInParent = hovering.GetComponentInParent<TeleportWorld>();
		if (componentInParent != null && componentInParent.TargetFound())
		{
			kind = BoatTransitionKind.Portal;
			return true;
		}
		Teleport componentInParent2 = hovering.GetComponentInParent<Teleport>();
		if (componentInParent2 == null || componentInParent2.m_targetPoint == null)
		{
			return false;
		}
		kind = BoatTransitionKind.Dungeon;
		return true;
	}

	public static bool TryGetNearestBoat(Player player, EffectiveBoatPolicy policy, out Ship boat)
	{
		boat = null;
		if (player == null || policy == null)
		{
			return false;
		}
		Vector3 position = player.transform.position;
		float searchRadius = policy.SearchRadius;
		float num = searchRadius * searchRadius;
		float num2 = float.PositiveInfinity;
		bool result = false;
		Ship ship = null;
		foreach (Ship item in FindBoats())
		{
			if (!(item == null))
			{
				float sqrMagnitude = (item.transform.position - position).sqrMagnitude;
				if (!(sqrMagnitude > num) && !(sqrMagnitude >= num2) && !HasPlayersAboard(item) && !Sailing.ShipPhysics.Anchored(item.m_nview?.GetZDO()))
				{
					num2 = sqrMagnitude;
					ship = item;
					result = true;
				}
			}
		}
		boat = ship;
		return result;
	}

	public static string BeginExplicitAttempt(Player player, Ship boat, BoatTransitionKind transitionKind, Vector3 sourcePortal)
	{
		FinishPending("superseded", player);
		string text = $"boat-{System.Threading.Interlocked.Increment(ref _attemptSequence)}";
		ZDO zDO = boat.m_nview.GetZDO();
		ZDOID uid = zDO.m_uid;
		bool sourceUnoccupied = !HasPlayersAboard(boat);
		bool sourceOwnedBeforeClaim = boat.m_nview.IsOwner();

		_pendingTransport = new PendingBoatTransport(sourceOwnedAfterClaim: boat.m_nview.IsOwner(), placementSnapshot: CapturePlacementSnapshot(boat), attempt: BoatTransportAttempt.Started(text, transitionKind, uid.ToString()), sourceInstance: boat, boatId: uid, prefabName: PrefabName(boat), sourcePosition: boat.transform.position, sourceZdoPosition: zDO.GetPosition(), sourceRotation: boat.transform.rotation, playerSourcePosition: player.transform.position, sourcePortal: sourcePortal, sourceOwnedBeforeClaim: sourceOwnedBeforeClaim, sourceUnoccupied: sourceUnoccupied);
		return text;
	}

	public static void RejectAttempt(Player player, Ship boat, BoatTransitionKind transitionKind, Vector3 sourceInteractionPosition, string reason)
	{
		VehicleModule.Diagnostics?.Write(BoatTransportDiagnostics.Rejection($"boat-{System.Threading.Interlocked.Increment(ref _attemptSequence)}", transitionKind, player, boat, sourceInteractionPosition, reason));
	}

	public static void ClearUncompletedAttempt(string attemptId)
	{
		if (_pendingTransport != null && !(_pendingTransport.Attempt.AttemptId != attemptId) && !_pendingTransport.Lifecycle.NativeStarted)
		{
			FinishPending("native-not-started", null);
		}
	}

	public static string AppendHoverHint(string baseText, BoatTransitionKind transitionKind, object hoverSource)
	{
		if (string.IsNullOrEmpty(baseText))
		{
			HoverAvailability.Clear();
			return baseText;
		}
		Player localPlayer = Player.m_localPlayer;
		EffectiveBoatPolicy policy = BoatsModule.Policy;
		if (localPlayer == null || policy == null || !BoatsModule.IsEnabled || !BoatsModule.IsHotkeyConfigured)
		{
			HoverAvailability.Clear();
			return baseText;
		}
		GameObject hovering = localPlayer.m_hovering;
		TeleportWorld teleportWorld = hovering?.GetComponentInParent<TeleportWorld>();
		Teleport teleport = hovering?.GetComponentInParent<Teleport>();
		bool flag = ((transitionKind != BoatTransitionKind.Portal) ? (teleport != null && ReferenceEquals(teleport, hoverSource) && teleport.m_targetPoint != null) : (teleportWorld != null && ReferenceEquals(teleportWorld, hoverSource) && teleportWorld.TargetFound()));
		if (localPlayer.IsDead() || !flag || !policy.IsTransitionEnabled(transitionKind) || !ShortcutInputWorkGate.ShouldDiscoverTransport(playerAlive: true, moduleEnabled: true, hotkeyConfigured: true, policy.IsTransitionEnabled(transitionKind), flag, uiAllowsInput: true) || BoatShortcutInput.IsUiBlocking())
		{
			HoverAvailability.Clear();
			return baseText;
		}
		BoatHoverContextKey key = new BoatHoverContextKey(localPlayer, ZNet.instance, hoverSource, transitionKind, policy);
		if (!HoverAvailability.TryGet(key, Time.time, out var value))
		{
			value = TryGetNearestBoat(localPlayer, policy, out Ship _);
			HoverAvailability.Store(key, Time.time, value);
		}
		if (!value)
		{
			return baseText;
		}
		string text = ShortcutHoverText.Format(BoatsModule.TeleportBoatHotkey, (string token) => (Localization.instance == null) ? token : Localization.instance.Localize(token));
		string text2 = Loc.T("BoatTransport.Teleport_with_nearest_boat");
		return baseText + "\n[<color=yellow><b>" + text + "</b></color>] " + text2;
	}

	public static bool IsCurrentShortcutTarget(Player player, Ship boat, TeleportWorld portal, Teleport dungeon, BoatTransitionKind transition)
	{
		if (player == null || boat == null || player.IsDead() || !BoatsModule.IsEnabled || !BoatsModule.IsHotkeyConfigured || BoatShortcutInput.IsUiBlocking() || !BoatsModule.Policy.IsTransitionEnabled(transition) || HasPlayersAboard(boat) || Sailing.ShipPhysics.Anchored(boat.m_nview?.GetZDO()) || (boat.transform.position - player.transform.position).sqrMagnitude > BoatsModule.Policy.SearchRadius * BoatsModule.Policy.SearchRadius)
		{
			return false;
		}
		GameObject hovering = player.m_hovering;
		if (transition == BoatTransitionKind.Portal)
		{
			if (portal != null && portal.TargetFound() && hovering != null)
			{
				return (object)hovering.GetComponentInParent<TeleportWorld>() == portal;
			}
			return false;
		}
		if (dungeon != null && dungeon.m_targetPoint != null && hovering != null)
		{
			return (object)hovering.GetComponentInParent<Teleport>() == dungeon;
		}
		return false;
	}

	public static bool IsWorldTeleportBlocked()
	{
		ZoneSystem instance = ZoneSystem.instance;
		RandEventSystem instance2 = RandEventSystem.instance;
		return BoatWorldGate.ShouldBlock(instance != null && instance.GetGlobalKey("noportals"), instance != null && instance.GetGlobalKey("nobossportals"), instance2 != null && instance2.GetBossEvent() != null);
	}

	public static bool BoatIsTeleportable(Ship boat, bool allowAllItems)
	{
		Container componentInChildren = boat.GetComponentInChildren<Container>();
		if ((object)componentInChildren == null)
		{
			return true;
		}
		return VehicleAuthority.CargoAllowed(componentInChildren.m_inventory, allowAllItems);
	}

	public static bool HasWaterAt(Vector3 position)
	{
		float surface;
		return TryGetWaterSurfaceHeight(position, 3f, out surface);
	}

	private static bool TryGetWaterSurfaceHeight(Vector3 position, float maxVerticalDistance, out float surface)
	{
		WaterRejection rejection;
		return TryGetWaterSurfaceHeight(position, maxVerticalDistance, out surface, out rejection);
	}

	private static bool TryGetWaterSurfaceHeight(Vector3 position, float maxVerticalDistance, out float surface, out WaterRejection rejection)
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null || !instance.GetGroundHeight(position, out var height))
		{
			surface = position.y;
			rejection = WaterRejection.NoGround;
			return false;
		}
		rejection = WaterRejection.NoVolume;
		foreach (WaterVolume instance2 in WaterVolume.Instances)
		{
			if (instance2 == null)
			{
				continue;
			}
			Collider collider = instance2.GetComponent<Collider>() ?? instance2.GetComponentInChildren<Collider>() ?? instance2.GetComponentInParent<Collider>();
			if (collider == null)
			{
				continue;
			}
			Bounds bounds = collider.bounds;
			if (position.x < bounds.min.x || position.x > bounds.max.x || position.z < bounds.min.z || position.z > bounds.max.z)
			{
				continue;
			}
			float waterSurface = instance2.GetWaterSurface(position, Time.time);
			if (!WorldRange.Finite(waterSurface))
			{
				rejection = WaterRejection.InvalidSurface;
				continue;
			}
			Vector3 vector = new Vector3(position.x, waterSurface - 0.25f, position.z);
			bool flag = (collider.ClosestPoint(vector) - vector).sqrMagnitude <= 0.0625f;
			if (!flag)
			{
				rejection = WaterRejection.OutsideCollider;
			}
			else if (waterSurface <= height + 0.25f)
			{
				rejection = WaterRejection.GroundTooHigh;
			}
			else if (Mathf.Abs(waterSurface - position.y) > maxVerticalDistance)
			{
				rejection = WaterRejection.SurfaceTooFar;
			}
			if (!BoatWaterSurfaceDecision.IsUsable(waterSurface, height, position.y, maxVerticalDistance, 0.25f, flag))
			{
				continue;
			}
			surface = waterSurface;
			rejection = WaterRejection.None;
			return true;
		}
		surface = position.y;
		return false;
	}

	public static void RecordNativeResult(Player player, Vector3 nativeTarget, Quaternion nativeRotation, bool nativeSucceeded)
	{
		PendingBoatTransport pendingTransport = _pendingTransport;
		if (pendingTransport != null && !pendingTransport.Lifecycle.NativeStarted)
		{
			pendingTransport.NativeTarget = nativeTarget;
			pendingTransport.NativeRotation = nativeRotation;
			if (pendingTransport.Measuring) pendingTransport.NativeResultAt = Time.time;
			pendingTransport.Lifecycle.RecordNativeResult(nativeSucceeded, Time.time);
			if (nativeSucceeded)
			{
				VehicleAuthority.Request(pendingTransport.BoatId, VehicleKind.Boat,
					(CartTransitionKind)pendingTransport.Attempt.Transition, ZDOID.None);
			}
			else
			{
				FinishPending("native-failed", player);
			}
		}
	}

	public static void UpdateAfterNativeArrival(Player player)
	{
		PendingBoatTransport pendingTransport = _pendingTransport;
		if (pendingTransport == null)
		{
			return;
		}
		if (!BoatsModule.IsEnabled || player.IsDead() || !BoatsModule.Policy.IsTransitionEnabled(pendingTransport.Attempt.Transition))
		{
			FinishPending("disabled-or-dead-or-policy", player);
			return;
		}
		if (pendingTransport.Lifecycle.ShouldExpire(Time.time, 120f))
		{
			FinishPending("arrival-timeout", player);
			return;
		}
		if (pendingTransport.Lifecycle.ShouldObserve(Time.time))
		{
			ObserveAndFinish(pendingTransport, player);
			return;
		}
		if (!VehicleAuthority.Ready(pendingTransport.BoatId, out bool denied))
		{
			if (denied) FinishPending("not-authorized", player);
			return;
		}
		bool arrived = !player.IsTeleporting();
		bool areaReady = ZNetScene.instance != null && ZNetScene.instance.IsAreaReady(player.transform.position);
		if (pendingTransport.Lifecycle.CanComplete(arrived, areaReady) && pendingTransport.Lifecycle.TryBeginCompletion())
		{
			CompleteAfterArrival(pendingTransport, player);
		}
	}

	private static void CompleteAfterArrival(PendingBoatTransport pending, Player player)
	{
		float y = player.transform.eulerAngles.y;
		pending.Arrival = player.transform.position;
		if (pending.Measuring) pending.ArrivalAt = Time.time;
		LogVisibilityCheckpoint(pending, "native-arrival", player);
		Ship ship = ResolveBoat(pending);
		BoatPlacementSnapshot boatPlacementSnapshot = pending.PlacementSnapshot ?? ((ship != null) ? CapturePlacementSnapshot(ship) : null);
		pending.SourceWaterlineOffset = boatPlacementSnapshot?.SourceWaterlineOffset;
		Vector3 landing;
		Quaternion landingRotation;
		string placementOutcome;
		bool foundCenterWater;
		int placementTries;
		int boardingAnchorCount;
		string boardingAnchorSource;
		BoatPlacementProbe placementProbe;
		bool flag = TryFindWaterLanding(boatPlacementSnapshot, ship, player, player.transform.position, y, BoatsModule.Policy.ForwardOffset, BoatsModule.Policy.PlacementRadius, out landing, out landingRotation, out placementOutcome, out foundCenterWater, out placementTries, out boardingAnchorCount, out boardingAnchorSource, out placementProbe);
		pending.PlacementTries = placementTries;
		pending.PlacementProbe = placementProbe;
		pending.BoardingAnchorCount = boardingAnchorCount;
		pending.BoardingAnchorSource = boardingAnchorSource;
		pending.ArrivalYaw = y;
		pending.LandingYaw = landingRotation.eulerAngles.y;
		pending.Landing = (flag ? new Vector3?(landing) : ((Vector3?)null));
		pending.LandingWaterSurface = (flag ? new float?(landing.y - pending.SourceWaterlineOffset.GetValueOrDefault()) : ((float?)null));
		pending.HasWater = foundCenterWater;
		ZDO zDO = ((!(ship == null)) ? ship.m_nview?.GetZDO() : ZDOMan.instance?.GetZDO(pending.BoatId));
		bool flag2 = false;
		if (flag && ship != null && ship.m_nview != null && ship.m_nview.IsValid())
		{

			flag2 = ship.m_nview.IsOwner();
		}
		else if (flag && zDO != null)
		{
			flag2 = zDO.IsOwner();
		}
		pending.ArrivalOwnership = flag2;
		BoatArrivalAction boatArrivalAction = BoatArrivalDecision.Select(ship != null, zDO != null, flag2, pending.SourceUnoccupied, ship != null && !HasPlayersAboard(ship));
		pending.MovePath = (flag ? boatArrivalAction.ToString() : placementOutcome);
		pending.Completion = pending.Attempt.Complete(nativeStarted: true, nativeSucceeded: true, flag, boatArrivalAction != BoatArrivalAction.Skip);
		if (pending.Completion.ShouldMoveBoat && zDO != null && zDO.IsOwner() && !Sailing.ShipPhysics.Anchored(zDO))
		{
			pending.MovedTo = MoveBoat(ship, zDO, landing, landingRotation);
			if (pending.Measuring) pending.BoatWriteAt = Time.time;
			LogVisibilityCheckpoint(pending, "boat-write", player);
			pending.WrittenZdo = zDO.GetPosition();
			pending.WrittenTransform = ((ship != null) ? new Vector3?(ship.transform.position) : ((Vector3?)null));
			pending.WriteVerified = Vector3.Distance(pending.WrittenZdo.Value, pending.MovedTo.Value) < 0.1f && (ship == null || Vector3.Distance(pending.WrittenTransform.Value, pending.MovedTo.Value) < 0.1f);
		}
		if (pending.MovedTo.HasValue && pending.WriteVerified)
		{
			pending.Lifecycle.AwaitObservation(Time.time, 0.25f);
			return;
		}
		pending.LeaveBehindReason = BoatLeaveBehindReasonPolicy.Select(flag ? "arrival" : placementOutcome, zDO == null, zDO != null && !flag2, !pending.SourceUnoccupied || (ship != null && HasPlayersAboard(ship)), pending.Completion.ShouldMoveBoat && !pending.WriteVerified);
		FinishPending(pending.Completion.ShouldMoveBoat ? "write-unverified-or-occupied" : (flag ? pending.Completion.Outcome.ToString() : placementOutcome), player);
	}

	private static BoatPlacementSnapshot CapturePlacementSnapshot(Ship boat)
	{
		if (!TryGetHullBounds(boat, out float halfWidth, out float halfLength, out float halfHeight, out float centerY, out HashSet<Collider> _))
		{
			return null;
		}
		string source;
		List<BoatPlacementPoint> boardingAnchors = GetBoardingAnchors(boat, out source);
		float surface;
		float? sourceWaterlineOffset = (TryGetWaterSurfaceHeight(boat.transform.position, 3f, out surface) ? BoatPlacementSearch.GetSourceWaterlineOffset(boat.transform.position.y, surface, centerY, halfHeight) : ((float?)null));
		if (!BoatPlacementSnapshot.TryCreate(halfWidth, halfLength, halfHeight, centerY, boardingAnchors, source, out BoatPlacementSnapshot snapshot, sourceWaterlineOffset))
		{
			return null;
		}
		return snapshot;
	}

	private static bool TryFindWaterLanding(BoatPlacementSnapshot placementSnapshot, Ship liveBoat, Player player, Vector3 arrival, float yaw, float forwardOffset, float radius, out Vector3 landing, out Quaternion landingRotation, out string placementOutcome, out bool foundCenterWater, out int placementTries, out int boardingAnchorCount, out string boardingAnchorSource, out BoatPlacementProbe placementProbe)
	{
		placementTries = 0;
		placementProbe = VehicleModule.Diagnostics.HasValue ? new BoatPlacementProbe() : null;
		boardingAnchorCount = 0;
		boardingAnchorSource = "none";
		if (placementSnapshot == null)
		{
			landing = arrival + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * forwardOffset;
			landingRotation = Quaternion.Euler(0f, yaw, 0f);
			placementOutcome = "hull-geometry-unavailable";
			foundCenterWater = false;
			return false;
		}
		float halfWidth = placementSnapshot.HalfWidth;
		float halfLength = placementSnapshot.HalfLength;
		float halfHeight = placementSnapshot.HalfHeight;
		float hullCenterY = placementSnapshot.HullCenterY;
		float? sourceWaterlineOffset = placementSnapshot.SourceWaterlineOffset;
		HashSet<Collider> ignoredColliders = ((liveBoat != null) ? new HashSet<Collider>(liveBoat.GetComponentsInChildren<Collider>()) : new HashSet<Collider>());
		foundCenterWater = false;
		bool foundObstacle = false;
		bool foundBoatObstacle = false;
		List<(Ship, BoatPlacementPoint, float, float, float)> list = new List<(Ship, BoatPlacementPoint, float, float, float)>();
		foreach (Ship item2 in FindBoats())
		{
			if (!(item2 == null) && !(item2 == liveBoat) && TryGetHullBounds(item2, out float halfWidth2, out float halfLength2, out float _, out float _, out HashSet<Collider> _))
			{
				list.Add((item2, new BoatPlacementPoint(item2.transform.position.x, item2.transform.position.z), item2.transform.eulerAngles.y, halfWidth2, halfLength2));
			}
		}
		Physics.SyncTransforms();
		IReadOnlyList<BoatPlacementPoint> boardingAnchors = placementSnapshot.BoardingAnchors;
		boardingAnchorSource = placementSnapshot.BoardingAnchorSource;
		boardingAnchorCount = boardingAnchors.Count;
		Collider collider = player.GetComponents<Collider>().FirstOrDefault((Collider collider2) => collider2 != null && !collider2.isTrigger);
		float playerHalfExtent = ((collider == null) ? BoatPlacementSearch.GetPlayerProjectedHalfExtent(0f, 0f, yaw) : BoatPlacementSearch.GetPlayerProjectedHalfExtent(collider.bounds.extents.x, collider.bounds.extents.z, yaw));
		Vector3 vector = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
		BoatPlacementPoint center = new BoatPlacementPoint(arrival.x + vector.x * Mathf.Max(1f, forwardOffset), arrival.z + vector.z * Mathf.Max(1f, forwardOffset));
		List<(BoatPlacementPoint, float, float, double, int)> list2 = new List<(BoatPlacementPoint, float, float, double, int)>();
		int num = 0;
		foreach (float item3 in BoatPlacementSearch.CandidateYawsForLadders(arrival.x, arrival.z, center, yaw, boardingAnchors).Take(12))
		{
			float projectedHullHalfExtent = BoatPlacementSearch.GetProjectedHullHalfExtent(halfWidth, halfLength, item3, yaw);
			float preferredCenterDistance = BoatPlacementSearch.GetPreferredCenterDistance(forwardOffset, projectedHullHalfExtent, playerHalfExtent);
			if (!(preferredCenterDistance > radius))
			{
				BoatPlacementPoint boatPlacementPoint = new BoatPlacementPoint(arrival.x + vector.x * preferredCenterDistance, arrival.z + vector.z * preferredCenterDistance);
				double item = ((boardingAnchors.Count == 0) ? ((double)num) : BoatPlacementSearch.GetLadderDistanceSquared(arrival.x, arrival.z, boatPlacementPoint, item3, boardingAnchors));
				list2.Add((boatPlacementPoint, item3, preferredCenterDistance, item, num++));
			}
		}
		list2.Sort(delegate((BoatPlacementPoint Point, float Yaw, float Distance, double LadderDistance, int Order) left, (BoatPlacementPoint Point, float Yaw, float Distance, double LadderDistance, int Order) right)
		{
			int num5 = left.LadderDistance.CompareTo(right.LadderDistance);
			return (num5 == 0) ? left.Order.CompareTo(right.Order) : num5;
		});
		foreach (var item4 in list2)
		{
			placementTries++;
			if (IsClearWaterPose(item4.Item1, item4.Item2, arrival, halfWidth, halfHeight, halfLength, hullCenterY, sourceWaterlineOffset, ignoredColliders, liveBoat, list, placementProbe, ref foundCenterWater, ref foundObstacle, ref foundBoatObstacle, out var waterSurface))
			{
				landing = new Vector3(item4.Item1.X, BoatPlacementSearch.GetLandingRootHeight(waterSurface, sourceWaterlineOffset), item4.Item1.Z);
				landingRotation = Quaternion.Euler(0f, item4.Item2, 0f);
				placementOutcome = "clear-water-landing";
				return true;
			}
		}
		float num2 = ((list2.Count == 0) ? forwardOffset : list2.Min<(BoatPlacementPoint, float, float, double, int)>(((BoatPlacementPoint Point, float Yaw, float Distance, double LadderDistance, int Order) pose) => pose.Distance));
		bool flag = false;
		if (num2 <= radius)
		{
			float num3 = Mathf.Min(radius, Mathf.Max(num2, 20f));
			IEnumerable<(BoatPlacementPoint, bool)> first = from item2 in BoatPlacementSearch.Candidates(arrival.x, arrival.z, yaw, num2, num3 - num2)
				select (point: item2, false);
			if (radius > num3)
			{
				float spacing = Mathf.Max(2f, (radius - num3) / 8f);
				first = first.Concat<(BoatPlacementPoint, bool)>(from item2 in BoatPlacementSearch.Candidates(arrival.x, arrival.z, yaw, num3, radius - num3, spacing).Skip(1)
					select (point: item2, false));
			}
			IEnumerable<(BoatPlacementPoint, bool)> enumerable = from item2 in BoatPlacementSearch.SideCandidates(arrival.x, arrival.z, yaw, num2, num3)
				select (point: item2, true);
			if (radius > num3)
			{
				float spacing2 = Mathf.Max(2f, (radius - num3) / 8f);
				enumerable = enumerable.Concat<(BoatPlacementPoint, bool)>(from item2 in BoatPlacementSearch.SideCandidates(arrival.x, arrival.z, yaw, num3, radius, spacing2).Skip(4)
					select (point: item2, true));
			}
			first = first.Concat(enumerable);
			foreach (var item5 in first)
			{
				BoatPlacementPoint point = item5.Item1;
				float num4 = Vector2.Distance(new Vector2(arrival.x, arrival.z), new Vector2(point.X, point.Z));
				int count = ((num4 <= num3 + 0.001f) ? 8 : 4);
				foreach (float candidateYaw in BoatPlacementSearch.CandidateYawsForLadders(arrival.x, arrival.z, point, yaw, boardingAnchors).Take(count))
				{
					float projectedHullHalfExtent2 = BoatPlacementSearch.GetProjectedHullHalfExtent(halfWidth, halfLength, candidateYaw, yaw);
					float preferredCenterDistance2 = BoatPlacementSearch.GetPreferredCenterDistance(forwardOffset, projectedHullHalfExtent2, playerHalfExtent);
					if (!(num4 + 0.001f < preferredCenterDistance2) && !list2.Any<(BoatPlacementPoint, float, float, double, int)>(((BoatPlacementPoint Point, float Yaw, float Distance, double LadderDistance, int Order) pose) => Mathf.Abs(pose.Point.X - point.X) < 0.001f && Mathf.Abs(pose.Point.Z - point.Z) < 0.001f && Mathf.Abs(pose.Yaw - candidateYaw) < 0.001f))
					{
						if (placementTries >= 1024)
						{
							flag = true;
							break;
						}
						placementTries++;
						if (placementProbe != null && item5.Item2)
						{
							placementProbe.WideFanTries++;
						}
						if (IsClearWaterPose(point, candidateYaw, arrival, halfWidth, halfHeight, halfLength, hullCenterY, sourceWaterlineOffset, ignoredColliders, liveBoat, list, placementProbe, ref foundCenterWater, ref foundObstacle, ref foundBoatObstacle, out var waterSurface2))
						{
							landing = new Vector3(point.X, BoatPlacementSearch.GetLandingRootHeight(waterSurface2, sourceWaterlineOffset), point.Z);
							landingRotation = Quaternion.Euler(0f, candidateYaw, 0f);
							placementOutcome = "clear-water-landing";
							return true;
						}
					}
				}
				if (flag)
				{
					break;
				}
			}
		}
		landing = arrival + vector * Mathf.Min(radius, forwardOffset);
		landingRotation = Quaternion.Euler(0f, yaw, 0f);
		placementOutcome = (flag ? "placement-budget-exhausted" : ((placementTries == 0) ? "outside-placement-radius" : (foundBoatObstacle ? "boat-obstructed-landing" : (foundObstacle ? "obstructed-landing" : "no-water"))));
		return false;
	}

	private static List<BoatPlacementPoint> GetBoardingAnchors(Ship ship, out string source)
	{
		List<BoatPlacementPoint> list = new List<BoatPlacementPoint>();
		Ladder[] componentsInChildren = ship.GetComponentsInChildren<Ladder>(includeInactive: true);
		foreach (Ladder ladder in componentsInChildren)
		{
			if (ladder != null && ladder.gameObject.activeInHierarchy)
			{
				AddBoardingAnchor(ship, ladder.transform, list);
			}
		}
		if (list.Count > 0)
		{
			source = "ladder-component";
			return list;
		}
		Transform[] componentsInChildren2 = ship.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren2)
		{
			if (!(transform == null) && !(transform == ship.transform) && transform.gameObject.activeInHierarchy)
			{
				string name = transform.name;
				if (name.IndexOf("ladder", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("stair", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					AddBoardingAnchor(ship, transform, list);
				}
			}
		}
		if (list.Count > 0)
		{
			source = "named-transform";
			return list;
		}
		if (string.Equals(PrefabName(ship), "Raft", StringComparison.OrdinalIgnoreCase) && ship.m_rudderObject != null)
		{
			AddBoardingAnchor(ship, ship.m_rudderObject.transform, list);
			if (list.Count > 0)
			{
				source = "raft-rudder";
				return list;
			}
		}
		source = "generic-fallback";
		return list;
	}

	private static void AddBoardingAnchor(Ship ship, Transform anchor, List<BoatPlacementPoint> anchors)
	{
		Vector3 vector = ship.transform.InverseTransformPoint(anchor.position);
		if (!WorldRange.Finite(vector.x, vector.z) || vector.x * vector.x + vector.z * vector.z < 0.0625f)
		{
			return;
		}
		foreach (BoatPlacementPoint anchor2 in anchors)
		{
			float num = anchor2.X - vector.x;
			float num2 = anchor2.Z - vector.z;
			if (num * num + num2 * num2 < 0.0625f)
			{
				return;
			}
		}
		anchors.Add(new BoatPlacementPoint(vector.x, vector.z));
	}

	private static bool IsClearWaterPose(BoatPlacementPoint point, float candidateYaw, Vector3 arrival, float halfWidth, float halfHeight, float halfLength, float hullCenterY, float? sourceWaterlineOffset, HashSet<Collider> ignoredColliders, Ship liveBoat, List<(Ship Boat, BoatPlacementPoint Center, float Yaw, float HalfWidth, float HalfLength)> otherBoatFootprints, BoatPlacementProbe placementProbe, ref bool foundCenterWater, ref bool foundObstacle, ref bool foundBoatObstacle, out float waterSurface)
	{
		if (!TryGetWaterSurfaceHeight(new Vector3(point.X, arrival.y, point.Z), 3f, out waterSurface, out var rejection))
		{
			placementProbe?.RecordWaterRejection(rejection);
			return false;
		}
		foundCenterWater = true;
		foreach (var otherBoatFootprint in otherBoatFootprints)
		{
			if (BoatPlacementSearch.FootprintsOverlapOrTooClose(point.X, point.Z, halfWidth, halfLength, candidateYaw, otherBoatFootprint.Center.X, otherBoatFootprint.Center.Z, otherBoatFootprint.HalfWidth, otherBoatFootprint.HalfLength, otherBoatFootprint.Yaw))
			{
				foundBoatObstacle = true;
				if (placementProbe != null)
				{
					placementProbe.BoatFootprint++;
					placementProbe.RecordFirstBlocker("boat-footprint", PrefabName(otherBoatFootprint.Boat), otherBoatFootprint.Boat.transform.position, point, waterSurface, candidateYaw);
				}
				return false;
			}
		}
		if (IsHullClearAt(point, waterSurface, candidateYaw, halfWidth, halfHeight, halfLength, hullCenterY, sourceWaterlineOffset, ignoredColliders, liveBoat, placementProbe, ref foundBoatObstacle))
		{
			return true;
		}
		foundObstacle = true;
		return false;
	}

	private static bool IsHullClearAt(BoatPlacementPoint point, float waterSurface, float yaw, float halfWidth, float halfHeight, float halfLength, float hullCenterY, float? sourceWaterlineOffset, HashSet<Collider> ignoredColliders, Ship liveBoat, BoatPlacementProbe placementProbe, ref bool foundBoatObstacle)
	{
		float num = hullCenterY + sourceWaterlineOffset.GetValueOrDefault();
		float hullClearanceBottomRelativeToWaterline = BoatPlacementSearch.GetHullClearanceBottomRelativeToWaterline(num, halfHeight);
		float num2 = Mathf.Max(num + halfHeight, 0.5f);
		Vector3 center = new Vector3(point.X, waterSurface + (hullClearanceBottomRelativeToWaterline + num2) / 2f, point.Z);
		Vector3 halfExtents = new Vector3(halfWidth + 0.5f, (num2 - hullClearanceBottomRelativeToWaterline) / 2f, halfLength + 0.5f);
		Collider[] array = Physics.OverlapBox(center, halfExtents, Quaternion.Euler(0f, yaw, 0f), -1, QueryTriggerInteraction.Collide);
		foreach (Collider collider in array)
		{
			if (collider == null || ignoredColliders.Contains(collider))
			{
				continue;
			}
			Ship componentInParent = collider.GetComponentInParent<Ship>();
			if (!(componentInParent == liveBoat))
			{
				if (componentInParent != null)
				{
					foundBoatObstacle = true;
					if (placementProbe != null)
					{
						placementProbe.BoatCollider++;
						placementProbe.RecordFirstBlocker("boat-collider", PrefabName(componentInParent), componentInParent.transform.position, point, waterSurface, yaw);
					}
					return false;
				}
				if (!collider.isTrigger && !(collider.GetComponent<WaterVolume>() != null))
				{
					if (placementProbe != null)
					{
						placementProbe.Solid++;
						placementProbe.RecordFirstBlocker("solid", collider.name, collider.bounds.center, point, waterSurface, yaw);
					}
					return false;
				}
			}
		}
		return true;
	}

	private static bool TryGetHullBounds(Ship ship, out float halfWidth, out float halfLength, out float halfHeight, out float centerY, out HashSet<Collider> ownColliders)
	{
		halfWidth = (halfLength = (halfHeight = (centerY = 0f)));
		ownColliders = new HashSet<Collider>();
		if (ship == null)
		{
			return false;
		}
		Collider[] componentsInChildren = ship.GetComponentsInChildren<Collider>();
		float num = float.PositiveInfinity;
		float num2 = float.NegativeInfinity;
		float num3 = float.PositiveInfinity;
		float num4 = float.NegativeInfinity;
		float num5 = float.PositiveInfinity;
		float num6 = float.NegativeInfinity;
		Collider[] array = componentsInChildren;
		foreach (Collider collider in array)
		{
			if (collider == null || collider.isTrigger)
			{
				continue;
			}
			ownColliders.Add(collider);
			Bounds bounds;
			bool flag = TryGetLocalColliderBounds(collider, out bounds);
			if (!flag)
			{
				bounds = collider.bounds;
			}
			for (int j = 0; j <= 1; j++)
			{
				for (int k = 0; k <= 1; k++)
				{
					for (int l = 0; l <= 1; l++)
					{
						Vector3 vector = new Vector3((j == 0) ? bounds.min.x : bounds.max.x, (k == 0) ? bounds.min.y : bounds.max.y, (l == 0) ? bounds.min.z : bounds.max.z);
						Vector3 position = (flag ? collider.transform.TransformPoint(vector) : vector);
						Vector3 vector2 = ship.transform.InverseTransformPoint(position);
						num = Mathf.Min(num, vector2.x);
						num2 = Mathf.Max(num2, vector2.x);
						num3 = Mathf.Min(num3, vector2.y);
						num4 = Mathf.Max(num4, vector2.y);
						num5 = Mathf.Min(num5, vector2.z);
						num6 = Mathf.Max(num6, vector2.z);
					}
				}
			}
		}
		if (ownColliders.Count == 0)
		{
			return false;
		}
		halfWidth = Mathf.Max(0.5f, Mathf.Max(Mathf.Abs(num), Mathf.Abs(num2)));
		halfHeight = Mathf.Max(0.25f, (num4 - num3) / 2f);
		centerY = (num3 + num4) / 2f;
		halfLength = Mathf.Max(0.75f, Mathf.Max(Mathf.Abs(num5), Mathf.Abs(num6)));
		if (BoatPlacementSearch.IsSupportedFootprint(halfWidth, halfLength) && WorldRange.Finite(halfHeight))
		{
			return halfHeight <= 32f;
		}
		return false;
	}

	private static bool TryGetLocalColliderBounds(Collider collider, out Bounds bounds)
	{
		if (!(collider is BoxCollider boxCollider))
		{
			if (!(collider is MeshCollider meshCollider))
			{
				if (collider is SphereCollider sphereCollider)
				{
					float num = Mathf.Abs(sphereCollider.radius) * 2f;
					bounds = new Bounds(sphereCollider.center, new Vector3(num, num, num));
					return true;
				}
				if (collider is CapsuleCollider capsuleCollider)
				{
					float num2 = Mathf.Abs(capsuleCollider.radius);
					float num3 = Mathf.Max(num2, Mathf.Abs(capsuleCollider.height) / 2f);
					Vector3 vector = capsuleCollider.direction switch
					{
						0 => new Vector3(num3, num2, num2),
						1 => new Vector3(num2, num3, num2),
						_ => new Vector3(num2, num2, num3),
					};
					bounds = new Bounds(capsuleCollider.center, vector * 2f);
					return true;
				}
			}
			else if (meshCollider.sharedMesh != null)
			{
				bounds = meshCollider.sharedMesh.bounds;
				return true;
			}
			bounds = default(Bounds);
			return false;
		}
		bounds = new Bounds(boxCollider.center, Abs(boxCollider.size));
		return true;
	}

	private static Vector3 Abs(Vector3 value)
	{
		return new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
	}

	private static void ObserveAndFinish(PendingBoatTransport pending, Player player)
	{
		Ship ship = ResolveBoat(pending);
		ZDO zDO = ((!(ship == null)) ? ship.m_nview?.GetZDO() : ZDOMan.instance?.GetZDO(pending.BoatId));
		ObserveAndWakeOwnedBody(pending, ship);
		LogVisibilityCheckpoint(pending, "follow-up-observation", player, ship, zDO);
		pending.ObservedTransform = ((ship != null) ? new Vector3?(ship.transform.position) : ((Vector3?)null));
		pending.ObservedZdo = zDO?.GetPosition();
		FinishPending((!pending.MovedTo.HasValue || !pending.ObservedZdo.HasValue || !(Vector3.Distance(pending.MovedTo.Value, pending.ObservedZdo.Value) < 0.5f) || (pending.ObservedTransform.HasValue && !(Vector3.Distance(pending.MovedTo.Value, pending.ObservedTransform.Value) < 0.5f))) ? "snapback-or-unobserved" : ((ship == null) ? "owned-record-observed" : "live-observed"), player);
	}

	private static void ObserveAndWakeOwnedBody(PendingBoatTransport pending, Ship liveBoat)
	{
		if (!pending.WriteVerified || pending.MovePath != BoatArrivalAction.MoveOwnedRecord.ToString() || !pending.MovedTo.HasValue || liveBoat == null)
		{
			return;
		}
		Vector3 position = liveBoat.transform.position;
		Vector3 value = pending.MovedTo.Value;
		float num = position.x - value.x;
		float num2 = position.z - value.z;
		if (num * num + num2 * num2 > 2.25f)
		{
			return;
		}
		ZNetView nview = liveBoat.m_nview;
		bool flag = nview != null && nview.IsValid() && nview.IsOwner();
		pending.FollowupBodyOwner = flag;
		if (!flag)
		{
			return;
		}
		Rigidbody body = liveBoat.m_body;
		pending.FollowupBodyPresent = body != null;
		if (!(body == null))
		{
			pending.FollowupBodyIsKinematic = body.isKinematic;
			pending.FollowupBodyWasSleeping = body.IsSleeping();
			pending.FollowupWakeUpRequested = false;
			if (!body.isKinematic && pending.FollowupBodyWasSleeping == true)
			{
				body.WakeUp();
				pending.FollowupWakeUpRequested = true;
			}
			pending.FollowupBodyIsSleepingAfterWake = body.IsSleeping();
		}
	}

	private static void LogVisibilityCheckpoint(PendingBoatTransport pending, string phase, Player player, Ship ship = null, ZDO record = null)
	{
		// The follow-up visibility check controls the arrival message even without diagnostics.
		if (!pending.Measuring && phase != "follow-up-observation") return;
		if (ship == null)
		{
			ship = ResolveBoat(pending);
		}
		if (record == null)
		{
			record = ((!(ship == null)) ? ship.m_nview?.GetZDO() : ZDOMan.instance?.GetZDO(pending.BoatId));
		}
		bool flag = pending.MovedTo.HasValue && ship != null && Vector3.Distance(ship.transform.position, pending.MovedTo.Value) <= 1.5f;
		bool flag2 = pending.MovedTo.HasValue && record != null && Vector3.Distance(record.GetPosition(), pending.MovedTo.Value) <= 1.5f;
		if (phase == "follow-up-observation")
		{
			pending.DestinationInstanceVisibleAtFollowup = flag;
			pending.DestinationZdoAtTargetAtFollowup = flag2;
		}
		if (!pending.Measuring) return;
		pending.ObservationCount++;
		pending.LastDestinationInstanceVisible = flag;
		pending.LastDestinationZdoAtTarget = flag2;
		if (!pending.FirstDestinationInstanceVisibleAt.HasValue && flag)
		{
			pending.FirstDestinationInstanceVisibleAt = Time.time;
		}
		if (!pending.FirstDestinationZdoAtTargetAt.HasValue && flag2)
		{
			pending.FirstDestinationZdoAtTargetAt = Time.time;
		}
		VehicleModule.Diagnostics?.Write(BoatTransportDiagnostics.Checkpoint(pending, phase, player, ship, record));
	}

	private static void FinishPending(string outcome, Player player)
	{
		PendingBoatTransport pendingTransport = _pendingTransport;
		if (pendingTransport != null && pendingTransport.Lifecycle.TryFinish())
		{
			VehicleAuthority.Release(pendingTransport.BoatId);
			_pendingTransport = null;
			if (pendingTransport.Measuring)
			{
				pendingTransport.PlacementProbe ??= new BoatPlacementProbe();
				VehicleModule.Diagnostics?.Write(BoatTransportDiagnostics.Summary(pendingTransport, outcome, player));
			}
			if (pendingTransport.WriteVerified && pendingTransport.MovedTo.HasValue && (pendingTransport.DestinationInstanceVisibleAtFollowup == true || pendingTransport.DestinationZdoAtTargetAtFollowup == true))
			{
				ShowMovedMessage(player);
				if (pendingTransport.Measuring) VehicleModule.Diagnostics?.Write(BoatTransportDiagnostics.BoatDestination(pendingTransport));
			}
			else if (pendingTransport.LeaveBehindReason.HasValue && pendingTransport.Arrival.HasValue && pendingTransport.Lifecycle.NativeSucceeded)
			{
				ShowLeftBehindMessage(player, pendingTransport.LeaveBehindReason.Value);
			}
		}
	}

	private static Ship ResolveBoat(PendingBoatTransport pending)
	{
		if (pending.SourceInstance != null && pending.SourceInstance.m_nview != null && pending.SourceInstance.m_nview.IsValid())
		{
			return pending.SourceInstance;
		}
		GameObject gameObject = ZNetScene.instance?.FindInstance(pending.BoatId);
		if (!(gameObject != null))
		{
			return null;
		}
		return gameObject.GetComponent<Ship>();
	}

	private static Vector3 MoveBoat(Ship ship, ZDO record, Vector3 position, Quaternion rotation)
	{
		record.SetPosition(position);
		record.SetRotation(rotation);
		if (ship != null)
		{
			ship.transform.SetPositionAndRotation(position, rotation);
			if (ship.m_body != null)
			{
				ship.m_body.linearVelocity = Vector3.zero;
				ship.m_body.angularVelocity = Vector3.zero;
			}
		}
		return position;
	}

	private static string PrefabName(Ship ship)
	{
		if (!(ship.m_nview != null))
		{
			return "boat";
		}
		return ship.m_nview.GetPrefabName();
	}

	private static void ShowMovedMessage(Player player)
	{
		if (player != null && player == Player.m_localPlayer && !player.IsDead() && MessageHud.instance != null && Localization.instance != null)
		{
			MessageHud.instance.ShowMessage(MessageHud.MessageType.TopLeft, Loc.T("BoatTransport.Transported_your_boat"));
		}
	}

	private static void ShowLeftBehindMessage(Player player, BoatLeaveBehindReason reason)
	{
		if (!(player == null) && !(player != Player.m_localPlayer) && !player.IsDead() && !(MessageHud.instance == null) && Localization.instance != null)
		{
			MessageHud.instance.ShowMessage(MessageHud.MessageType.Center,
				Loc.T("BoatTransport.leftBehind", BoatLeaveBehindReasonPolicy.ReasonText(reason)));
		}
	}
}
