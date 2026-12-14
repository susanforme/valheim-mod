using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using AllInOne.PortalList;
using AllInOne.Vehicles.Boats;
using AllInOne.Vehicles.Carts;
using UnityEngine;

namespace AllInOne.Vehicles;

internal enum VehicleKind { Cart, MountCart, AllyCart, Boat }

// Reserve the existing ZDO at departure. Never recreate the vehicle or copy its cargo.
// Only the approved owner can run the local physics and landing checks after loading.
internal static class VehicleAuthority
{
	private sealed class Connection { internal int Last; }
	private sealed class Ticket
	{
		internal int Token;
		internal float Until;
		internal bool Confirmed;
	}

	private static readonly ConditionalWeakTable<ZRpc, Connection> Connections = new();
	private static readonly Dictionary<ZDOID, Ticket> Tickets = new();
	private static readonly Dictionary<ZDOID, (long Owner, int Token, float Until)> Busy = new();
	private static int serial;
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
		Tickets.Clear();
		Busy.Clear();
		pollAt = 0;
	}

	internal static void Tick()
	{
		var net = ZNet.instance;
		if (!net || Time.unscaledTime < pollAt) return;
		pollAt = Time.unscaledTime + 0.5f;
		foreach (var peer in net.GetPeers())
		{
			var rpc = peer.m_rpc;
			if (rpc == null || !peer.IsReady() || (!net.IsServer() && !peer.m_server) || Connections.TryGetValue(rpc, out _)) continue;
			Connections.Add(rpc, new Connection());
			rpc.Register<ZPackage>(NetworkProtocol.VehicleTransfer, Receive);
		}
		if (Busy.Count > 0)
			foreach (var pair in Busy.Where(p => p.Value.Until < Time.unscaledTime).ToList()) Busy.Remove(pair.Key);
		if (Tickets.Count > 0)
			foreach (var pair in Tickets.Where(p => p.Value.Until < Time.unscaledTime).ToList()) Release(pair.Key);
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
		var ticket = new Ticket { Token = ++serial, Until = Time.unscaledTime + 12 };
		if (net.IsServer())
		{
			var player = Player.m_localPlayer;
			if (!player || !player.m_nview || !player.m_nview.IsValid() || !Reserve(ZNet.GetUID(), player.m_nview.GetZDO(), id, kind, transition, Source, puller, ticket.Token)) return;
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
		Tickets.Add(id, ticket);
	}

	internal static bool Ready(ZDOID id, out bool denied)
	{
		denied = !Tickets.TryGetValue(id, out var ticket) || ticket.Until < Time.unscaledTime;
		if (denied || !ticket.Confirmed) return false;
		var zdo = ZDOMan.instance?.GetZDO(id);
		return zdo != null && zdo.IsValid() && zdo.IsOwner();
	}

	internal static void Release(ZDOID id)
	{
		if (!Tickets.TryGetValue(id, out var ticket)) return;
		Tickets.Remove(id);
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
		Busy.TryGetValue(id, out var lease) && lease.Until > Time.unscaledTime;

	private static void Free(ZDOID id, long sender, int token)
	{
		if (Busy.TryGetValue(id, out var lease) && lease.Owner == sender && lease.Token == token)
			Busy.Remove(id);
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
				if (net.GetServerPeer()?.m_rpc != rpc || !Tickets.TryGetValue(id, out var ticket) ||
					ticket.Token != token || ticket.Confirmed || ticket.Until < Time.unscaledTime) return;
				if (packet.ReadBool())
				{
					ticket.Confirmed = true;
					ticket.Until = Time.unscaledTime + 125;
				}
				else
				{
					Tickets.Remove(id);
					if (MessageHud.instance) MessageHud.instance.ShowMessage(MessageHud.MessageType.Center,
						Loc.T("VehicleAuthority.Server_disallowed_vehicle_travel_Vehicle_stayed_behind"));
				}
				return;
			}
			var peer = net.GetPeer(rpc);
			if (peer == null || !peer.IsReady()) return;
			if (token < 0)
			{
				Free(id, peer.m_uid, -token);
				return;
			}
			if (token <= connection.Last || peer.m_characterID.IsNone()) return;
			connection.Last = token;
			var kind = (VehicleKind)packet.ReadInt();
			var transition = (CartTransitionKind)packet.ReadInt();
			var source = packet.ReadZDOID();
			var puller = packet.ReadZDOID();
			if (packet.GetPos() != packet.Size()) return;
			var player = ZDOMan.instance.GetZDO(peer.m_characterID);
			var response = NetworkProtocol.CreatePacket();
			response.Write(token);
			response.Write(id);
			response.Write(Reserve(peer.m_uid, player, id, kind, transition, source, puller, token));
			rpc.Invoke(NetworkProtocol.VehicleTransfer, response);
		}
		catch (Exception ex) { AllInOnePlugin.Log.LogWarning(Loc.T("VehicleAuthority.Invalid_vehicle_travel_request") + ex.Message); }
	}

	private static bool Reserve(long sender, ZDO player, ZDOID id, VehicleKind kind, CartTransitionKind transition,
		ZDOID source, ZDOID puller, int token)
	{
		if (player == null || !player.IsValid() || player.GetOwner() != sender || player.GetFloat(ZDOVars.s_health, 1f) <= 0 ||
			!Enum.IsDefined(typeof(VehicleKind), kind) || !Enum.IsDefined(typeof(CartTransitionKind), transition) ||
			!ZNetScene.instance || ZDOMan.instance == null || id.IsNone() ||
			(Busy.TryGetValue(id, out var lease) && lease.Until > Time.unscaledTime)) return false;
		var record = ZDOMan.instance.GetZDO(id);
		if (record == null || !record.IsValid() || Logistics.LogisticsModule.Reserved(record)) return false;
		bool boat = kind == VehicleKind.Boat;
		var cartRules = CartsModule.Policy.ServerPolicy.Carts;
		var boatRules = BoatsModule.Policy.ServerPolicy.Boats;
		float radius = boat ? boatRules.SearchRadius : cartRules.SearchRadius;
		if (!(Vector3.Distance(record.GetPosition(), player.GetPosition()) <= radius)) return false;
		var live = ZNetScene.instance.FindInstance(id);
		var obj = live ? live : ZNetScene.instance.GetPrefab(record.GetPrefab());
		if (!obj) return false;
		if (!PortalPermissions.PlayerFor(sender, out long user, out _, out _) ||
			!PortalPermissions.CanChange(record, user)) return false;
		if (boat)
		{
			var ship = obj.GetComponent<Ship>();
			if (!BoatsModule.ServerEnabled || !boatRules.Enabled || transition == CartTransitionKind.Basement ||
				!BoatTransitionPolicy.IsEnabled(boatRules.Teleport, (BoatTransitionKind)transition) ||
				!ship || Sailing.ShipPhysics.Anchored(record) || Sailing.SailingAuthority.IsAnchorPending(id) || BoatTransport.HasPlayersAboard(ship) || record.GetLong(ZDOVars.s_user) != 0) return false;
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
		var box = obj.GetComponentInChildren<Container>();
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
			if (box)
			{
				string cargo = record.GetString(ZDOVars.s_items);
				if (!string.IsNullOrEmpty(cargo))
				{
					var inventory = new Inventory("Vehicle", null, box.m_width, box.m_height);
					inventory.Load(new ZPackage(cargo));
					if (!CargoAllowed(inventory, allowAll)) return false;
				}
			}
		}
		Busy[id] = (sender, token, Time.unscaledTime + 126);
		if (record.GetOwner() != sender) record.SetOwner(sender);
		if (sender != ZNet.GetUID()) ZDOMan.instance.ForceSendZDO(sender, id);
		return true;
	}
}
