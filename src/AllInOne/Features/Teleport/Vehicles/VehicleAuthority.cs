using System;
using System.Collections.Generic;
using AllInOne.Vehicles.Boats;
using AllInOne.Vehicles.Carts;
using UnityEngine;

namespace AllInOne.Vehicles;

internal enum VehicleKind { Cart, MountCart, AllyCart, Boat }

// Reserve the existing ZDO at departure. Never recreate the vehicle or copy its cargo.
// Only the approved owner can run the local physics and landing checks after loading.
internal static class VehicleAuthority
{
	private sealed class Ticket
	{
		internal int Token;
		internal float Until;
		internal bool Confirmed;
	}

	private static readonly PeerChannel<RequestSequence> Connections = new(NetworkProtocol.VehicleTransfer, Receive);
	private static readonly PendingRequests<ZDOID, Ticket> Tickets = new(
		static (_, ticket, now) => ticket.Until < now, ReleaseTicket);
	private static readonly PendingRequests<ZDOID, (long Owner, int Token, float Until)> Busy = new(
		static (_, lease, now) => lease.Until < now);
	private static readonly RequestSequence Transfers = new();
	private static float pollAt;
	private static ZDOID source, recent;
	private static float observedAt;
	private static ZDOID Source => source.IsNone() && Time.unscaledTime - observedAt <= 30f ? recent : source;

	// TargetPortal can open a picker and call Player.TeleportTo later.
	internal static void RememberSource(TeleportWorld portal)
	{
		recent = portal && portal.m_nview && portal.m_nview.IsValid() ? portal.m_nview.GetZDO().m_uid : ZDOID.None;
		observedAt = Time.unscaledTime;
	}

	internal static void SetSource(TeleportWorld portal) =>
		source = portal && portal.m_nview && portal.m_nview.IsValid() ? portal.m_nview.GetZDO().m_uid : ZDOID.None;

	internal static void Reset()
	{
		source = recent = ZDOID.None;
		Connections.Clear();
		Tickets.Entries.Clear();
		Busy.Entries.Clear();
		pollAt = 0;
	}

	internal static void Tick()
	{
		var net = ZNet.instance;
		if (!net || Time.unscaledTime < pollAt) return;
		pollAt = Time.unscaledTime + 0.5f;
		Connections.Activate();
		Busy.Sweep(Time.unscaledTime);
		Tickets.Sweep(Time.unscaledTime);
	}

	internal static bool CargoAllowed(Inventory cargo, bool allowAllItems)
	{
		if (cargo == null) return false;
		// The player's unrestricted-inventory option must not override vehicle cargo rules.
		bool previous = PortalMap.NativeInventoryCheck;
		try
		{
			PortalMap.NativeInventoryCheck = true;
			return cargo.IsTeleportable(allowAllItems);
		}
		finally { PortalMap.NativeInventoryCheck = previous; }
	}

	internal static void Request(ZDOID id, VehicleKind kind, CartTransitionKind transition, ZDOID puller)
	{
		try { Begin(id, kind, transition, puller); }
		catch (Exception error) { AllInOnePlugin.Log.LogWarning(Loc.T("VehicleAuthority.Vehicle_stayed_behind", error.Message)); }
	}

	private static void Begin(ZDOID id, VehicleKind kind, CartTransitionKind transition, ZDOID puller)
	{
		Release(id);
		var net = ZNet.instance;
		if (!net || !Settings.Ready) return;
		if (!Transfers.TryIssue(out int token)) return;
		var ticket = new Ticket { Token = token, Until = Time.unscaledTime + 12 };
		if (net.IsServer())
		{
			var player = Player.m_localPlayer;
			if (!player || !player.m_nview || !player.m_nview.IsValid() ||
				!WorldAccess.PlayerFor(ZNet.GetUID(), out long user, out _) ||
				!Reserve(ZNet.GetUID(), user, player.m_nview.GetZDO(), id, kind, transition, Source, puller, ticket.Token)) return;
			ticket.Confirmed = true;
			ticket.Until = Time.unscaledTime + 125;
		}
		else
		{
			var rpc = net.GetServerPeer()?.m_rpc;
			if (rpc == null || !Connections.TryGetValue(rpc, out _)) return;
			var packet = NetworkProtocol.CreatePacket();
			packet.Write(ticket.Token);
			packet.Write(id);
			packet.Write((int)kind);
			packet.Write((int)transition);
			packet.Write(Source);
			packet.Write(puller);
			rpc.Invoke(NetworkProtocol.VehicleTransfer, packet);
		}
		Tickets.Entries.Add(id, ticket);
	}

	internal static bool Ready(ZDOID id, out bool denied)
	{
		denied = !Tickets.Entries.TryGetValue(id, out var ticket) || ticket.Until < Time.unscaledTime;
		if (denied || !ticket.Confirmed) return false;
		var zdo = ZDOMan.instance?.GetZDO(id);
		return zdo != null && zdo.IsValid() && zdo.IsOwner();
	}

	internal static void Release(ZDOID id)
	{
		if (Tickets.TryTake(id, out var ticket)) ReleaseTicket(id, ticket);
	}

	private static void ReleaseTicket(ZDOID id, Ticket ticket)
	{
		var net = ZNet.instance;
		if (!net) return;
		if (net.IsServer()) Free(id, ZNet.GetUID(), ticket.Token);
		else if (net.GetServerPeer()?.m_rpc is ZRpc rpc && rpc.IsConnected())
		{
			var packet = NetworkProtocol.CreatePacket();
			packet.Write(-ticket.Token);
			packet.Write(id);
			rpc.Invoke(NetworkProtocol.VehicleTransfer, packet);
		}
	}

	internal static bool IsReserved(ZDOID id) =>
		Busy.Entries.TryGetValue(id, out var lease) && lease.Until > Time.unscaledTime ||
		Tickets.Entries.TryGetValue(id, out var ticket) && ticket.Confirmed && ticket.Until > Time.unscaledTime;

	private static void Free(ZDOID id, long sender, int token)
	{
		if (Busy.Entries.TryGetValue(id, out var lease) && lease.Owner == sender && lease.Token == token)
			Busy.Entries.Remove(id);
	}

	private static void Receive(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (!net || !Settings.Ready || !Connections.TryGetValue(rpc, out var connection) ||
			packet == null || packet.Size() > 96) return;
		try
		{
			if (!NetworkProtocol.TryReadHeader(packet)) return;
			int token = packet.ReadInt();
			var id = packet.ReadZDOID();
			if (!net.IsServer())
			{
				if (net.GetServerPeer()?.m_rpc != rpc || !Tickets.Entries.TryGetValue(id, out var ticket) ||
					ticket.Token != token || ticket.Confirmed || ticket.Until < Time.unscaledTime) return;
				if (packet.ReadBool())
				{
					ticket.Confirmed = true;
					ticket.Until = Time.unscaledTime + 125;
				}
				else
				{
					Tickets.Entries.Remove(id);
					if (MessageHud.instance) MessageHud.instance.ShowMessage(MessageHud.MessageType.Center,
						Loc.T("VehicleAuthority.Server_disallowed_vehicle_travel_Vehicle_stayed_behind"));
				}
				return;
			}
			var peer = PeerSession.GetClient(rpc);
			if (peer == null) return;
			if (token < 0)
			{
				Free(id, peer.m_uid, -token);
				return;
			}
			if (peer.m_characterID.IsNone() || !connection.TryAccept(token)) return;
			var kind = (VehicleKind)packet.ReadInt();
			var transition = (CartTransitionKind)packet.ReadInt();
			var source = packet.ReadZDOID();
			var puller = packet.ReadZDOID();
			if (packet.GetPos() != packet.Size()) return;
			var response = NetworkProtocol.CreatePacket();
			response.Write(token);
			response.Write(id);
			response.Write(WorldAccess.RemotePlayer(peer, out var user, out _, out var player) &&
				Reserve(peer.m_uid, user, player, id, kind, transition, source, puller, token));
			rpc.Invoke(NetworkProtocol.VehicleTransfer, response);
		}
		catch (Exception ex) { AllInOnePlugin.Log.LogWarning(Loc.T("VehicleAuthority.Invalid_vehicle_travel_request") + ex.Message); }
	}

	private static bool Reserve(long sender, long user, ZDO player, ZDOID id, VehicleKind kind, CartTransitionKind transition,
		ZDOID source, ZDOID puller, int token)
	{
		if (player == null || !player.IsValid() || player.GetOwner() != sender || player.GetFloat(ZDOVars.s_health, 1f) <= 0 ||
			!Enum.IsDefined(typeof(VehicleKind), kind) || !Enum.IsDefined(typeof(CartTransitionKind), transition) ||
			!ZNetScene.instance || ZDOMan.instance == null || id.IsNone()) return false;
		var record = ZDOMan.instance.GetZDO(id);
		if (!VehicleAccess.CanStart(record)) return false;
		bool boat = kind == VehicleKind.Boat;
		var cartRules = CartsModule.Policy.ServerPolicy.Carts;
		var boatRules = BoatsModule.Policy.ServerPolicy.Boats;
		float radius = boat ? boatRules.SearchRadius : cartRules.SearchRadius;
		if (!(Vector3.Distance(record.GetPosition(), player.GetPosition()) <= radius)) return false;
		var live = ZNetScene.instance.FindInstance(id);
		var obj = live ? live : ZNetScene.instance.GetPrefab(record.GetPrefab());
		if (!obj) return false;
		if (!WorldAccess.CanChange(record, user)) return false;
		if (boat)
		{
			var ship = obj.GetComponent<Ship>();
			if (!BoatsModule.ServerEnabled || !boatRules.Enabled || transition == CartTransitionKind.Basement ||
				!BoatTransitionPolicy.IsEnabled(boatRules.Teleport, (BoatTransitionKind)transition) ||
				!ship || Sailing.ShipPhysics.Anchored(record) || BoatTransport.HasPlayersAboard(ship) || record.GetLong(ZDOVars.s_user) != 0) return false;
		}
		else
		{
			var cart = obj.GetComponent<Vagon>();
			if (!cart || !CartsModule.ServerEnabled || !cartRules.Enabled ||
				!CartTransitionPolicy.IsEnabled(cartRules.Teleport, transition, CartsModule.BasementsInstalled)) return false;
			if (kind != VehicleKind.Cart)
			{
				if (!TransportModule.IsEnabled || puller.IsNone()) return false;
				bool mount = kind == VehicleKind.MountCart;
				if (!(mount ? cartRules.PulledByCreatures.Mounts : cartRules.PulledByCreatures.Allies)) return false;
				var animal = ZDOMan.instance.GetZDO(puller);
				if (animal == null || !animal.IsValid() || !animal.GetBool(ZDOVars.s_tamed) ||
					!(Vector3.Distance(record.GetPosition(), animal.GetPosition()) <= radius) ||
					animal.GetLong(ZDOVars.s_user) != (mount ? user : 0)) return false;
			}
			if (live && cart.m_attachedObject && cart.m_attachedObject.GetComponent<Character>() is Character attached &&
				attached.GetZDOID() != (kind == VehicleKind.Cart ? player.m_uid : puller)) return false;
		}
		var box = obj.GetComponentInChildren<Container>(true);
		if (live && box && (box.IsInUse() || !box.CheckAccess(user))) return false;
		if (transition == CartTransitionKind.Portal)
		{
			if (CartTransport.IsWorldTeleportBlocked()) return false;
			bool allowAll = false;
			if (!source.IsNone())
			{
				var origin = ZDOMan.instance.GetZDO(source);
				var portal = PortalMapNetwork.Prefab(origin);
				if (!portal || !(Vector3.Distance(origin.GetPosition(), player.GetPosition()) <=
					PortalMapPolicy.SourceRange(portal.m_activationRange))) return false;
				allowAll = portal.m_allowAllItems;
			}
			else if (boat || !TransportModule.DirectTravelAllowed) return false;
			if (box && !CargoAllowed(Logistics.LogisticsWorld.ReadCargo(record, box), allowAll)) return false;
		}
		Busy.Entries[id] = (sender, token, Time.unscaledTime + 126);
		if (record.GetOwner() != sender) record.SetOwner(sender);
		if (sender != ZNet.GetUID()) ZDOMan.instance.ForceSendZDO(sender, id);
		return true;
	}
}
