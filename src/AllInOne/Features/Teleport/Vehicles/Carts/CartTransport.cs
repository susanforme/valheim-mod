// Adapted from OdinPlus TeleportCarts 0.3.0. See Modules.md.
using System;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using AllInOne.Vehicles.Controls;
using AllInOne.Vehicles.Timing;
using AllInOne.Vehicles.Unity;

namespace AllInOne.Vehicles.Carts;

internal static class CartTransport
{
	private readonly struct CartHoverContextKey(Player player, object session, object hover, CartTransitionKind transition, EffectiveCartPolicy policy) : IEquatable<CartHoverContextKey>
	{
		private readonly Player _player = player;

		private readonly object _session = session;

		private readonly object _hover = hover;

		private readonly CartTransitionKind _transition = transition;

		private readonly EffectiveCartPolicy _policy = policy;

		public bool Equals(CartHoverContextKey other)
		{
			if ((object)_player == other._player && _session == other._session && _hover == other._hover && _transition == other._transition)
			{
				return _policy == other._policy;
			}
			return false;
		}
	}

	private struct LandingSearchDiagnostics
	{
		public int Candidates;

		public int MissingFloor;

		public int FloorHeightMismatch;

		public int FootprintFloor;

		public int LowCeiling;

		public int SolidObstruction;

		public int OtherCart;

		public string FirstBlocker;

		public string Summary()
		{
			return $"candidates={Candidates} floorMissing={MissingFloor} floorHeightMismatch={FloorHeightMismatch} " + $"footprintFloor={FootprintFloor} lowCeiling={LowCeiling} solidObstruction={SolidObstruction} " + string.Format("otherCart={0} firstBlocker={1}", OtherCart, FirstBlocker ?? "none");
		}
	}

	private static bool _portalTransition;

	private static bool _dungeonTransition;

	private static Vector3 _portalSourcePosition;

	private static float _portalSourceCapturedAt;

	private static bool _hasPortalSource;

	private static bool _directPortalTransition;

	private static ZDOID? _pendingCartId;

	private static bool _pendingCartAttached;

	private static bool _pendingCartHitchFlag = true;

	private static bool _pendingDetachedHotkey;

	private static int _pendingCartAttempts;

	private static bool _pendingCartUnavailableLogged;

	private static bool _pendingDetachedLandingUnavailableLogged;

	private static bool _pendingRecordWriteUnconfirmedLogged;

	private static bool _pendingCartPlaced;

	private static bool _pendingCartSourceOwnershipCaptured;

	private static CartTransitionKind _pendingCartTransition;

	private static Quaternion _pendingCartRotation;

	private static Vector3 _pendingCartTarget;

	private static Vector3 _pendingCartLocalPosition;

	private static Quaternion _pendingCartLocalRotation;

	private static float _pendingAttachedPlayerPushDistance;

	private static Bounds? _pendingDetachedLocalBounds;

	private static float _pendingStartedAt;

	private static MountCartCapture _pendingMount;

	private static float _pendingMountWaitStartedAt = -1f;

	private static bool _pendingMountRiderPushed;

	private static bool _pendingMountWaitLogged;

	private static int _pendingMountRehitchFailures;

	private static float _pendingRecordMovedAt;

	private static Vector3 _pendingRecordLandingPosition;

	private static Quaternion _pendingRecordLandingRotation;

	private static Vagon _explicitTargetCart;

	private static CartTransitionKind? _dungeonTransitionKind;

	private static readonly TimedContextCache<CartHoverContextKey, CartShortcutTarget> HoverAvailability = new TimedContextCache<CartHoverContextKey, CartShortcutTarget>(0.2);

	private static Vector3? _teleportOrigin;

	private const float DirectPortalSourceLifetimeSeconds = 30f;

	private const float DirectPortalSourceDistance = 10f;

	private const int MaximumPendingCartAttempts = 30;

	private const float MaximumDetachedHotkeyArrivalWaitSeconds = 30f;

	private const float MountCartFloorProbeHeight = 1.5f;

	private const float MountCartFloorProbeDepth = 3f;

	private static int _mountCartFloorMask;

	public static bool HasPendingTransport => _pendingCartId.HasValue;

	public static void ObservePortalEntry(Player player)
	{
		if (!(player == null) && !(player != Player.m_localPlayer))
		{
			_portalSourcePosition = player.transform.position;
			_portalSourceCapturedAt = Time.time;
			_hasPortalSource = true;
			_directPortalTransition = false;
		}
	}

	public static void EnterPortalTransition()
	{
		_portalTransition = true;
		_directPortalTransition = false;
	}

	public static void ExitPortalTransition()
	{
		_portalTransition = false;
		_directPortalTransition = false;
		ClearPortalSource();
	}

	public static void EnterDungeonTransition()
	{
		_dungeonTransition = true;
		_dungeonTransitionKind = ((!IsInBasement()) ? CartTransitionKind.Dungeon : CartTransitionKind.Basement);
	}

	public static void ExitDungeonTransition()
	{
		_dungeonTransition = false;
	}

	public static void ClearDungeonTransition()
	{
		_dungeonTransition = false;
		_dungeonTransitionKind = null;
	}

	public static void SetExplicitTargetCart(Vagon cart)
	{
		_explicitTargetCart = cart;
	}

	public static void ClearExplicitTargetCart()
	{
		_explicitTargetCart = null;
	}

	public static void ClearTargetPortalHotkey(Vagon cart)
	{
		if (_explicitTargetCart == cart)
		{
			_explicitTargetCart = null;
		}
		_teleportOrigin = null;
	}

	public static void PrepareDirectPortalCart(Player player, EffectiveCartPolicy policy)
	{
		_directPortalTransition = _hasPortalSource && Time.time - _portalSourceCapturedAt <= 30f && Vector3.Distance(player.transform.position, _portalSourcePosition) <= 10f;
	}

	public static void EndDirectPortalCart()
	{
		_directPortalTransition = false;
		ClearPortalSource();
	}

	public static void CancelPending()
	{
		_portalTransition = false;
		_dungeonTransition = false;
		_directPortalTransition = false;
		ClearPortalSource();
		if (_pendingCartId.HasValue) VehicleAuthority.Release(_pendingCartId.Value);
		_pendingCartId = null;
		_pendingCartAttached = false;
		_pendingDetachedHotkey = false;
		_pendingCartAttempts = 0;
		_pendingCartUnavailableLogged = false;
		_pendingDetachedLandingUnavailableLogged = false;
		_pendingRecordWriteUnconfirmedLogged = false;
		_pendingCartPlaced = false;
		_pendingCartSourceOwnershipCaptured = false;
		_pendingCartTransition = CartTransitionKind.Portal;
		_dungeonTransitionKind = null;
		_pendingCartRotation = default(Quaternion);
		_pendingCartTarget = default(Vector3);
		_pendingCartLocalPosition = default(Vector3);
		_pendingCartLocalRotation = default(Quaternion);
		_pendingAttachedPlayerPushDistance = 0f;
		_pendingDetachedLocalBounds = null;
		_pendingStartedAt = 0f;
		_pendingMount = null;
		_pendingMountWaitStartedAt = -1f;
		_pendingMountWaitLogged = false;
		_pendingMountRehitchFailures = 0;
		_pendingMountRiderPushed = false;
		_pendingRecordMovedAt = 0f;
		_pendingRecordLandingPosition = default(Vector3);
		_pendingRecordLandingRotation = default(Quaternion);
		_explicitTargetCart = null;
		AllyCartTransport.Cancel();
	}

	public static CartTransitionKind ClassifyCurrentTransition(Player player)
	{
		if (_portalTransition)
		{
			return CartTransitionKind.Portal;
		}
		if (_dungeonTransition)
		{
			CartTransitionKind? dungeonTransitionKind = _dungeonTransitionKind;
			if (!dungeonTransitionKind.HasValue)
			{
				if (!IsInBasement())
				{
					return CartTransitionKind.Dungeon;
				}
				return CartTransitionKind.Basement;
			}
			return dungeonTransitionKind.GetValueOrDefault();
		}
		if (_dungeonTransitionKind.HasValue)
		{
			return _dungeonTransitionKind.Value;
		}
		if (!player.InInterior() && !IsInBasement())
		{
			return CartTransitionKind.Portal;
		}
		return CartTransitionKind.Dungeon;
	}

	public static bool TryGetAttached(Player player, EffectiveCartPolicy policy, out Vagon cart)
	{
		cart = null;
		if (player == null)
		{
			return false;
		}
		float num = policy.SearchRadius * policy.SearchRadius;
		Vector3 position = player.transform.position;
		foreach (Vagon instance in Vagon.m_instances)
		{
			if (instance != null && (instance.transform.position - position).sqrMagnitude <= num && instance.IsAttached(player))
			{
				cart = instance;
				break;
			}
		}
		return cart != null;
	}

	internal static bool IsFreeForHotkey(Vagon cart)
	{
		return CartTransportDecision.IsFreeForHotkey(cart.IsAttached(), cart.m_container != null && cart.m_container.IsInUse());
	}

	public static bool TryGetAttachedOrMountCart(Player player, EffectiveCartPolicy policy, out Vagon cart)
	{
		if (!TryGetAttached(player, policy, out cart))
		{
			return TryGetMountCart(player, policy, out cart);
		}
		return true;
	}

	public static CartShortcutTarget GetShortcutTarget(Player player, EffectiveCartPolicy policy)
	{
		if (TryGetAttachedOrMountCart(player, policy, out Vagon cart))
		{
			return CartShortcutDecision.Select(hasAttachedCart: true, hasNearbyFreeCart: false);
		}
		return CartShortcutDecision.Select(hasAttachedCart: false, TryGetClosestUnattached(player, policy, out cart));
	}

	public static bool TryGetClosestUnattached(Player player, EffectiveCartPolicy policy, out Vagon cart)
	{
		cart = null;
		if (player == null)
		{
			return false;
		}
		if (policy == null)
		{
			return false;
		}
		Vector3 position = player.transform.position;
		float searchRadius = policy.SearchRadius;
		float num = searchRadius * searchRadius;
		float num2 = float.PositiveInfinity;
		Vagon vagon = null;
		foreach (Vagon instance in Vagon.m_instances)
		{
			if (!(instance == null))
			{
				float sqrMagnitude = (instance.transform.position - position).sqrMagnitude;
				if (!(sqrMagnitude > num) && !(sqrMagnitude >= num2) && IsFreeForHotkey(instance))
				{
					num2 = sqrMagnitude;
					vagon = instance;
				}
			}
		}
		cart = vagon;
		return vagon != null;
	}

	public static bool TryGetHotkeyTransition(Player player, out CartTransitionKind kind)
	{
		kind = CartTransitionKind.Portal;
		GameObject hovering = player.m_hovering;
		if (hovering == null)
		{
			return false;
		}
		TeleportWorld componentInParent = hovering.GetComponentInParent<TeleportWorld>();
		if (componentInParent != null && componentInParent.TargetFound())
		{
			kind = CartTransitionKind.Portal;
			return true;
		}
		Teleport componentInParent2 = hovering.GetComponentInParent<Teleport>();
		if (componentInParent2 == null || componentInParent2.m_targetPoint == null)
		{
			return false;
		}
		kind = ((!IsInBasement()) ? CartTransitionKind.Dungeon : CartTransitionKind.Basement);
		return true;
	}

	public static CartTransitionKind GetDungeonHoverTransitionKind()
	{
		if (!IsInBasement())
		{
			return CartTransitionKind.Dungeon;
		}
		return CartTransitionKind.Basement;
	}

	public static bool TryGetTransportCart(Player player, EffectiveCartPolicy policy, out Vagon cart, out bool isAttached)
	{
		if (TryGetAttached(player, policy, out cart))
		{
			isAttached = true;
			return true;
		}
		if (_explicitTargetCart != null && CartTransportDecision.CanUseUnattachedTarget(hasExplicitTarget: true, !IsFreeForHotkey(_explicitTargetCart), Vector3.Distance(_explicitTargetCart.transform.position, player.transform.position) <= policy.SearchRadius))
		{
			cart = _explicitTargetCart;
			isAttached = false;
			return true;
		}
		isAttached = false;
		cart = null;
		return false;
	}

	public static bool TryGetMountCart(Player player, EffectiveCartPolicy policy, out Vagon cart)
	{
		cart = null;
		if (player == null || !policy.MountCartsEnabled)
		{
			return false;
		}
		Character character = player.GetDoodadController()?.GetControlledComponent() as Character;
		if (character == null || character is Player)
		{
			return false;
		}
		float num = policy.SearchRadius * policy.SearchRadius;
		Vector3 position = player.transform.position;
		foreach (Vagon instance in Vagon.m_instances)
		{
			if (!(instance == null) && !((instance.transform.position - position).sqrMagnitude > num))
			{
				Rigidbody rigidbody = ((instance.m_attachJoin != null) ? instance.m_attachJoin.connectedBody : null);
				if (rigidbody != null && rigidbody.GetComponentInParent<Character>() == character)
				{
					cart = instance;
					return true;
				}
			}
		}
		return false;
	}

	public static MountCartCapture CaptureMountCart(Player player, Vagon cart)
	{
		Character character = player.GetDoodadController()?.GetControlledComponent() as Character;
		ConfigurableJoint attachJoin = cart.m_attachJoin;
		if (character == null || attachJoin == null)
		{
			return null;
		}
		Transform transform = character.transform;
		return new MountCartCapture(character.GetZDOID(), transform.position, Quaternion.Inverse(transform.rotation) * (cart.transform.position - transform.position), Quaternion.Inverse(transform.rotation) * cart.transform.rotation, new MountCartJointSettings(attachJoin), cart.m_attachOffset, cart.m_detachDistance, SavedHitchFlag(cart));
	}

	public static bool SavedHitchFlag(Vagon cart)
	{
		if (cart.m_nview != null && cart.m_nview.IsValid())
		{
			return cart.m_nview.GetZDO().GetBool(ZDOVars.s_attachJointHash);
		}
		return false;
	}

	public static bool IsExplicitHotkeyCart(Vagon cart)
	{
		return _explicitTargetCart == cart;
	}

	public static string AppendHoverHint(string baseText, CartTransitionKind transitionKind, object hoverSource)
	{
		if (string.IsNullOrEmpty(baseText))
		{
			HoverAvailability.Clear();
			return baseText;
		}
		Player localPlayer = Player.m_localPlayer;
		EffectiveCartPolicy policy = CartsModule.Policy;
		if (localPlayer == null || policy == null || !CartsModule.IsEnabled || !CartsModule.IsHotkeyConfigured)
		{
			HoverAvailability.Clear();
			return baseText;
		}
		GameObject hovering = localPlayer.m_hovering;
		TeleportWorld teleportWorld = hovering?.GetComponentInParent<TeleportWorld>();
		Teleport teleport = hovering?.GetComponentInParent<Teleport>();
		bool flag = ((transitionKind != CartTransitionKind.Portal) ? (teleport != null && ReferenceEquals(teleport, hoverSource) && teleport.m_targetPoint != null) : (teleportWorld != null && ReferenceEquals(teleportWorld, hoverSource) && teleportWorld.TargetFound()));
		if (localPlayer.IsDead() || !flag || !policy.IsTransitionEnabled(transitionKind, CartsModule.BasementsInstalled) || !ShortcutInputWorkGate.ShouldDiscoverTransport(playerAlive: true, moduleEnabled: true, hotkeyConfigured: true, policy.IsTransitionEnabled(transitionKind, CartsModule.BasementsInstalled), flag, uiAllowsInput: true) || CartShortcutInput.IsUiBlocking())
		{
			HoverAvailability.Clear();
			return baseText;
		}
		CartHoverContextKey key = new CartHoverContextKey(localPlayer, ZNet.instance, hoverSource, transitionKind, policy);
		if (!HoverAvailability.TryGet(key, Time.time, out var value))
		{
			value = GetShortcutTarget(localPlayer, policy);
			HoverAvailability.Store(key, Time.time, value);
		}
		if (value == CartShortcutTarget.None)
		{
			return baseText;
		}
		bool flag2 = value == CartShortcutTarget.Attached;
		string text = FormatHotkey(CartsModule.TeleportCartHotkey);
		string text2 = flag2 ? Loc.T("CartTransport.Teleport_with_attached_cart") : Loc.T("CartTransport.Teleport_with_nearest_cart");
		return baseText + "\n[<color=yellow><b>" + text + "</b></color>] " + text2;
	}

	public static bool IsCurrentShortcutTarget(Player player, Vagon cart, TeleportWorld portal, Teleport dungeon, CartTransitionKind transition)
	{
		if (player == null || cart == null || player.IsDead() || !CartsModule.IsEnabled || !CartsModule.IsHotkeyConfigured || CartShortcutInput.IsUiBlocking() || !CartsModule.Policy.IsTransitionEnabled(transition, CartsModule.BasementsInstalled) || cart.IsAttached(player) || (cart.transform.position - player.transform.position).sqrMagnitude > CartsModule.Policy.SearchRadius * CartsModule.Policy.SearchRadius)
		{
			return false;
		}
		GameObject hovering = player.m_hovering;
		if (transition == CartTransitionKind.Portal)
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

	internal static string FormatHotkey(KeyboardShortcut shortcut)
	{
		return ShortcutHoverText.Format(shortcut, (string token) => (Localization.instance == null) ? token : Localization.instance.Localize(token));
	}

	public static bool CartIsTeleportable(Vagon cart, bool allowAllItems)
	{
		Container componentInChildren = cart.GetComponentInChildren<Container>();
		if ((object)componentInChildren == null)
		{
			return false;
		}
		return VehicleAuthority.CargoAllowed(componentInChildren.m_inventory, allowAllItems);
	}

	public static bool IsWorldTeleportBlocked()
	{
		ZoneSystem instance = ZoneSystem.instance;
		RandEventSystem instance2 = RandEventSystem.instance;
		return CartWorldGate.ShouldBlock(instance != null && instance.GetGlobalKey("noportals"), instance != null && instance.GetGlobalKey("nobossportals"), instance2 != null && instance2.GetBossEvent() != null);
	}

	public static float GetCartHeight(Vagon cart)
	{
		if (cart == null)
		{
			return 2f;
		}
		Collider[] componentsInChildren = cart.GetComponentsInChildren<Collider>();
		if (componentsInChildren == null || componentsInChildren.Length == 0)
		{
			return 2f;
		}
		float num = float.MaxValue;
		float num2 = float.MinValue;
		bool flag = false;
		Collider[] array = componentsInChildren;
		foreach (Collider collider in array)
		{
			if (!(collider == null) && !collider.isTrigger)
			{
				Bounds bounds = collider.bounds;
				if (bounds.min.y < num)
				{
					num = bounds.min.y;
				}
				if (bounds.max.y > num2)
				{
					num2 = bounds.max.y;
				}
				flag = true;
			}
		}
		if (!flag)
		{
			return 2f;
		}
		return Mathf.Max(1f, num2 - num);
	}

	public static bool IsPlacementSafe(Vagon cart, Vector3 targetPosition, Quaternion rotation, out string failureReason)
	{
		failureReason = "";
		if (cart == null)
		{
			failureReason = "Cart reference missing.";
			return false;
		}
		if (!HasVerticalClearance(cart, targetPosition, rotation, CartsModule.Policy, out var availableHeight, out var cartHeight, CartTransitionKind.Portal, useDetachedForwardOffset: true))
		{
			failureReason = string.Format("Insufficient vertical clearance at {0}. Required height: {1:0.##}m, Available: {2:0.##}m.", targetPosition, cartHeight, availableHeight);
			return false;
		}
		Vector3 vector = targetPosition + rotation * Vector3.forward * GetDetachedForwardOffset(cart, rotation, CartsModule.Policy);
		Quaternion quaternion = rotation * Quaternion.Inverse(cart.transform.rotation);
		Collider[] componentsInChildren = cart.GetComponentsInChildren<Collider>();
		foreach (Vagon instance in Vagon.m_instances)
		{
			if (instance == cart || instance == null)
			{
				continue;
			}
			Collider[] componentsInChildren2 = instance.GetComponentsInChildren<Collider>();
			Collider[] array = componentsInChildren;
			foreach (Collider collider in array)
			{
				if (collider == null || collider.isTrigger)
				{
					continue;
				}
				Vector3 firstPosition = vector + quaternion * (collider.transform.position - cart.transform.position);
				Quaternion firstRotation = quaternion * collider.transform.rotation;
				Collider[] array2 = componentsInChildren2;
				foreach (Collider collider2 in array2)
				{
					if (!(collider2 == null) && !collider2.isTrigger && CollidersOverlapAtPose(collider, firstPosition, firstRotation, collider2))
					{
						failureReason = string.Format("Destination is obstructed by another stationary cart ({0}) at {1}.", instance.m_nview?.GetZDO(), instance.transform.position);
						return false;
					}
				}
			}
		}
		failureReason = "OK";
		return true;
	}

	private static bool CollidersOverlapAtPose(Collider first, Vector3 firstPosition, Quaternion firstRotation, Collider second)
	{
		Vector3 direction;
		float distance;
		if (CanComputePenetration(first))
		{
			return Physics.ComputePenetration(first, firstPosition, firstRotation, second, second.transform.position, second.transform.rotation, out direction, out distance);
		}
		if (CanComputePenetration(second))
		{
			return Physics.ComputePenetration(second, second.transform.position, second.transform.rotation, first, firstPosition, firstRotation, out direction, out distance);
		}
		return GetBoundsAtPose(first, firstPosition, firstRotation).Intersects(second.bounds);
	}

	private static bool CanComputePenetration(Collider collider)
	{
		if ((!(collider is BoxCollider) && !(collider is SphereCollider) && !(collider is CapsuleCollider)) || 1 == 0)
		{
			if (collider is MeshCollider meshCollider)
			{
				return meshCollider.convex;
			}
			return false;
		}
		return true;
	}

	private static Bounds GetBoundsAtPose(Collider collider, Vector3 position, Quaternion rotation)
	{
		Bounds bounds = collider.bounds;
		Vector3 center = position + rotation * (bounds.center - collider.transform.position);
		Vector3 extents = bounds.extents;
		Vector3 vector = rotation * Vector3.right;
		Vector3 vector2 = rotation * Vector3.up;
		Vector3 vector3 = rotation * Vector3.forward;
		Vector3 vector4 = new Vector3(Mathf.Abs(vector.x) * extents.x + Mathf.Abs(vector2.x) * extents.y + Mathf.Abs(vector3.x) * extents.z, Mathf.Abs(vector.y) * extents.x + Mathf.Abs(vector2.y) * extents.y + Mathf.Abs(vector3.y) * extents.z, Mathf.Abs(vector.z) * extents.x + Mathf.Abs(vector2.z) * extents.y + Mathf.Abs(vector3.z) * extents.z);
		return new Bounds(center, vector4 * 2f);
	}

	internal static bool HasVerticalClearance(Vagon cart, Vector3 target, Quaternion rotation, EffectiveCartPolicy policy, out float availableHeight, out float cartHeight, CartTransitionKind transition = CartTransitionKind.Portal, bool useDetachedForwardOffset = false)
	{
		cartHeight = GetCartHeight(cart);
		availableHeight = float.MaxValue;
		float num = (useDetachedForwardOffset ? GetDetachedForwardOffset(cart, rotation, policy) : policy.ForwardOffset);
		Vector3 vector = target + rotation * Vector3.forward * num;
		if (!CartPlacementDecision.UsesNativeTargetHeight(transition) && ZoneSystem.instance != null && ZoneSystem.instance.FindFloor(vector, out var height) && Mathf.Abs(height - vector.y) < 10f)
		{
			vector.y = height + 0.1f;
		}
		if (Physics.Raycast(vector + Vector3.up * 0.2f, layerMask: (ZoneSystem.instance != null) ? (ZoneSystem.instance.m_blockRayMask | ZoneSystem.instance.m_solidRayMask) : (-5), direction: Vector3.up, hitInfo: out var hitInfo, maxDistance: 20f, queryTriggerInteraction: QueryTriggerInteraction.Ignore))
		{
			availableHeight = hitInfo.distance + 0.2f;
			if (availableHeight < cartHeight + 0.15f)
			{
				return false;
			}
		}
		return true;
	}

	public static CartPlacementResult Transport(Vagon cart, Vector3 target, Quaternion rotation, EffectiveCartPolicy policy, CartTransitionKind transition = CartTransitionKind.Portal)
	{
		if (!TryClaimOwnedNetworkState(cart, out ZDO zdo) || zdo == null)
		{
			return CartPlacementResult.Failed(cart.transform.position);
		}
		float detachedForwardOffset = GetDetachedForwardOffset(cart, rotation, policy);
		Vector3 vector = target + rotation * Vector3.forward * detachedForwardOffset;
		float height;
		float height2;
		Vector3 normal;
		GameObject go;
		if (CartPlacementDecision.UsesNativeTargetHeight(transition))
		{
			vector.y = target.y + 0.1f;
		}
		else if (ZoneSystem.instance != null && ZoneSystem.instance.FindFloor(vector, out height) && Mathf.Abs(height - vector.y) < 10f)
		{
			vector.y = height + 0.1f;
		}
		else if (ZoneSystem.instance != null && ZoneSystem.instance.GetSolidHeight(vector, out height2, out normal, out go) && Mathf.Abs(height2 - vector.y) < 10f)
		{
			vector.y = height2 + 0.4f;
		}
		else if (ZoneSystem.instance != null)
		{
			float solidHeight = ZoneSystem.instance.GetSolidHeight(vector);
			if (Mathf.Abs(solidHeight - vector.y) < 10f)
			{
				vector.y = solidHeight + 0.4f;
			}
		}
		cart.transform.SetPositionAndRotation(vector, rotation);
		zdo.SetPosition(vector);
		zdo.SetRotation(rotation);
		if (cart.m_body != null)
		{
			cart.m_body.linearVelocity = Vector3.zero;
		}
		return CartPlacementResult.Placed(vector);
	}

	private static float GetDetachedForwardOffset(Vagon cart, Quaternion rotation, EffectiveCartPolicy policy)
	{
		float forwardExtent;
		return CartPlacementDecision.DetachedForwardDistance(policy.ForwardOffset, TryGetProjectedColliderForwardExtent(cart, rotation * Vector3.forward, out forwardExtent) ? forwardExtent : 0f);
	}

	private static bool TryGetProjectedColliderForwardExtent(Vagon cart, Vector3 direction, out float forwardExtent)
	{
		forwardExtent = 0f;
		Collider[] componentsInChildren = cart.GetComponentsInChildren<Collider>();
		if (componentsInChildren == null || componentsInChildren.Length == 0)
		{
			return false;
		}
		Vector3 normalized = direction.normalized;
		float num = float.MinValue;
		float num2 = Vector3.Dot(cart.transform.position, normalized);
		bool flag = false;
		Collider[] array = componentsInChildren;
		foreach (Collider collider in array)
		{
			if (!(collider == null) && !collider.isTrigger)
			{
				Bounds bounds = collider.bounds;
				Vector3 extents = bounds.extents;
				float num3 = Vector3.Dot(bounds.center, normalized);
				float num4 = Mathf.Abs(normalized.x) * extents.x + Mathf.Abs(normalized.y) * extents.y + Mathf.Abs(normalized.z) * extents.z;
				num = Mathf.Max(num, num3 + num4);
				flag = true;
			}
		}
		if (!flag)
		{
			return false;
		}
		forwardExtent = Mathf.Max(0f, num - num2);
		return forwardExtent > 0f;
	}

	public static CartAttachedPose CaptureAttachedPose(Player player, Vagon cart)
	{
		return new CartAttachedPose(Quaternion.Inverse(player.transform.rotation) * (cart.transform.position - player.transform.position), Quaternion.Inverse(player.transform.rotation) * cart.transform.rotation, SavedHitchFlag(cart));
	}

	public static CartPlacementResult PlaceAttachedCart(Vagon cart, Player player, CartAttachedPose pose, float playerPushDistance)
	{
		if (!TryClaimOwnedNetworkState(cart, out ZDO zdo) || zdo == null)
		{
			return CartPlacementResult.Failed(cart.transform.position);
		}
		Vector3 position = player.transform.position;
		Quaternion rotation = player.transform.rotation * pose.LocalRotation;
		Vector3 position2 = position + Vector3.up * 0.4f;
		player.transform.position = position + player.transform.forward * playerPushDistance;
		cart.transform.SetPositionAndRotation(position2, rotation);
		zdo.SetPosition(position2);
		zdo.SetRotation(rotation);
		if (cart.m_body != null)
		{
			cart.m_body.linearVelocity = Vector3.zero;
		}
		return CartPlacementResult.Placed(position2);
	}

	public static bool BeginPendingTransport(Vagon cart, bool isAttached, CartTransitionKind transition, Vector3 target, Quaternion rotation, CartAttachedPose? attachedPose, EffectiveCartPolicy policy, MountCartCapture mount = null)
	{
		ZDO zDO = cart.m_nview?.GetZDO();
		if (zDO == null)
		{
			return false;
		}
		if (_pendingCartId.HasValue) ClearPendingTransport();
		VehicleAuthority.Request(zDO.m_uid, mount == null ? VehicleKind.Cart : VehicleKind.MountCart,
			transition, mount?.PullerId ?? ZDOID.None);
		_pendingCartId = zDO.m_uid;
		_pendingCartAttached = isAttached;
		_pendingCartHitchFlag = attachedPose?.HitchFlag ?? true;
		_pendingDetachedHotkey = mount == null && CartArrivalDecision.ShouldDeferDetachedHotkey(IsExplicitHotkeyCart(cart), isAttached);
		_pendingStartedAt = Time.time;
		_pendingMount = mount;
		_pendingMountWaitStartedAt = -1f;
		_pendingMountWaitLogged = false;
		_pendingMountRehitchFailures = 0;
		_pendingMountRiderPushed = false;
		_pendingRecordMovedAt = 0f;
		_pendingRecordLandingPosition = default(Vector3);
		_pendingRecordLandingRotation = default(Quaternion);
		_pendingCartAttempts = 0;
		_pendingCartUnavailableLogged = false;
		_pendingDetachedLandingUnavailableLogged = false;
		_pendingRecordWriteUnconfirmedLogged = false;
		_pendingCartPlaced = false;
		_pendingCartSourceOwnershipCaptured = false;
		_pendingCartTransition = transition;
		_pendingCartTarget = target;
		_pendingCartRotation = rotation;
		_pendingCartLocalPosition = attachedPose?.LocalPosition ?? default(Vector3);
		_pendingCartLocalRotation = attachedPose?.LocalRotation ?? default(Quaternion);
		_pendingAttachedPlayerPushDistance = policy.ForwardOffset;
		_pendingDetachedLocalBounds = ((_pendingDetachedHotkey && TryCaptureLocalColliderBounds(cart, out var localBounds)) ? new Bounds?(localBounds) : ((Bounds?)null));
		if (isAttached && TryGetProjectedColliderForwardExtent(cart, rotation * Vector3.forward, out var forwardExtent))
		{
			_pendingAttachedPlayerPushDistance += forwardExtent;
		}
		return true;
	}

	public static bool CanContinuePendingTransport(Player player)
	{
		if (!_pendingCartId.HasValue)
		{
			return false;
		}
		if (CartsModule.IsEnabled && !player.IsDead() && CartsModule.Policy.IsTransitionEnabled(_pendingCartTransition, CartsModule.BasementsInstalled))
		{
			var id = _pendingCartId.Value;
			if (!VehicleAuthority.Ready(id, out bool denied))
			{
				if (denied) ClearPendingTransport();
				return false;
			}
			if (!_pendingCartSourceOwnershipCaptured)
			{
				_pendingCartSourceOwnershipCaptured = true;
				var cart = ZNetScene.instance?.FindInstance(id)?.GetComponent<Vagon>();
				if (cart && (_pendingCartAttached || _pendingMount != null)) cart.Detach();
			}
			return true;
		}
		ClearPendingTransport();
		return false;
	}

	public static void ObserveDestinationAreaUnavailable(Player player)
	{
		if (!CartsModule.IsEnabled || player.IsDead() || !CartsModule.Policy.IsTransitionEnabled(_pendingCartTransition, CartsModule.BasementsInstalled))
		{
			ClearPendingTransport();
		}
		else if (_pendingDetachedHotkey && _pendingCartId.HasValue && CartArrivalDecision.ShouldExpireDetachedHotkeyAreaWait(isDetachedHotkey: true, Time.time - _pendingStartedAt, 30f))
		{
			VehicleModule.Diagnostics?.Write($"cart-transition outcome=arrival-area-timeout transition={_pendingCartTransition} {CartTransportDiagnostics.Player(player)} " + $"cartId={_pendingCartId.Value} " + $"waited={30f:0}s");
			ClearPendingTransport();
		}
	}

	public static void PushRiderForMountCart(Player player, EffectiveCartPolicy policy)
	{
		MountCartCapture pendingMount = _pendingMount;
		if (pendingMount != null && !_pendingMountRiderPushed && CartsModule.IsEnabled && !player.IsDead() && policy.IsTransitionEnabled(_pendingCartTransition, CartsModule.BasementsInstalled))
		{
			_pendingMountRiderPushed = true;
			float num = MountCartArrivalDecision.RiderPushDistance(pendingMount.LocalPosition.z);
			if (!(num <= 0f))
			{
				Vector3 position = player.transform.position;
				player.transform.position = position + player.transform.forward * num;
				VehicleModule.Diagnostics?.Write($"cart-transition outcome=mount-cart-rider-pushed transition={_pendingCartTransition} {CartTransportDiagnostics.Player(player)} " + $"distance={num:0.##} nativeArrival={CartTransportDiagnostics.Format(position)}");
			}
		}
	}

	public static void CompleteAfterArrival(Player player, EffectiveCartPolicy policy)
	{
		if (!_pendingCartId.HasValue)
		{
			return;
		}
		if (!CartsModule.IsEnabled || player.IsDead() || !policy.IsTransitionEnabled(_pendingCartTransition, CartsModule.BasementsInstalled))
		{
			ClearPendingTransport();
			return;
		}
		if (_pendingMount != null)
		{
			CompleteMountCartAfterArrival(player, _pendingMount);
			return;
		}
		ZDOID value = _pendingCartId.Value;
		_pendingCartAttempts++;
		bool pendingCartAttached = _pendingCartAttached;
		ZDO zDO = ZDOMan.instance?.GetZDO(value);
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((zDO == null || instance == null) ? null : instance.FindInstance(value));
		Vagon vagon = gameObject?.GetComponent<Vagon>();
		if (CartArrivalDecision.ShouldPlaceOwnedUnloadedDetachedHotkeyCart(_pendingDetachedHotkey, _pendingCartPlaced, vagon != null, zDO != null, zDO?.IsOwner() ?? false, _pendingCartSourceOwnershipCaptured, _pendingDetachedLocalBounds.HasValue) && zDO != null)
		{
			bool captureEvidence = !_pendingDetachedLandingUnavailableLogged && VehicleModule.Diagnostics.HasValue;
			if (TryFindUnloadedDetachedLanding(player, policy, captureEvidence, out var position, out var rotation, out var diagnostics))
			{
				zDO.SetPosition(position);
				zDO.SetRotation(rotation);
				if (Vector3.Distance(zDO.GetPosition(), position) <= 0.05f && Quaternion.Angle(zDO.GetRotation(), rotation) <= 1f)
				{
					_pendingCartPlaced = true;
					_pendingRecordMovedAt = Time.time;
					_pendingRecordLandingPosition = position;
					_pendingRecordLandingRotation = rotation;
					VehicleModule.Diagnostics?.Write(string.Format("cart-transition outcome=record-placed transition={0} {1} cartId={2} attached=False attempt={3} ", new object[4]
					{
						_pendingCartTransition,
						CartTransportDiagnostics.Player(player),
						value,
						_pendingCartAttempts
					}) + "position=" + CartTransportDiagnostics.Format(position) + " nativeTarget=" + CartTransportDiagnostics.Format(_pendingCartTarget) + " liveConfirmed=False");
				}
				else if (!_pendingRecordWriteUnconfirmedLogged && VehicleModule.Diagnostics.HasValue)
				{
					VehicleModule.Diagnostics?.Write($"cart-transition outcome=record-write-unconfirmed transition={_pendingCartTransition} {CartTransportDiagnostics.Player(player)} cartId={value} " + $"attempt={_pendingCartAttempts} requestedPosition={CartTransportDiagnostics.Format(position)} actualPosition={CartTransportDiagnostics.Format(zDO.GetPosition())}");
					_pendingRecordWriteUnconfirmedLogged = true;
				}
			}
			else if (captureEvidence)
			{
				VehicleModule.Diagnostics?.Write($"cart-transition outcome=record-placement-wait transition={_pendingCartTransition} {CartTransportDiagnostics.Player(player)} cartId={value} " + $"attempt={_pendingCartAttempts} reason=no-safe-floor-clearance-or-cart-space liveConfirmed=False " + "search=" + diagnostics.Summary());
				_pendingDetachedLandingUnavailableLogged = true;
			}
		}
		if (CartArrivalDecision.ShouldPlaceOwnedUnloadedAttachedCart(pendingCartAttached, _pendingCartPlaced, vagon != null, zDO != null, _pendingCartSourceOwnershipCaptured) && zDO != null)
		{
			CartPlacementResult cartPlacementResult = PlaceAttachedRecord(zDO, player, new CartAttachedPose(_pendingCartLocalPosition, _pendingCartLocalRotation), _pendingAttachedPlayerPushDistance);
			if (CartArrivalDecision.ShouldMarkPlaced(CartArrivalAction.PlaceAttachedAndRetry, cartPlacementResult.Success))
			{
				_pendingCartPlaced = true;
				VehicleModule.Diagnostics?.Write(string.Format("cart-transition outcome=arrival-target transition={0} {1} cartId={2} attached=True attempt={3} position={4} ", new object[5]
				{
					_pendingCartTransition,
					CartTransportDiagnostics.Player(player),
					value,
					_pendingCartAttempts,
					CartTransportDiagnostics.Format(cartPlacementResult.Position)
				}) + "nativeTarget=" + CartTransportDiagnostics.Format(_pendingCartTarget) + " finalPlayer=" + CartTransportDiagnostics.Format(player.transform.position) + " " + $"rotation={_pendingCartRotation.eulerAngles} finalRotation={player.transform.rotation.eulerAngles} unloadedRecord=True");
			}
			else if (_pendingCartAttempts >= 30)
			{
				VehicleModule.Diagnostics?.Write(string.Format("cart-transition outcome=placement-timeout transition={0} {1} cartId={2} attached=True attempt={3} position={4} ownership=False", new object[5]
				{
					_pendingCartTransition,
					CartTransportDiagnostics.Player(player),
					value,
					_pendingCartAttempts,
					CartTransportDiagnostics.Format(cartPlacementResult.Position)
				}));
				ClearPendingTransport();
			}
			return;
		}
		Vagon vagon2 = vagon;
		bool flag2 = CartArrivalDecision.IsLiveAtRequestedLanding(vagon != null, _pendingDetachedHotkey && _pendingCartPlaced, (vagon == null) ? float.PositiveInfinity : Vector3.Distance(vagon.transform.position, _pendingRecordLandingPosition));
		if (!flag2)
		{
			vagon = null;
		}
		CartArrivalAction cartArrivalAction = CartArrivalDecision.Plan(pendingCartAttached, _pendingCartAttempts, _pendingCartPlaced, vagon != null, verifiedAttached: false, 30);
		if (vagon == null)
		{
			if (!_pendingCartUnavailableLogged && VehicleModule.Diagnostics.HasValue)
			{
				VehicleModule.Diagnostics?.Write($"cart-transition outcome=waiting-for-cart transition={_pendingCartTransition} {CartTransportDiagnostics.Player(player)} cartId={value} " + string.Format("zdoFound={0} zdoLocallyOwned={1} ", zDO != null, (zDO == null) ? "unknown" : zDO.IsOwner().ToString().ToLowerInvariant()) + "sourceOwnershipHeldAfterClaim=" + _pendingCartSourceOwnershipCaptured.ToString().ToLowerInvariant() + " " + string.Format("znetSceneFound={0} liveInstanceFound={1} vagonFound={2} liveAtRequestedLanding={3} ", new object[4]
				{
					instance != null,
					gameObject != null,
					vagon2 != null,
					flag2
				}) + $"attempt={_pendingCartAttempts} waited={Time.time - _pendingStartedAt:0.##}s " + "finalPlayer=" + CartTransportDiagnostics.Format(player.transform.position) + " nativeTarget=" + CartTransportDiagnostics.Format(_pendingCartTarget));
				_pendingCartUnavailableLogged = true;
			}
			if ((_pendingDetachedHotkey && _pendingCartPlaced && Time.time - _pendingRecordMovedAt >= 30f) || ((!_pendingDetachedHotkey || !_pendingCartPlaced) && cartArrivalAction == CartArrivalAction.Timeout))
			{
				if (VehicleModule.Diagnostics is { } timeoutLog)
				{
					bool flag3 = _pendingDetachedHotkey && _pendingCartPlaced && zDO != null && Vector3.Distance(zDO.GetPosition(), _pendingRecordLandingPosition) <= 0.05f && Quaternion.Angle(zDO.GetRotation(), _pendingRecordLandingRotation) <= 1f;
					string text = ((!_pendingDetachedHotkey || !_pendingCartPlaced) ? (_pendingRecordWriteUnconfirmedLogged ? "record-write-timeout" : (_pendingDetachedLandingUnavailableLogged ? "record-placement-timeout" : (_pendingCartPlaced ? "reattach-timeout" : "cart-not-loaded"))) : (flag3 ? "record-moved-unconfirmed" : "record-move-lost"));
					timeoutLog.Write(string.Format("cart-transition outcome={0} transition={1} {2} cartId={3} ", new object[4]
					{
						text,
						_pendingCartTransition,
						CartTransportDiagnostics.Player(player),
						value
					}) + string.Format("zdoFound={0} zdoLocallyOwned={1} ", zDO != null, (zDO == null) ? "unknown" : zDO.IsOwner().ToString().ToLowerInvariant()) + "sourceOwnershipHeldAfterClaim=" + _pendingCartSourceOwnershipCaptured.ToString().ToLowerInvariant() + " " + string.Format("znetSceneFound={0} liveInstanceFound={1} vagonFound={2} liveAtRequestedLanding={3} ", new object[4]
					{
						instance != null,
						gameObject != null,
						vagon2 != null,
						flag2
					}) + string.Format("recordPoseMatches={0} recordPosition={1} ", flag3, (zDO == null) ? "unknown" : CartTransportDiagnostics.Format(zDO.GetPosition())) + "requestedPosition=" + CartTransportDiagnostics.Format(_pendingRecordLandingPosition) + " " + string.Format("recordRotation={0} requestedRotation={1} ", (zDO == null) ? "unknown" : zDO.GetRotation().eulerAngles.ToString(), _pendingRecordLandingRotation.eulerAngles) + $"attempts={_pendingCartAttempts} waited={Time.time - _pendingStartedAt:0.##}s " + "finalPlayer=" + CartTransportDiagnostics.Format(player.transform.position) + " nativeTarget=" + CartTransportDiagnostics.Format(_pendingCartTarget));
				}
				ClearPendingTransport();
			}
			return;
		}
		if (_pendingDetachedHotkey && _pendingCartPlaced)
		{
			VehicleModule.Diagnostics?.Write(CartTransportDiagnostics.Event(player, _pendingCartTransition, "record-loaded", vagon, false, _pendingCartAttempts, vagon.transform.position) + " liveConfirmed=True");
			ClearPendingTransport();
			return;
		}
		Vector3 position2 = vagon.transform.position;
		bool flag4 = pendingCartAttached && vagon.IsAttached(player);
		CartArrivalAction cartArrivalAction2 = CartArrivalDecision.Plan(pendingCartAttached, _pendingCartAttempts, _pendingCartPlaced, cartFound: true, flag4, 30);
		if ((uint)(cartArrivalAction2 - 1) <= 1u)
		{
			if (pendingCartAttached)
			{
				CartPlacementResult cartPlacementResult2 = PlaceAttachedCart(vagon, player, new CartAttachedPose(_pendingCartLocalPosition, _pendingCartLocalRotation), _pendingAttachedPlayerPushDistance);
				position2 = cartPlacementResult2.Position;
				_pendingCartPlaced = CartArrivalDecision.ShouldMarkPlaced(cartArrivalAction2, cartPlacementResult2.Success);
			}
			else
			{
				CartPlacementResult cartPlacementResult3 = (_pendingDetachedHotkey ? TransportDetachedHotkeyAfterArrival(vagon, player, policy, _pendingCartTransition) : Transport(vagon, player.transform.position, player.transform.rotation, policy, _pendingCartTransition));
				position2 = cartPlacementResult3.Position;
				_pendingCartPlaced = CartArrivalDecision.ShouldMarkPlaced(cartArrivalAction2, cartPlacementResult3.Success);
			}
			VehicleModule.Diagnostics?.Write(CartTransportDiagnostics.Event(player, _pendingCartTransition, "arrival-target", vagon, pendingCartAttached, _pendingCartAttempts, position2) + " nativeTarget=" + CartTransportDiagnostics.Format(_pendingCartTarget) + " finalPlayer=" + CartTransportDiagnostics.Format(player.transform.position) + " " + string.Format("rotation={0} finalRotation={1} offset={2:0.##} placed={3}", new object[4]
			{
				_pendingCartRotation.eulerAngles,
				player.transform.rotation.eulerAngles,
				policy.ForwardOffset,
				_pendingCartPlaced
			}));
			if (!_pendingCartPlaced)
			{
				if (_pendingCartAttempts >= 30)
				{
					VehicleModule.Diagnostics?.Write(CartTransportDiagnostics.Event(player, _pendingCartTransition, "placement-timeout", vagon, pendingCartAttached, _pendingCartAttempts, position2) + " ownership=False finalPlayer=" + CartTransportDiagnostics.Format(player.transform.position));
					ClearPendingTransport();
				}
				return;
			}
			if (!pendingCartAttached)
			{
				VehicleModule.Diagnostics?.Write(CartTransportDiagnostics.Event(player, _pendingCartTransition, "placed", vagon, false, _pendingCartAttempts, position2));
				ClearPendingTransport();
				return;
			}
		}
		bool flag5 = (uint)(cartArrivalAction2 - 2) <= 1u;
		if (flag5 && vagon.CanAttach(player.gameObject))
		{
			vagon.AttachTo(player.gameObject);
			flag4 = vagon.IsAttached(player);
			if (flag4 && !_pendingCartHitchFlag)
			{
				vagon.m_nview.GetZDO().Set(ZDOVars.s_attachJointHash, value: false);
			}
		}
		switch (CartArrivalDecision.FinishAttachedRetry(flag4, _pendingCartAttempts, 30))
		{
		case CartArrivalAction.CompleteAttached:
			VehicleModule.Diagnostics?.Write(CartTransportDiagnostics.Event(player, _pendingCartTransition, "reattached", vagon, true, _pendingCartAttempts, vagon.transform.position) + " verifiedAttached=True finalPlayer=" + CartTransportDiagnostics.Format(player.transform.position));
			ClearPendingTransport();
			break;
		case CartArrivalAction.Timeout:
			VehicleModule.Diagnostics?.Write(CartTransportDiagnostics.Event(player, _pendingCartTransition, "reattach-timeout", vagon, true, _pendingCartAttempts, vagon.transform.position) + " verifiedAttached=False finalPlayer=" + CartTransportDiagnostics.Format(player.transform.position));
			ClearPendingTransport();
			break;
		}
	}

	private static void CompleteMountCartAfterArrival(Player player, MountCartCapture mount)
	{
		if (_pendingMountWaitStartedAt < 0f)
		{
			_pendingMountWaitStartedAt = Time.time;
		}
		ZDOID value = _pendingCartId.Value;
		_pendingCartAttempts++;
		float num = Time.time - _pendingMountWaitStartedAt;
		ZNetScene instance = ZNetScene.instance;
		ZDO zDO = ZDOMan.instance?.GetZDO(value);
		Vagon vagon = instance?.FindInstance(value)?.GetComponent<Vagon>();
		Character character = instance?.FindInstance(mount.PullerId)?.GetComponent<Character>();
		bool flag = character != null;
		bool flag2 = flag && character.m_nview != null && character.m_nview.IsValid();
		Vector3 position = player.transform.position;
		float num2 = float.PositiveInfinity;
		float horizontalDistanceToPlayer = float.PositiveInfinity;
		float distanceFromSource = 0f;
		if (flag)
		{
			Vector3 position2 = character.transform.position;
			num2 = Vector3.Distance(position2, position);
			horizontalDistanceToPlayer = Vector2.Distance(new Vector2(position2.x, position2.z), new Vector2(position.x, position.z));
			distanceFromSource = Vector3.Distance(position2, mount.PullerSourcePosition);
		}
		bool flag3 = MountCartArrivalDecision.IsPullerReady(flag, flag2, horizontalDistanceToPlayer, distanceFromSource, Vector3.Distance(mount.PullerSourcePosition, position));
		switch (MountCartArrivalDecision.Plan(flag3, num, 10f, vagon != null, zDO?.IsOwner() ?? false, _pendingCartPlaced, _pendingMountRehitchFailures))
		{
		case MountCartArrivalAction.Wait:
			if (!_pendingMountWaitLogged && VehicleModule.Diagnostics.HasValue)
			{
				_pendingMountWaitLogged = true;
				VehicleModule.Diagnostics?.Write($"cart-transition outcome=mount-cart-waiting transition={_pendingCartTransition} {CartTransportDiagnostics.Player(player)} cartId={value} " + string.Format("pullerId={0} pullerLoaded={1} pullerValid={2} cartLoaded={3}", new object[4]
				{
					mount.PullerId,
					flag,
					flag2,
					vagon != null
				}));
			}
			return;
		case MountCartArrivalAction.GiveUp:
		{
			string text = ((!flag3) ? "mount-cart-puller-missing" : ((vagon == null) ? "mount-cart-cart-missing" : "mount-cart-rehitch-timeout"));
			if (vagon != null && vagon.m_attachJoin != null && (!(character != null) || !vagon.IsAttached(character)))
			{
				vagon.Detach();
			}
			VehicleModule.Diagnostics?.Write(string.Format("cart-transition outcome={0} transition={1} {2} cartId={3} ", new object[4]
			{
				text,
				_pendingCartTransition,
				CartTransportDiagnostics.Player(player),
				value
			}) + string.Format("pullerId={0} pullerLoaded={1} pullerDistance={2:0.#} cartLoaded={3} ", new object[4]
			{
				mount.PullerId,
				flag,
				num2,
				vagon != null
			}) + $"waited={num:0.#}s recordMoved={_pendingCartPlaced} rehitchFailures={_pendingMountRehitchFailures}");
			ClearPendingTransport();
			return;
		}
		case MountCartArrivalAction.PlaceRecord:
		{
			Vector3 position3 = SnapMountCartToFloor(character.transform.position + character.transform.rotation * mount.LocalPosition);
			zDO.SetPosition(position3);
			zDO.SetRotation(MountCartRotation(character.transform.rotation, mount));
			_pendingCartPlaced = true;
			VehicleModule.Diagnostics?.Write($"cart-transition outcome=mount-cart-record-placed transition={_pendingCartTransition} {CartTransportDiagnostics.Player(player)} cartId={value} " + "position=" + CartTransportDiagnostics.Format(position3) + " liveConfirmed=False");
			return;
		}
		}
		Vagon vagon2 = vagon;
		Character character2 = character;
		if (!TryClaimOwnedNetworkState(vagon2, out ZDO zdo) || zdo == null)
		{
			_pendingMountRehitchFailures++;
			return;
		}
		Vector3 position4 = SnapMountCartToFloor(character2.transform.position + character2.transform.rotation * mount.LocalPosition);
		Quaternion rotation = MountCartRotation(character2.transform.rotation, mount);
		vagon2.transform.SetPositionAndRotation(position4, rotation);
		Physics.SyncTransforms();
		zdo.SetPosition(position4);
		zdo.SetRotation(rotation);
		if (vagon2.m_body != null)
		{
			vagon2.m_body.linearVelocity = Vector3.zero;
			vagon2.m_body.angularVelocity = Vector3.zero;
		}
		_pendingCartPlaced = true;
		if (!vagon2.IsAttached(character2))
		{
			TryRehitchMountCart(vagon2, character2, mount);
		}
		if (vagon2.IsAttached(character2))
		{
			VehicleModule.Diagnostics?.Write(CartTransportDiagnostics.Event(player, _pendingCartTransition, "reattached-to-mount", vagon2, true, _pendingCartAttempts, vagon2.transform.position) + " " + $"pullerId={mount.PullerId} verifiedAttached=True");
			ClearPendingTransport();
		}
		else
		{
			_pendingMountRehitchFailures++;
		}
	}

	internal static Quaternion MountCartRotation(Quaternion pullerRotation, MountCartCapture mount)
	{
		return Quaternion.Euler(0f, (pullerRotation * mount.LocalRotation).eulerAngles.y, 0f);
	}

	internal static Vector3 SnapPullerToFloor(Vector3 pose)
	{
		if (_mountCartFloorMask == 0)
		{
			_mountCartFloorMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
		}
		if (!Physics.Raycast(pose + Vector3.up * 1.5f, Vector3.down, out var hitInfo, 4.5f, _mountCartFloorMask, QueryTriggerInteraction.Ignore))
		{
			return pose;
		}
		return new Vector3(pose.x, hitInfo.point.y + 0.05f, pose.z);
	}

	internal static Vector3 SnapMountCartToFloor(Vector3 pose)
	{
		if (_mountCartFloorMask == 0)
		{
			_mountCartFloorMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
		}
		if (Physics.Raycast(pose + Vector3.up * 1.5f, Vector3.down, out var hitInfo, 4.5f, _mountCartFloorMask, QueryTriggerInteraction.Ignore))
		{
			return new Vector3(pose.x, hitInfo.point.y + 0.4f, pose.z);
		}
		return pose + Vector3.up * 0.4f;
	}

	internal static bool TryRehitchMountCart(Vagon cart, Character puller, MountCartCapture mount)
	{
		Rigidbody rigidbody = ((puller.m_body != null) ? puller.m_body : puller.GetComponent<Rigidbody>());
		ZDO zDO = cart.m_nview?.GetZDO();
		if (rigidbody == null || zDO == null)
		{
			return false;
		}
		cart.m_attachOffset = mount.AttachOffset;
		cart.m_detachDistance = mount.DetachDistance;
		if (cart.m_attachJoin != null)
		{
			UnityEngine.Object.Destroy(cart.m_attachJoin);
			cart.m_attachJoin = null;
		}
		ConfigurableJoint configurableJoint = cart.gameObject.AddComponent<ConfigurableJoint>();
		mount.Joint.ApplyTo(configurableJoint);
		configurableJoint.connectedBody = rigidbody;
		cart.m_attachJoin = configurableJoint;
		cart.m_attachedObject = puller.gameObject;
		zDO.Set(ZDOVars.s_attachJointHash, mount.HitchFlag);
		return true;
	}

	private static void ClearPendingTransport()
	{
		if (_pendingCartId.HasValue) VehicleAuthority.Release(_pendingCartId.Value);
		_pendingCartId = null;
		_pendingCartAttached = false;
		_pendingDetachedHotkey = false;
		_pendingCartAttempts = 0;
		_pendingCartUnavailableLogged = false;
		_pendingDetachedLandingUnavailableLogged = false;
		_pendingRecordWriteUnconfirmedLogged = false;
		_pendingCartPlaced = false;
		_pendingCartSourceOwnershipCaptured = false;
		_pendingCartTransition = CartTransitionKind.Portal;
		_pendingCartRotation = default(Quaternion);
		_pendingCartTarget = default(Vector3);
		_pendingCartLocalPosition = default(Vector3);
		_pendingCartLocalRotation = default(Quaternion);
		_pendingAttachedPlayerPushDistance = 0f;
		_pendingDetachedLocalBounds = null;
		_pendingStartedAt = 0f;
		_pendingMount = null;
		_pendingMountWaitStartedAt = -1f;
		_pendingMountWaitLogged = false;
		_pendingMountRehitchFailures = 0;
		_pendingMountRiderPushed = false;
		_pendingRecordMovedAt = 0f;
		_pendingRecordLandingPosition = default(Vector3);
		_pendingRecordLandingRotation = default(Quaternion);
	}

	private static CartPlacementResult TransportDetachedHotkeyAfterArrival(Vagon cart, Player player, EffectiveCartPolicy policy, CartTransitionKind transition)
	{
		float[] array = new float[7] { 0f, -25f, 25f, -50f, 50f, -80f, 80f };
		float[] array2 = new float[4] { 0f, 2f, 4f, 6f };
		foreach (float num in array2)
		{
			float[] array3 = array;
			for (int j = 0; j < array3.Length; j++)
			{
				Quaternion quaternion = Quaternion.AngleAxis(array3[j], Vector3.up) * player.transform.rotation;
				Vector3 vector = player.transform.position + quaternion * Vector3.forward * num;
				if (HasArrivalFloor(cart, vector, quaternion, policy) && IsPlacementSafe(cart, vector, quaternion, out string _))
				{
					CartPlacementResult result = Transport(cart, vector, quaternion, policy);
					if (result.Success)
					{
						return result;
					}
				}
			}
		}
		return Transport(cart, player.transform.position, player.transform.rotation, policy, transition);
	}

	private static bool TryCaptureLocalColliderBounds(Vagon cart, out Bounds localBounds)
	{
		localBounds = default(Bounds);
		bool flag = false;
		Quaternion quaternion = Quaternion.Inverse(cart.transform.rotation);
		Vector3 position = cart.transform.position;
		Collider[] componentsInChildren = cart.GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			if (collider == null || collider.isTrigger)
			{
				continue;
			}
			Bounds bounds = collider.bounds;
			for (int j = -1; j <= 1; j += 2)
			{
				for (int k = -1; k <= 1; k += 2)
				{
					for (int l = -1; l <= 1; l += 2)
					{
						Vector3 vector = bounds.center + Vector3.Scale(bounds.extents, new Vector3(j, k, l));
						Vector3 vector2 = quaternion * (vector - position);
						if (!flag)
						{
							localBounds = new Bounds(vector2, Vector3.zero);
							flag = true;
						}
						else
						{
							localBounds.Encapsulate(vector2);
						}
					}
				}
			}
		}
		return flag;
	}

	private static bool TryFindUnloadedDetachedLanding(Player player, EffectiveCartPolicy policy, bool collectDiagnostics, out Vector3 position, out Quaternion rotation, out LandingSearchDiagnostics diagnostics)
	{
		position = default(Vector3);
		rotation = default(Quaternion);
		diagnostics = default(LandingSearchDiagnostics);
		if (!_pendingDetachedLocalBounds.HasValue)
		{
			if (collectDiagnostics)
			{
				diagnostics.FirstBlocker = "source-bounds-unavailable";
			}
			return false;
		}
		if (ZoneSystem.instance == null)
		{
			if (collectDiagnostics)
			{
				diagnostics.FirstBlocker = "zone-system-unavailable";
			}
			return false;
		}
		Bounds value = _pendingDetachedLocalBounds.Value;
		float num = CartPlacementDecision.DetachedForwardDistance(policy.ForwardOffset, Mathf.Max(0f, value.center.z + value.extents.z));
		float num2 = Mathf.Max(1f, value.size.y);
		float[] array = new float[7] { 0f, -25f, 25f, -50f, 50f, -80f, 80f };
		float[] array2 = new float[4] { 0f, 2f, 4f, 6f };
		foreach (float num3 in array2)
		{
			float[] array3 = array;
			for (int j = 0; j < array3.Length; j++)
			{
				Quaternion quaternion = Quaternion.AngleAxis(array3[j], Vector3.up) * player.transform.rotation;
				Vector3 vector = player.transform.position + quaternion * Vector3.forward * (num3 + num);
				if (collectDiagnostics)
				{
					diagnostics.Candidates++;
				}
				if (!ZoneSystem.instance.FindFloor(vector, out var height))
				{
					if (collectDiagnostics)
					{
						diagnostics.MissingFloor++;
						ref string firstBlocker = ref diagnostics.FirstBlocker;
						if (firstBlocker == null)
						{
							firstBlocker = "floor-missing@" + CartTransportDiagnostics.Format(vector);
						}
					}
					continue;
				}
				if (Mathf.Abs(height - vector.y) >= 10f)
				{
					if (collectDiagnostics)
					{
						diagnostics.FloorHeightMismatch++;
						ref string firstBlocker = ref diagnostics.FirstBlocker;
						if (firstBlocker == null)
						{
							firstBlocker = $"floor-height-mismatch@{CartTransportDiagnostics.Format(vector)}:floorY={height:0.##}";
						}
					}
					continue;
				}
				vector.y = height + 0.1f;
				if (!HasUnloadedFootprintFloor(value, vector, quaternion, height))
				{
					if (collectDiagnostics)
					{
						diagnostics.FootprintFloor++;
						ref string firstBlocker = ref diagnostics.FirstBlocker;
						if (firstBlocker == null)
						{
							firstBlocker = "footprint-floor@" + CartTransportDiagnostics.Format(vector);
						}
					}
					continue;
				}
				int num4 = ZoneSystem.instance.m_blockRayMask | ZoneSystem.instance.m_solidRayMask;
				if (Physics.Raycast(vector + Vector3.up * 0.2f, Vector3.up, out var hitInfo, 20f, num4, QueryTriggerInteraction.Ignore) && hitInfo.distance + 0.2f < num2 + 0.15f)
				{
					if (collectDiagnostics)
					{
						diagnostics.LowCeiling++;
						ref string firstBlocker = ref diagnostics.FirstBlocker;
						if (firstBlocker == null)
						{
							firstBlocker = $"low-ceiling@{CartTransportDiagnostics.Format(vector)}:clearance={hitInfo.distance + 0.2f:0.##}:height={num2:0.##}";
						}
					}
					continue;
				}
				Bounds proposed = RotateLocalBounds(value, vector, quaternion);
				if (HasUnloadedSolidObstruction(player, proposed, height, num4, out Collider obstruction))
				{
					if (collectDiagnostics)
					{
						diagnostics.SolidObstruction++;
						ref string firstBlocker = ref diagnostics.FirstBlocker;
						if (firstBlocker == null)
						{
							firstBlocker = "solid-obstruction@" + CartTransportDiagnostics.Format(vector) + ":collider=" + obstruction?.name + ":type=" + obstruction?.GetType().Name;
						}
					}
					continue;
				}
				bool flag = false;
				ZDOID? zDOID = null;
				foreach (Vagon instance in Vagon.m_instances)
				{
					if (instance == null || instance.m_nview?.GetZDO()?.m_uid == _pendingCartId)
					{
						continue;
					}
					Collider[] componentsInChildren = instance.GetComponentsInChildren<Collider>();
					foreach (Collider collider in componentsInChildren)
					{
						if (collider != null && !collider.isTrigger && proposed.Intersects(collider.bounds))
						{
							flag = true;
							if (collectDiagnostics && diagnostics.FirstBlocker == null)
							{
								zDOID = instance.m_nview?.GetZDO()?.m_uid;
							}
							break;
						}
					}
					if (flag)
					{
						break;
					}
				}
				if (flag)
				{
					if (collectDiagnostics)
					{
						diagnostics.OtherCart++;
						ref string firstBlocker = ref diagnostics.FirstBlocker;
						if (firstBlocker == null)
						{
							firstBlocker = "other-cart@" + CartTransportDiagnostics.Format(vector) + ":cartId=" + (zDOID?.ToString() ?? "unknown");
						}
					}
					continue;
				}
				position = vector;
				rotation = quaternion;
				return true;
			}
		}
		return false;
	}

	private static bool HasUnloadedFootprintFloor(Bounds bounds, Vector3 position, Quaternion rotation, float pivotFloorHeight)
	{
		if (ZoneSystem.instance == null)
		{
			return false;
		}
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = -1; j <= 1; j += 2)
			{
				Vector3 vector = new Vector3(bounds.center.x + bounds.extents.x * (float)i, 0f, bounds.center.z + bounds.extents.z * (float)j);
				Vector3 p = position + rotation * vector;
				if (!ZoneSystem.instance.FindFloor(p, out var height) || !CartArrivalDecision.IsFootprintFloorAcceptable(pivotFloorHeight, height))
				{
					return false;
				}
			}
		}
		return true;
	}

	private static bool HasUnloadedSolidObstruction(Player player, Bounds proposed, float floorHeight, int mask, out Collider obstruction)
	{
		obstruction = null;
		Collider[] array = Physics.OverlapBox(proposed.center, proposed.extents, Quaternion.identity, mask, QueryTriggerInteraction.Ignore);
		foreach (Collider collider in array)
		{
			if (!(collider == null) && !collider.isTrigger && !(collider.GetType().Name == "TerrainCollider") && !(collider.GetComponentInParent<Player>() == player) && !(collider.GetComponentInParent<Vagon>() != null) && !(collider.bounds.max.y <= floorHeight + 0.25f))
			{
				obstruction = collider;
				return true;
			}
		}
		return false;
	}

	private static Bounds RotateLocalBounds(Bounds local, Vector3 position, Quaternion rotation)
	{
		Bounds result = default(Bounds);
		bool flag = false;
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = -1; j <= 1; j += 2)
			{
				for (int k = -1; k <= 1; k += 2)
				{
					Vector3 vector = position + rotation * (local.center + Vector3.Scale(local.extents, new Vector3(i, j, k)));
					if (!flag)
					{
						result = new Bounds(vector, Vector3.zero);
						flag = true;
					}
					else
					{
						result.Encapsulate(vector);
					}
				}
			}
		}
		return result;
	}

	private static bool HasArrivalFloor(Vagon cart, Vector3 arrival, Quaternion rotation, EffectiveCartPolicy policy)
	{
		if (ZoneSystem.instance == null)
		{
			return false;
		}
		float forwardExtent;
		float projectedCartExtent = (TryGetProjectedColliderForwardExtent(cart, rotation * Vector3.forward, out forwardExtent) ? forwardExtent : 0f);
		float num = CartPlacementDecision.DetachedForwardDistance(policy.ForwardOffset, projectedCartExtent);
		Vector3 p = arrival + rotation * Vector3.forward * num;
		if (ZoneSystem.instance.FindFloor(p, out var height))
		{
			return Mathf.Abs(height - p.y) < 10f;
		}
		return false;
	}

	private static void ClearPortalSource()
	{
		_hasPortalSource = false;
		_portalSourcePosition = default(Vector3);
		_portalSourceCapturedAt = 0f;
	}

	private static bool IsInBasement()
	{
		if (CartsModule.BasementsInstalled && EnvMan.instance != null)
		{
			return CartEnvironmentDecision.IsBasement(EnvMan.instance.GetCurrentEnvironment().m_name);
		}
		return false;
	}

	internal static bool TryClaimOwnedNetworkState(Vagon cart, out ZDO zdo)
	{
		zdo = cart.m_nview?.GetZDO();
		if (cart.m_nview == null || zdo == null)
		{
			return false;
		}
		return VehicleAuthority.Ready(zdo.m_uid, out _) && cart.m_nview.IsOwner();
	}

	private static CartPlacementResult PlaceAttachedRecord(ZDO zdo, Player player, CartAttachedPose pose, float playerPushDistance)
	{
		if (!zdo.IsOwner())
		{
			return CartPlacementResult.Failed(zdo.GetPosition());
		}
		Vector3 position = player.transform.position;
		Quaternion rotation = player.transform.rotation * pose.LocalRotation;
		Vector3 position2 = position + Vector3.up * 0.4f;
		player.transform.position = position + player.transform.forward * playerPushDistance;
		zdo.SetPosition(position2);
		zdo.SetRotation(rotation);
		return CartPlacementResult.Placed(position2);
	}

	public static void SetTeleportOrigin(Vector3 origin)
	{
		_teleportOrigin = origin;
	}

	public static bool HasTeleported(Vagon cart)
	{
		if (!_teleportOrigin.HasValue)
		{
			return false;
		}
		return (cart.transform.position - _teleportOrigin.Value).sqrMagnitude > 0.01f;
	}
}
