// Adapted from OdinPlus TeleportCreatures 0.4.0. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using AllInOne;

namespace TeleportCreatures;

internal static class MountTransport
{
	private sealed class ActiveMount
	{
		public float StartedAt { get; }

		public ZDOID Id { get; }

		public string PrefabName { get; }

		public TransportTransitionKind Kind { get; }

		public Vector3 Source { get; }

		public Vector3? Destination { get; set; }

		public AllyTransport.PendingCreature? Creature { get; }

		public MountRemountDecision Decision { get; }

		public ActiveMount(ZDOID id, string prefabName, TransportTransitionKind kind, Vector3 source, AllyTransport.PendingCreature? creature, float startedAt)
		{
			Id = id;
			PrefabName = prefabName;
			Kind = kind;
			Source = source;
			Creature = creature;
			StartedAt = startedAt;
			Decision = new MountRemountDecision(startedAt);
		}
	}

	private const float RemountRange = 9f;

	private static readonly List<Vector3> Reserved = new List<Vector3>();

	private static ActiveMount? _active;

	private const float TriggerForwardCooldown = 1f;

	private static int _lastForwardedTrigger;

	private static float _lastForwardedTime = float.NegativeInfinity;

	private const float ArrivalTouchGraceSeconds = 3f;

	private static float _touchGraceUntil = float.NegativeInfinity;

	private const float FloorProbeStartHeight = 0.5f;

	private const float FloorProbeDepth = 3.5f;

	private static int _floorMask;

	internal static IReadOnlyList<Vector3> ReservedPlacements => Reserved;

	internal static bool IsPendingMount(ZDOID creatureId)
	{
		ActiveMount active = _active;
		if (active != null && active.Creature != null && active.Id == creatureId)
		{
			return active.Decision.State == MountRemountState.Pending;
		}
		return false;
	}

	internal static Collider? GetRiderColliderForMountTouch(UnityEngine.Component trigger, Collider touched, Func<Player, TransportTransitionKind> resolveKind)
	{
		if (!TransportModule.IsEnabled || trigger == null || touched == null || touched.GetComponent<Player>() != null)
		{
			return null;
		}
		if (Time.time < _touchGraceUntil)
		{
			return null;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead() || localPlayer.IsTeleporting() || localPlayer.m_collider == null)
		{
			return null;
		}
		IDoodadController doodadController = localPlayer.GetDoodadController();
		if (doodadController == null || !doodadController.IsValid() || !(doodadController.GetControlledComponent() is Character character) || !character.IsTamed() || character.m_nview == null || !character.m_nview.IsValid() || (object)touched.GetComponentInParent<Character>() != character)
		{
			return null;
		}
		TransportTransitionKind transportTransitionKind = resolveKind(localPlayer);
		if (!TransportModule.Policy.IsMountTransportAllowed(character.m_nview.GetPrefabName(), transportTransitionKind, TransportModule.BasementsInstalled))
		{
			return null;
		}
		int instanceID = trigger.GetInstanceID();
		if (instanceID == _lastForwardedTrigger && Time.time - _lastForwardedTime < 1f)
		{
			return null;
		}
		_lastForwardedTrigger = instanceID;
		_lastForwardedTime = Time.time;
		TransportModule.Diagnostics?.Write($"Mount {character.m_nview.GetPrefabName()} touched a {transportTransitionKind} trigger; entering it as its rider.");
		return localPlayer.m_collider;
	}

	internal static bool IsHandledAsMount(Character character)
	{
		if (!TransportModule.IsEnabled || character == null)
		{
			return false;
		}
		if (_active != null && _active.Id == character.GetZDOID())
		{
			return true;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null)
		{
			IDoodadController doodadController = localPlayer.GetDoodadController();
			if (doodadController != null && (object)doodadController.GetControlledComponent() == character && character.m_nview != null && character.m_nview.IsValid())
			{
				return TransportModule.Policy.IsMountTransportAllowed(character.m_nview.GetPrefabName(), TransportTransitionKind.Portal, TransportModule.BasementsInstalled);
			}
		}
		return false;
	}

	internal static void OnTeleportAccepted(Player player, TransportTransitionKind kind)
	{
		if (!TransportModule.IsEnabled || player != Player.m_localPlayer)
		{
			return;
		}
		IDoodadController doodadController = player.GetDoodadController();
		if (doodadController == null || !doodadController.IsValid() || !(doodadController.GetControlledComponent() is Character character) || character.m_nview == null || !character.m_nview.IsValid() || !character.IsTamed())
		{
			return;
		}
		if (_active != null)
		{
			Finish(player, MountFallbackReason.NewTeleport, "superseded by a new teleport", showMessage: false);
		}
		ZDOID zDOID = character.GetZDOID();
		string prefabName = character.m_nview.GetPrefabName();
		Vector3 position = character.transform.position;
		bool flag = TransportModule.Policy.IsMountTransportAllowed(prefabName, kind, TransportModule.BasementsInstalled);
		Tameable component = character.GetComponent<Tameable>();
		float num = ((component != null) ? component.m_unsummonDistance : 0f);
		AllyTransport.PendingCreature pendingCreature = null;
		string detail = "mount policy denied this mount or transition";
		try
		{
			if (flag)
			{
				if (component != null) component.m_unsummonDistance = 0f;
				pendingCreature = new AllyTransport.PendingCreature(zDOID, prefabName, AllyTransport.GetCustomName(component),
					position, character, character.GetRadius(), character.GetHeight(), component, num,
					isEnemy: false, AllyTransport.CaptureClearanceCapsule(character));
			}
		}
		catch (Exception arg)
		{
			if (component != null)
			{
				component.m_unsummonDistance = num;
			}
			pendingCreature = null;
			detail = "unexpected error while capturing the mount";
			TransportModule.Log.LogError($"Could not capture the mount for a {kind} teleport: {arg}");
		}
		if (pendingCreature == null)
		{
			ReleaseRider(player, kind.ToString());
			TransportModule.Diagnostics?.Write(CreatureTeleportDiagnostics.FormatMount("Denied", kind, prefabName, zDOID.ToString(), AllyTransport.FormatPosition(position), "-", detail));
		}
		else
		{
			TransportAuthority.Request(new[] { pendingCreature }, kind, null, mount: true);
			_active = new ActiveMount(zDOID, prefabName, kind, position, pendingCreature, Time.time);
		}
	}

	internal static bool HoldsSeat(Player player)
	{
		ActiveMount active = _active;
		if (active != null && active.Creature != null && active.Decision.State == MountRemountState.Pending && player == Player.m_localPlayer && player.IsTeleporting())
		{
			return IsControlling(player, active.Id);
		}
		return false;
	}

	private static bool IsControlling(Player player, ZDOID mountId)
	{
		IDoodadController doodadController = player.GetDoodadController();
		if (doodadController != null && doodadController.IsValid() && doodadController.GetControlledComponent() is Character character && character != null)
		{
			return character.GetZDOID() == mountId;
		}
		return false;
	}

	private static void ReleaseRider(Player player, string context)
	{
		try
		{
			player.StopDoodadControl();
		}
		catch (Exception arg)
		{
			TransportModule.Log.LogError($"Could not release the rider ({context}): {arg}");
		}
	}

	internal static void PlaceAfterNativeArrival(Player player)
	{
		Reserved.Clear();
		ActiveMount active = _active;
		if (active == null || player != Player.m_localPlayer)
		{
			return;
		}
		if (active.Creature == null)
		{
			_active = null;
		}
		else
		{
			if (active.Decision.State != MountRemountState.Pending)
			{
				return;
			}
			try
			{
				if (!TryPlace(player, active, out Vector3 placement, out string failure))
				{
					Finish(player, MountFallbackReason.None, failure, showMessage: true, skipped: true);
					return;
				}
				active.Destination = placement;
				Reserved.Add(placement);
				active.Decision.OnArrived(Time.time);
				_touchGraceUntil = Time.time + 3f;
			}
			catch (Exception arg)
			{
				TransportModule.Log.LogError($"Could not place the mount after arrival: {arg}");
				Finish(player, MountFallbackReason.None, "unexpected error while placing the mount", showMessage: true, skipped: true);
			}
		}
	}

	internal static void EndArrival()
	{
		Reserved.Clear();
	}

	private static bool TryPlace(Player player, ActiveMount active, out Vector3 placement, out string failure)
	{
		placement = default(Vector3);
		AllyTransport.PendingCreature creature = active.Creature;
		EffectiveCreaturePolicy policy = TransportModule.Policy;
		if (!TransportAuthority.Consume(creature.Id) || !TransportModule.IsEnabled || !player.IsOwner() || !policy.IsMountTransportAllowed(active.PrefabName, active.Kind, TransportModule.BasementsInstalled))
		{
			RestoreUnsummonDistance(creature);
			failure = "mount policy no longer allows this transport after arrival";
			return false;
		}
		Character character = AllyTransport.ResolveCharacter(creature);
		ZDO zDO = ((!(character == null)) ? null : ZDOMan.instance?.GetZDO(creature.Id));
		CreatureArrivalAction creatureArrivalAction = CreatureArrivalDecision.Select(character != null, zDO != null, zDO?.IsOwner() ?? false);
		if (creatureArrivalAction == CreatureArrivalAction.Skip || !CreatureArrivalDecision.ShouldPersistNetworkRecord(creatureArrivalAction))
		{
			RestoreUnsummonDistance(creature);
			failure = "no locally-owned network state was available after arrival";
			return false;
		}
		placement = SnapToFloorBelow(player.transform.position);
		if (!AllyTransport.TryApplyPlacement(player, character, zDO, creatureArrivalAction, placement, setFollowTarget: false, out string _, out failure))
		{
			RestoreUnsummonDistance(creature);
			return false;
		}
		RestoreUnsummonDistance(creature);
		return true;
	}

	private static Vector3 SnapToFloorBelow(Vector3 arrival)
	{
		if (_floorMask == 0)
		{
			_floorMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
		}
		if (!Physics.Raycast(arrival + Vector3.up * 0.5f, Vector3.down, out var hitInfo, 4f, _floorMask, QueryTriggerInteraction.Ignore))
		{
			return arrival;
		}
		return new Vector3(arrival.x, hitInfo.point.y, arrival.z);
	}

	internal static void Tick(Player player)
	{
		ActiveMount active = _active;
		if (active == null || player != Player.m_localPlayer)
		{
			return;
		}
		if (active.Creature == null)
		{
			if (Time.time - active.StartedAt > 60f)
			{
				_active = null;
			}
			return;
		}
		try
		{
			MountRemountDecision decision = active.Decision;
			IDoodadController doodadController = null;
			MountRemountObservation observation;
			if (decision.State == MountRemountState.Pending)
			{
				observation = new MountRemountObservation(instanceFound: false, viewValid: false, saddleActive: false, inRange: false, playerControllingMount: false, playerControllingOther: false, player.IsDead(), playerTeleporting: false);
			}
			else
			{
				GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.FindInstance(active.Id) : null);
				Character character = ((gameObject != null) ? gameObject.GetComponent<Character>() : null);
				bool flag = character != null && character.m_nview != null && character.m_nview.IsValid();
				if (flag)
				{
					doodadController = gameObject.GetComponentInChildren<IDoodadController>();
				}
				bool flag2 = doodadController != null && doodadController is Interactable && doodadController.IsValid() && (object)doodadController.GetControlledComponent() == character;
				bool inRange = flag2 && Vector3.Distance(player.transform.position, doodadController.GetPosition()) < 9f;
				IDoodadController doodadController2 = player.GetDoodadController();
				bool flag3 = doodadController2 != null && doodadController2.IsValid() && character != null && (object)doodadController2.GetControlledComponent() == character;
				observation = new MountRemountObservation(character != null, flag, flag2, inRange, flag3, doodadController2 != null && !flag3, player.IsDead(), player.IsTeleporting());
			}
			if (decision.Tick(Time.time, in observation) == MountRemountAction.RequestRemount && doodadController is Interactable interactable)
			{
				interactable.Interact(player, hold: false, alt: false);
			}
			if (decision.State == MountRemountState.Remounted)
			{
				Finish(player, MountFallbackReason.None, "remounted after " + decision.RequestCount + " request(s)", showMessage: false);
			}
			else if (decision.State == MountRemountState.Fallback)
			{
				MountFallbackReason fallbackReason = decision.FallbackReason;
				bool flag4 = (uint)(fallbackReason - 5) <= 1u;
				bool flag5 = flag4;
				Finish(player, decision.FallbackReason, decision.FallbackReason.ToString(), !flag5);
			}
		}
		catch (Exception arg)
		{
			TransportModule.Log.LogError($"Could not remount after a teleport: {arg}");
			Finish(player, MountFallbackReason.None, "unexpected error while remounting", showMessage: false, skipped: true);
		}
	}

	internal static void Cancel()
	{
		if (_active?.Creature != null)
		{
			RestoreUnsummonDistance(_active.Creature);
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer != null && _active.Decision.State == MountRemountState.Pending && IsControlling(localPlayer, _active.Id))
			{
				ReleaseRider(localPlayer, "cancelled mount transport");
			}
		}
		_active = null;
		Reserved.Clear();
	}

	private static void Finish(Player player, MountFallbackReason reason, string detail, bool showMessage, bool skipped = false)
	{
		ActiveMount active = _active;
		_active = null;
		if (active != null && active.Creature != null)
		{
			RestoreUnsummonDistance(active.Creature);
			bool num = !skipped && reason == MountFallbackReason.None && active.Decision.State == MountRemountState.Remounted;
			if (active.Destination.HasValue)
			{
				_touchGraceUntil = Mathf.Max(_touchGraceUntil, Time.time + 3f);
			}
			if (!num && IsControlling(player, active.Id))
			{
				ReleaseRider(player, "mount was not placed");
			}
			TransportModule.Diagnostics?.Write(CreatureTeleportDiagnostics.FormatMount(num ? "Remounted" : (skipped ? "Skipped" : "Fallback"), active.Kind, active.PrefabName, active.Id.ToString(), AllyTransport.FormatPosition(active.Source), active.Destination.HasValue ? AllyTransport.FormatPosition(active.Destination.Value) : "-", detail));
			if (showMessage && !(MessageHud.instance == null) && Localization.instance != null)
			{
				string text = (skipped ? "$tc_mount_left_behind_message" : "$tc_mount_waiting_message");
				MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, TransportLanguage.Text(text));
			}
		}
	}

	private static void RestoreUnsummonDistance(AllyTransport.PendingCreature creature)
	{
		if (creature.Tameable != null)
		{
			creature.Tameable.m_unsummonDistance = creature.OriginalUnsummonDistance;
		}
	}
}
