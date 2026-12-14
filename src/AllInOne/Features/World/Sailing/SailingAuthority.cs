using System;
using System.Collections.Generic;
using AllInOne.PortalList;
using UnityEngine;

namespace AllInOne.Sailing;

internal static class SailingAuthority
{
	private enum Message : byte { Anchor, AnchorPermit, Row, Pay, Paid, Push, Visual, Denied, AnchorChanged, WindRequest, WindPermit }
	private sealed class Connection { internal float AnchorAt, RowAt, WindAt; internal int LastPay; }
	private readonly record struct Stroke(int Token, ZDOID Ship, ZDOID Actor, int Seat, int Gear,
		float Cost, float StaminaBefore, float Expires, bool Paid);
	private static readonly Dictionary<ZRpc, Connection> Connections = new();
	private static readonly Dictionary<long, Stroke> Pending = new();
	private static readonly Dictionary<ZDOID, float> NextStroke = new();
	private static readonly Dictionary<(ZDOID, int), (ZDOID Actor, float Until)> Seats = new();
	private static readonly Dictionary<ZDOID, (bool Desired, float Until, long Sender)> AnchorsPending = new();
	private static readonly Connection Local = new();
	private static ZNet session;
	private static float pollAt;
	private static int serial;

	internal static void Reset()
	{
		Connections.Clear();
		Pending.Clear();
		NextStroke.Clear();
		Seats.Clear();
		AnchorsPending.Clear();
		Local.AnchorAt = Local.RowAt = Local.WindAt = 0;
		Local.LastPay = serial = 0;
		pollAt = 0;
		ShipPhysics.Reset();
	}

	internal static void Tick()
	{
		var net = ZNet.instance;
		if (!ReferenceEquals(net, session))
		{
			Reset();
			SailingModule.ResetClient();
			RowVisuals.Reset();
			session = net;
		}
		if (!net || Time.unscaledTime < pollAt) return;
		float now = Time.unscaledTime;
		pollAt = now + .3f;
		foreach (var peer in net.GetPeers())
		{
			var rpc = peer.m_rpc;
			if (rpc == null || !peer.IsReady() || !net.IsServer() && !peer.m_server || Connections.ContainsKey(rpc)) continue;
			Connections.Add(rpc, new Connection());
			rpc.Register<ZPackage>(NetworkProtocol.Sailing, Receive);
		}
		foreach (var rpc in new List<ZRpc>(Connections.Keys))
			if (!rpc.IsConnected()) Connections.Remove(rpc);
		foreach (long sender in new List<long>(Pending.Keys))
		{
			var stroke = Pending[sender];
			if (stroke.Expires < now) Pending.Remove(sender);
			else if (stroke.Paid) CompletePaidRow(sender, stroke);
		}
		foreach (var actor in new List<ZDOID>(NextStroke.Keys))
			if (NextStroke[actor] + 5 < now) NextStroke.Remove(actor);
		foreach (var seat in new List<(ZDOID, int)>(Seats.Keys))
			if (Seats[seat].Until < now) Seats.Remove(seat);
		foreach (var id in new List<ZDOID>(AnchorsPending.Keys))
		{
			var pending = AnchorsPending[id];
			var record = ZDOMan.instance?.GetZDO(id);
			bool confirmed = record != null && record.IsValid() && SailingModule.AnchorEnabled.Value &&
				ShipPhysics.Anchored(record) == pending.Desired;
			if (!confirmed && pending.Until >= now) continue;
			AnchorsPending.Remove(id);
			var reply = Packet(confirmed ? Message.AnchorChanged : Message.Denied);
			if (confirmed) reply.Write(pending.Desired);
			SendTo(pending.Sender, reply);
		}
		ShipPhysics.Prune();
	}

	internal static bool RequestAnchor(Ship ship)
	{
		if (!ship.m_nview || !ship.m_nview.IsValid()) return false;
		var record = ship.m_nview.GetZDO();
		var packet = Packet(Message.Anchor);
		packet.Write(record.m_uid);
		packet.Write(!ShipPhysics.Anchored(record));
		return SendToServer(packet);
	}

	internal static bool RequestWind(ZDO record, bool enabled)
	{
		var packet = Packet(Message.WindRequest);
		packet.Write(record.m_uid);
		packet.Write((int)record.OwnerRevision);
		packet.Write(enabled);
		return SendToServer(packet);
	}

	internal static void RequestRow(Ship ship, int seat, int gear)
	{
		var packet = Packet(Message.Row);
		packet.Write(ship.m_nview.GetZDO().m_uid);
		packet.Write(seat);
		packet.Write(gear);
		SendToServer(packet);
	}

	private static ZPackage Packet(Message message)
	{
		var packet = NetworkProtocol.CreatePacket();
		packet.Write((byte)message);
		return packet;
	}

	private static bool SendToServer(ZPackage packet)
	{
		var net = ZNet.instance;
		if (!Settings.Ready || !net) return false;
		if (net.IsServer()) { packet.SetPos(0); Receive(null, packet); return true; }
		var rpc = net.GetServerPeer()?.m_rpc;
		if (rpc == null || !Connections.ContainsKey(rpc) || !rpc.IsConnected()) return false;
		rpc.Invoke(NetworkProtocol.Sailing, packet);
		return true;
	}

	private static bool SendTo(long target, ZPackage packet)
	{
		if (!ZNet.instance.IsServer()) return false;
		if (target == ZNet.GetUID())
		{
			packet.SetPos(0);
			ReceivePermit(Local, packet);
			return true;
		}
		var rpc = ZNet.instance.GetPeer(target)?.m_rpc;
		if (rpc == null || !Connections.ContainsKey(rpc) || !rpc.IsConnected()) return false;
		rpc.Invoke(NetworkProtocol.Sailing, packet);
		return true;
	}

	private static void Receive(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (!net || !Settings.Ready || !ZNetScene.instance || ZDOMan.instance == null || packet == null || packet.Size() > 80)
			return;
		try
		{
			var state = Local;
			if (rpc != null && !Connections.TryGetValue(rpc, out state)) return;
			if (!net.IsServer())
			{
				if (rpc == net.GetServerPeer()?.m_rpc && rpc != null)
					ReceivePermit(state, packet);
				return;
			}
			if (!NetworkProtocol.TryReadHeader(packet)) return;
			var op = (Message)packet.ReadByte();
			var peer = rpc == null ? null : net.GetPeer(rpc);
			if (rpc != null && (peer == null || !peer.IsReady())) return;
			long sender = rpc == null ? ZNet.GetUID() : peer.m_uid;
			if (!PortalPermissions.PlayerFor(sender, out long player, out var position, out _)) return;
			var actor = rpc == null ? Player.m_localPlayer.GetZDOID() : peer.m_characterID;
			switch (op)
			{
				case Message.WindRequest:
				{
					if (Time.unscaledTime < state.WindAt || !ShipSenseWind.Allowed) return;
					state.WindAt = Time.unscaledTime + .35f;
					var id = packet.ReadZDOID();
					uint revision = (uint)packet.ReadInt();
					bool enabled = packet.ReadBool();
					if (packet.GetPos() == packet.Size()) Wind(player, position, id, revision, enabled);
					break;
				}
				case Message.Anchor:
				{
					var ship = packet.ReadZDOID();
					bool desired = packet.ReadBool();
					if (packet.GetPos() == packet.Size() && Time.unscaledTime >= state.AnchorAt)
					{
						state.AnchorAt = Time.unscaledTime + .35f;
						Anchor(sender, player, position, ship, desired);
					}
					break;
				}
				case Message.Row:
				{
					var ship = packet.ReadZDOID();
					int seat = packet.ReadInt(), gear = packet.ReadInt();
					if (packet.GetPos() == packet.Size() && Time.unscaledTime >= state.RowAt)
					{
						state.RowAt = Time.unscaledTime + .15f;
						PrepareRow(sender, actor, position, ship, seat, gear);
					}
					break;
				}
				case Message.Paid:
				{
					int token = packet.ReadInt();
					bool paid = packet.ReadBool();
					if (packet.GetPos() == packet.Size()) AcceptPayment(sender, actor, token, paid);
					break;
				}
			}
		}
		catch (Exception error)
		{
			AllInOnePlugin.Log.LogDebug(error.Message);
		}
	}

	private static void Wind(long player, Vector3 position, ZDOID id, uint revision, bool enabled)
	{
		var record = ZDOMan.instance.GetZDO(id);
		var prefab = ShipPrefab(record);
		if (!prefab || record.OwnerRevision != revision || record.GetLong(ZDOVars.s_user) != player ||
			record.GetBool(SaveKeys.ShipWindOn) == enabled || Vehicles.VehicleAuthority.IsReserved(id)) return;
		var helm = prefab.GetComponentInChildren<ShipControlls>(true);
		if (!helm) return;
		var point = Point(record, prefab.transform, helm.m_attachPoint ? helm.m_attachPoint : helm.transform);
		if (!(Vector3.Distance(position, point) <= 6f) || !PortalPermissions.CanChange(point, player)) return;
		var permit = Packet(Message.WindPermit);
		permit.Write(id);
		permit.Write((int)revision);
		permit.Write(player);
		permit.Write(enabled);
		SendTo(record.GetOwner(), permit);
	}

	private static void Anchor(long sender, long player, Vector3 playerPosition, ZDOID id, bool desired)
	{
		if (!SailingModule.AnchorEnabled.Value) return;
		var record = ZDOMan.instance.GetZDO(id);
		var prefab = ShipPrefab(record);
		var controls = prefab ? prefab.GetComponentInChildren<ShipControlls>(true) : null;
		if (!controls || BoatDismantle.Pending(id) || IsAnchorPending(id) || Vehicles.VehicleAuthority.IsReserved(id))
		{
			SendTo(sender, Packet(Message.Denied));
			return;
		}
		var worldPoint = Point(record, prefab.transform, controls.m_attachPoint ? controls.m_attachPoint : controls.transform);
		float range = Mathf.Clamp(controls.m_maxUseRange + .65f, 1.5f, 6f);
		if (!(Vector3.Distance(playerPosition, worldPoint) <= range) || !PortalPermissions.CanChange(worldPoint, player))
		{
			SendTo(sender, Packet(Message.Denied));
			return;
		}
		if (desired == ShipPhysics.Anchored(record)) return;
		var permit = Packet(Message.AnchorPermit);
		permit.Write(id);
		permit.Write((int)record.OwnerRevision);
		permit.Write(desired);
		if (SendTo(record.GetOwner(), permit)) AnchorsPending[id] = (desired, Time.unscaledTime + 2f, sender);
		else SendTo(sender, Packet(Message.Denied));
	}

	internal static bool IsAnchorPending(ZDOID id) =>
		AnchorsPending.TryGetValue(id, out var pending) && pending.Until > Time.unscaledTime;

	private static void PrepareRow(long sender, ZDOID actor, Vector3 actorPosition, ZDOID ship, int seat, int gear)
	{
		float now = Time.unscaledTime;
		if (!SailingModule.RowEnabled.Value || gear == 0 || gear < -1 || gear > 3 ||
			Pending.ContainsKey(sender) || NextStroke.TryGetValue(actor, out float readyAt) && now < readyAt) return;
		var record = ZDOMan.instance.GetZDO(ship);
		if (!CanRow(actor, actorPosition, record, seat, out _)) return;
		float cost = SailingModule.StrokeCost;
		var character = ZDOMan.instance.GetZDO(actor);
		float stamina = sender == ZNet.GetUID() ? Player.m_localPlayer.GetStamina() : character.GetFloat(ZDOVars.s_stamina);
		if (!(stamina >= cost) || Seats.TryGetValue((ship, seat), out var occupied) && occupied.Until > now && occupied.Actor != actor) return;
		var stroke = new Stroke(++serial, ship, actor, seat, gear, cost, stamina, now + 2.4f, false);
		NextStroke[actor] = now + SailingModule.StrokeInterval(gear) - .12f;
		Seats[(ship, seat)] = (actor, now + SailingModule.StrokeInterval(gear) + .25f);
		Pending[sender] = stroke;
		var payment = Packet(Message.Pay);
		payment.Write(stroke.Token);
		payment.Write(ship);
		payment.Write(seat);
		payment.Write(cost);
		if (!SendTo(sender, payment)) Pending.Remove(sender);
	}

	private static void AcceptPayment(long sender, ZDOID actor, int token, bool paid)
	{
		if (!Pending.TryGetValue(sender, out var stroke) || stroke.Token != token || stroke.Actor != actor || stroke.Paid) return;
		if (!paid || stroke.Expires < Time.unscaledTime) { Pending.Remove(sender); return; }
		stroke = stroke with { Paid = true };
		Pending[sender] = stroke;
		CompletePaidRow(sender, stroke);
	}

	private static void CompletePaidRow(long sender, Stroke stroke)
	{
		var actor = stroke.Actor;
		var ship = ZDOMan.instance?.GetZDO(stroke.Ship);
		if (!SailingModule.RowEnabled.Value || !Mathf.Approximately(SailingModule.StrokeCost, stroke.Cost) ||
			!PortalPermissions.PlayerFor(sender, out _, out var position, out _) || !CanRow(actor, position, ship, stroke.Seat, out int side))
		{
			Pending.Remove(sender);
			return;
		}
		// A payment reply alone does not release thrust. Observe the new stamina on the
		// character's vanilla ZDO first, allowing for briefly out-of-order replication.
		if (stroke.Cost > 0)
		{
			var character = ZDOMan.instance.GetZDO(actor);
			float stamina = sender == ZNet.GetUID() ? Player.m_localPlayer.GetStamina()
				: character.GetFloat(ZDOVars.s_stamina, float.PositiveInfinity);
			float tolerance = Mathf.Min(.4f, stroke.Cost * .25f);
			if (!(stamina <= stroke.StaminaBefore - stroke.Cost + tolerance)) return;
		}
		Pending.Remove(sender);

		var push = Packet(Message.Push);
		push.Write(stroke.Ship);
		push.Write((int)ship.OwnerRevision);
		push.Write(stroke.Gear);
		push.Write(actor);
		push.Write(side);
		if (!SendTo(ship.GetOwner(), push)) return;

		var visual = Packet(Message.Visual);
		visual.Write(stroke.Ship);
		visual.Write(actor);
		visual.Write(stroke.Gear);
		if (!Settings.Dedicated) SendTo(ZNet.GetUID(), visual);
		foreach (var peer in ZNet.instance.GetPeers())
			if (peer.IsReady() && (peer.m_uid == sender || Vector3.Distance(peer.m_refPos, ship.GetPosition()) < 96))
				SendTo(peer.m_uid, visual);
	}

	private static Ship ShipPrefab(ZDO record) =>
		record != null && record.IsValid() && ZNetScene.instance.GetPrefab(record.GetPrefab()) is GameObject prefab && prefab
			? prefab.GetComponent<Ship>() : null;

	private static Vector3 Point(ZDO record, Transform root, Transform part) =>
		record.GetPosition() + record.GetRotation() * root.InverseTransformPoint(part.position);

	private static bool CanRow(ZDOID actor, Vector3 actorPosition, ZDO ship, int index, out int side)
	{
		side = 0;
		var prefab = ShipPrefab(ship);
		var character = ZDOMan.instance.GetZDO(actor);
		if (!prefab || character == null || !character.IsValid() || ShipPhysics.Anchored(ship) ||
			IsAnchorPending(ship.m_uid) || Vehicles.VehicleAuthority.IsReserved(ship.m_uid) || !Oars.Matches(character.GetInt(ZDOVars.s_rightItem), ship.GetPrefab())) return false;
		var live = ZNetScene.instance.FindInstance(ship.m_uid)?.GetComponent<Ship>();
		var chairs = Oars.Chairs(live ? live : prefab);
		if (index < 0 || index >= chairs.Length || !Oars.IsBench(chairs[index])) return false;
		var chair = chairs[index];
		var root = live ? live.transform : prefab.transform;
		var seatPosition = root.InverseTransformPoint(chair.m_attachPoint.position);
		side = seatPosition.x < 0 ? -1 : 1;
		// Local attach point and the replicated vanilla chair pose are both cross-checked
		// against the authoritative peer position and actual equipped item.
		if (Player.m_localPlayer && Player.m_localPlayer.GetZDOID() == actor)
			return Oars.TryGetSeat(Player.m_localPlayer, out var localShip, out int localSeat) &&
				localShip.m_nview.GetZDO().m_uid == ship.m_uid && localSeat == index;
		var relativePosition = character.GetVec3(ZDOVars.s_relPosHash, Vector3.positiveInfinity);
		return !string.IsNullOrEmpty(chair.m_attachAnimation) &&
			character.GetConnectionZDOID(ZDOExtraData.ConnectionType.SyncTransform) == ship.m_uid &&
			character.GetBool(ZSyncAnimation.c_ZDOSalt + ZSyncAnimation.GetHash(chair.m_attachAnimation)) &&
			(relativePosition - seatPosition).sqrMagnitude <= .36f &&
			(actorPosition - Point(ship, root, chair.m_attachPoint)).sqrMagnitude <= 36;
	}

	private static void ReceivePermit(Connection state, ZPackage packet)
	{
		if (!NetworkProtocol.TryReadHeader(packet)) return;
		switch ((Message)packet.ReadByte())
		{
			case Message.WindPermit:
			{
				var id = packet.ReadZDOID();
				uint revision = (uint)packet.ReadInt();
				long user = packet.ReadLong();
				bool enabled = packet.ReadBool();
				if (packet.GetPos() == packet.Size()) ShipSenseWind.Apply(id, revision, user, enabled);
				break;
			}
			case Message.AnchorPermit:
			{
				var id = packet.ReadZDOID();
				uint revision = (uint)packet.ReadInt();
				bool desired = packet.ReadBool();
				if (packet.GetPos() == packet.Size()) ShipPhysics.SetAnchor(id, revision, desired);
				break;
			}
			case Message.Pay:
			{
				int token = packet.ReadInt();
				var shipId = packet.ReadZDOID();
				int seat = packet.ReadInt();
				float cost = packet.ReadSingle();
				if (packet.GetPos() != packet.Size() || token <= state.LastPay) return;
				state.LastPay = token;
				var local = Player.m_localPlayer;
				bool paid = local && !local.IsDead() && SailingModule.RowEnabled.Value && Mathf.Approximately(cost, SailingModule.StrokeCost) &&
					Oars.TryGetSeat(local, out var ship, out int localSeat) && ship.m_nview.GetZDO().m_uid == shipId && localSeat == seat &&
					!ShipPhysics.Anchored(ship.m_nview.GetZDO()) && local.GetStamina() >= cost;
				if (paid && cost > 0)
				{
					local.UseStamina(SailingModule.StaminaCost.Value);
					local.m_nview.GetZDO().Set(ZDOVars.s_stamina, local.GetStamina());
					ZDOMan.instance.ForceSendZDO(local.GetZDOID());
				}
				var result = Packet(Message.Paid);
				result.Write(token);
				result.Write(paid);
				SendToServer(result);
				break;
			}
			case Message.Push:
			{
				var id = packet.ReadZDOID();
				uint revision = (uint)packet.ReadInt();
				int gear = packet.ReadInt();
				var actor = packet.ReadZDOID();
				int side = packet.ReadInt();
				if (packet.GetPos() == packet.Size() && gear >= -1 && gear <= 3 && gear != 0 && !actor.IsNone() && side is -1 or 1)
					ShipPhysics.QueuePush(id, revision, gear, actor, side);
				break;
			}
			case Message.Visual:
			{
				var id = packet.ReadZDOID();
				var actor = packet.ReadZDOID();
				int gear = packet.ReadInt();
				if (!Settings.Dedicated && packet.GetPos() == packet.Size()) RowVisuals.Stroke(id, actor, gear);
				break;
			}
			case Message.AnchorChanged:
				Player.m_localPlayer?.Message(MessageHud.MessageType.Center,
					packet.ReadBool() ? Loc.T("sailing.anchorSet") : Loc.T("sailing.anchorRaised"));
				break;
			case Message.Denied:
				Player.m_localPlayer?.Message(MessageHud.MessageType.Center, Loc.T("sailing.denied"));
				break;
		}
	}
}
