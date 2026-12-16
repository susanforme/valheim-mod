// Adapted from OdinPlus TeleportCarts 0.3.0. See Modules.md.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Vehicles.Carts;

internal static class AllyCartTransport
{
	private sealed class Entry
	{
		public ZDOID CartId { get; }

		public MountCartCapture Capture { get; }

		public CartTransitionKind Transition { get; }

		public float WaitStartedAt { get; set; }

		public int Failures { get; set; }

		public bool PullerPushed { get; set; }

		public bool Detached { get; set; }

		public bool RecordPlaced { get; set; }

		public bool WaitLogged { get; set; }

		public Entry(ZDOID cartId, MountCartCapture capture, CartTransitionKind transition)
		{
			CartId = cartId;
			Capture = capture;
			Transition = transition;
		}
	}

	private static readonly List<Entry> Staged = new List<Entry>();

	private static readonly List<Entry> Pending = new List<Entry>();

	private static readonly List<(Vagon Cart, Character Puller)> FoundBuffer = new List<(Vagon, Character)>();

	private static readonly List<Entry> ArrivalBuffer = new List<Entry>();

	public static bool HasPending => Pending.Count > 0;

	private static bool IsPending(ZDOID cartId)
	{
		for (int i = 0; i < Pending.Count; i++)
		{
			if (Pending[i].CartId == cartId)
			{
				return true;
			}
		}
		return false;
	}

	public static void Cancel()
	{
		foreach (var entry in Staged) VehicleAuthority.Release(entry.CartId);
		foreach (var entry in Pending) VehicleAuthority.Release(entry.CartId);
		Staged.Clear();
		Pending.Clear();
	}

	public static bool TryGetAllyCarts(Player player, EffectiveCartPolicy policy, List<(Vagon Cart, Character Puller)> result)
	{
		result.Clear();
		if (player == null || !policy.AllyCartsEnabled || !TransportModule.IsEnabled)
		{
			return false;
		}
		Character character = player.GetDoodadController()?.GetControlledComponent() as Character;
		Vector3 position = player.transform.position;
		foreach (Vagon instance in Vagon.m_instances)
		{
			if (instance == null)
			{
				continue;
			}
			Rigidbody rigidbody = ((instance.m_attachJoin != null) ? instance.m_attachJoin.connectedBody : null);
			Character character2 = ((rigidbody != null) ? rigidbody.GetComponentInParent<Character>() : null);
			if (!(character2 == null) && !(character2 is Player) && !(character2 == character) && character2.IsTamed() && MountCartArrivalDecision.IsAllyCartInRange(Vector3.Distance(instance.transform.position, position), Vector3.Distance(character2.transform.position, position), policy.SearchRadius))
			{
				Sadle componentInChildren = character2.GetComponentInChildren<Sadle>();
				if (!(componentInChildren != null) || !componentInChildren.HaveValidUser() || componentInChildren.IsLocalUser())
				{
					result.Add((instance, character2));
				}
			}
		}
		return result.Count > 0;
	}

	public static void Begin(Player player, EffectiveCartPolicy policy, CartTransitionKind transition, Vagon primary)
	{
		foreach (var entry in Staged) VehicleAuthority.Release(entry.CartId);
		Staged.Clear();
		if (!policy.IsTransitionEnabled(transition, CartsModule.BasementsInstalled))
		{
			return;
		}
		List<(Vagon, Character)> foundBuffer = FoundBuffer;
		if (!TryGetAllyCarts(player, policy, foundBuffer))
		{
			return;
		}
		bool flag = transition == CartTransitionKind.Portal;
		bool flag2 = HumanoidCartTeleportablePatch.LastAllowAllItemsFrame == Time.frameCount;
		bool nativeAllowAllItems = flag2 && HumanoidCartTeleportablePatch.LastAllowAllItems;
		foreach (var item3 in foundBuffer)
		{
			Vagon item = item3.Item1;
			// The rider can dismount during TeleportTo. A cart already captured
			// at departure must never receive a second ticket as an ally cart.
			if (item == primary) continue;
			Character item2 = item3.Item2;
			ConfigurableJoint attachJoin = item.m_attachJoin;
			ZDO zDO = item.m_nview?.GetZDO();
			if (!(attachJoin == null) && zDO != null && !IsPending(zDO.m_uid))
			{
				if (flag && flag2 && !AllyCartCargoDecision.MayTravel(flag, flag2, nativeAllowAllItems, CartTransport.CartIsTeleportable(item, allowAllItems: false), CartTransport.CartIsTeleportable(item, allowAllItems: true)))
				{
					VehicleModule.Diagnostics?.Write(CartTransportDiagnostics.Event(player, transition, "ally-cart-cargo-not-teleportable", item, true));
					continue;
				}
				Transform transform = item2.transform;
				Staged.Add(new Entry(zDO.m_uid, new MountCartCapture(item2.GetZDOID(), transform.position, Quaternion.Inverse(transform.rotation) * (item.transform.position - transform.position), Quaternion.Inverse(transform.rotation) * item.transform.rotation, new MountCartJointSettings(attachJoin), item.m_attachOffset, item.m_detachDistance, CartTransport.SavedHitchFlag(item)), transition));
			}
		}
		foreach (var entry in Staged)
			VehicleAuthority.Request(entry.CartId, VehicleKind.AllyCart, entry.Transition, entry.Capture.PullerId);
	}

	public static void OnArrivalFrame(Player player)
	{
		if (Staged.Count == 0)
		{
			return;
		}
		List<Entry> arrivalBuffer = ArrivalBuffer;
		arrivalBuffer.Clear();
		arrivalBuffer.AddRange(Staged);
		Staged.Clear();
		foreach (Entry item in arrivalBuffer)
		{
			if (!TeleportCreatures.TeleportCreaturesApi.IsCreatureInTransport(item.Capture.PullerId))
			{
				VehicleAuthority.Release(item.CartId);
				VehicleModule.Diagnostics?.Write(Describe(player, "ally-cart-left-hitched", item, "reason=ally-not-in-transport"));
				continue;
			}
			item.WaitStartedAt = Time.time;
			Pending.Add(item);
			VehicleModule.Diagnostics?.Write(Describe(player, "deferred-ally-cart", item, string.Empty));
		}
	}

	public static void Tick(Player player, EffectiveCartPolicy policy)
	{
		if (Pending.Count == 0)
		{
			return;
		}
		if (!CartsModule.IsEnabled || player.IsDead() || !policy.AllyCartsEnabled)
		{
			Cancel();
			return;
		}
		for (int num = Pending.Count - 1; num >= 0; num--)
		{
			Entry entry = Pending[num];
			if (!policy.IsTransitionEnabled(entry.Transition, CartsModule.BasementsInstalled) || Process(player, entry))
			{
				VehicleAuthority.Release(entry.CartId);
				Pending.RemoveAt(num);
			}
		}
	}

	private static bool Process(Player player, Entry entry)
	{
		if (!VehicleAuthority.Ready(entry.CartId, out bool denied)) return denied;
		MountCartCapture capture = entry.Capture;
		float num = Time.time - entry.WaitStartedAt;
		ZNetScene instance = ZNetScene.instance;
		ZDO zDO = ZDOMan.instance?.GetZDO(entry.CartId);
		Vagon vagon = instance?.FindInstance(entry.CartId)?.GetComponent<Vagon>();
		if (!entry.Detached)
		{
			if (vagon != null) vagon.Detach();
			entry.Detached = true;
		}
		Character character = instance?.FindInstance(capture.PullerId)?.GetComponent<Character>();
		bool flag = character != null;
		bool flag2 = flag && character.m_nview != null && character.m_nview.IsValid();
		bool stillInTransport = flag && TeleportCreatures.TeleportCreaturesApi.IsCreatureInTransport(capture.PullerId);
		float num2 = (flag ? Vector3.Distance(character.transform.position, player.transform.position) : float.PositiveInfinity);
		bool flag3 = MountCartArrivalDecision.IsAllyPullerReady(flag, flag2, stillInTransport, num2);
		switch (MountCartArrivalDecision.Plan(flag3, num, 15f, vagon != null, zDO?.IsOwner() ?? false, entry.RecordPlaced, entry.Failures))
		{
		case MountCartArrivalAction.Wait:
			if (!entry.WaitLogged && VehicleModule.Diagnostics is { } debug)
			{
				entry.WaitLogged = true;
				debug.Write(Describe(player, "ally-cart-waiting", entry, $"pullerLoaded={flag} pullerValid={flag2} cartLoaded={vagon != null}"));
			}
			return false;
		case MountCartArrivalAction.GiveUp:
		{
			string outcome = ((!flag3) ? "ally-cart-puller-missing" : ((vagon == null) ? "ally-cart-cart-missing" : "ally-cart-rehitch-timeout"));
			if (vagon != null && vagon.m_attachJoin != null && (!(character != null) || !vagon.IsAttached(character)))
			{
				vagon.Detach();
			}
			VehicleModule.Diagnostics?.Write(Describe(player, outcome, entry, string.Format("pullerLoaded={0} pullerDistance={1:0.#} cartLoaded={2} waited={3:0.#}s recordMoved={4} rehitchFailures={5}", new object[6]
			{
				flag,
				num2,
				vagon != null,
				num,
				entry.RecordPlaced,
				entry.Failures
			})));
			return true;
		}
		case MountCartArrivalAction.PlaceRecord:
		{
			if (!EnsurePullerPushed(character, entry))
			{
				entry.Failures++;
				return false;
			}
			Vector3 position2 = CartTransport.SnapMountCartToFloor(character.transform.position + character.transform.rotation * capture.LocalPosition);
			zDO.SetPosition(position2);
			zDO.SetRotation(CartTransport.MountCartRotation(character.transform.rotation, capture));
			entry.RecordPlaced = true;
			VehicleModule.Diagnostics?.Write(Describe(player, "ally-cart-record-placed", entry, "position=" + CartTransportDiagnostics.Format(position2) + " liveConfirmed=False"));
			return false;
		}
		default:
		{
			Vagon vagon2 = vagon;
			Character character2 = character;
			if (!CartTransport.TryClaimOwnedNetworkState(vagon2, out ZDO zdo) || zdo == null || !EnsurePullerPushed(character2, entry))
			{
				entry.Failures++;
				return false;
			}
			Vector3 position = CartTransport.SnapMountCartToFloor(character2.transform.position + character2.transform.rotation * capture.LocalPosition);
			Quaternion rotation = CartTransport.MountCartRotation(character2.transform.rotation, capture);
			vagon2.transform.SetPositionAndRotation(position, rotation);
			Physics.SyncTransforms();
			zdo.SetPosition(position);
			zdo.SetRotation(rotation);
			if (vagon2.m_body != null)
			{
				vagon2.m_body.linearVelocity = Vector3.zero;
				vagon2.m_body.angularVelocity = Vector3.zero;
			}
			entry.RecordPlaced = true;
			if (!vagon2.IsAttached(character2))
			{
				CartTransport.TryRehitchMountCart(vagon2, character2, capture);
			}
			if (vagon2.IsAttached(character2))
			{
				VehicleModule.Diagnostics?.Write(Describe(player, "reattached-to-ally", entry, "position=" + CartTransportDiagnostics.Format(vagon2.transform.position) + " verifiedAttached=True"));
				return true;
			}
			entry.Failures++;
			return false;
		}
		}
	}

	private static bool EnsurePullerPushed(Character puller, Entry entry)
	{
		if (entry.PullerPushed)
		{
			return true;
		}
		float num = MountCartArrivalDecision.RiderPushDistance(entry.Capture.LocalPosition.z);
		if (num > 0f)
		{
			ZNetView nview = puller.m_nview;
			ZDO zDO = nview?.GetZDO();
			if (nview == null || zDO == null)
			{
				return false;
			}
			if (!nview.IsOwner())
			{
				return false;
			}
			Vector3 position = CartTransport.SnapPullerToFloor(puller.transform.position + puller.transform.forward * num);
			puller.transform.position = position;
			zDO.SetPosition(position);
			if (puller.m_body != null)
			{
				puller.m_body.linearVelocity = Vector3.zero;
				puller.m_body.angularVelocity = Vector3.zero;
			}
		}
		entry.PullerPushed = true;
		return true;
	}

	private static string Describe(Player player, string outcome, Entry entry, string extra)
	{
		string message = $"cart-transition outcome={outcome} transition={entry.Transition} {CartTransportDiagnostics.Player(player)} cartId={entry.CartId} pullerId={entry.Capture.PullerId}";
		return string.IsNullOrEmpty(extra) ? message : message + " " + extra;
	}
}
