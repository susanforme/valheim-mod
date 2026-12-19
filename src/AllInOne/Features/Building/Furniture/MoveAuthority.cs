using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AllInOne.Furniture;

// A lease gives permission to preview one existing object. It never transfers ZDO
// ownership. On commit only its current simulator writes the new pose, so an
// inventory save in flight cannot be overwritten with the server's older copy.
internal static class MoveAuthority
{
	private enum Op { Pick, Release, Place, Apply, Reply }
	private sealed class Lease
	{
		internal ZRpc Connection;
		internal int Token, Tool;
		internal long Sender, User, Previous, Expected;
		internal ZDOID Id, Character;
		internal Vector3 From, To;
		internal float Until;
	}
	private sealed class PeerState
	{
		internal int LastToken;
		internal float Retry;
	}
	private static readonly PeerChannel<PeerState> Peers = new(NetworkProtocol.MoveFurniture, Receive);
	private static readonly Dictionary<ZDOID, Lease> Leases = new();
	private static readonly PeerState Host = new();
	private static float nextCheck;

	internal static void Clear()
	{
		Peers.Clear();
		Leases.Clear();
		Host.LastToken = 0;
		Host.Retry = nextCheck = 0;
	}

	internal static void Tick()
	{
		if (Time.unscaledTime < nextCheck) return;
		nextCheck = Time.unscaledTime + .2f;
		var net = ZNet.instance;
		Peers.Activate();
		if (!net.IsServer() || Leases.Count == 0) return;
		foreach (var lease in Leases.Values.ToArray())
		{
			var record = ZDOMan.instance.GetZDO(lease.Id);
			bool done = lease.Expected != 0 && record != null && record.IsValid() &&
				record.GetLong(SaveKeys.MovedFurniture) == lease.Expected && record.GetPosition() == lease.To;
			if (!done && MoveModule.Active && Time.unscaledTime < lease.Until && record != null &&
				record.IsValid() && record.GetLong(SaveKeys.MovedFurniture) == lease.Previous &&
				(lease.Expected != 0 || (Actor(lease, out var position) &&
					Vector3.Distance(position, lease.From) <= MoveModule.Carry))) continue;
			Leases.Remove(lease.Id);
			if (done) LineNetwork.Moved(record);
			Reply(lease, done, done);
		}
	}

	private static ZPackage Packet(Op op, int token, ZDOID id)
	{
		var p = NetworkProtocol.CreatePacket();
		p.Write((int)op);
		p.Write(token);
		p.Write(id);
		return p;
	}

	internal static void Pick(int token, ZDOID id, Vector3 from, long previous)
	{
		var p = Packet(Op.Pick, token, id);
		p.Write(from);
		p.Write(previous);
		Send(p);
	}

	internal static void Place(int token, ZDOID id, Vector3 to, Quaternion rotation)
	{
		var p = Packet(Op.Place, token, id);
		p.Write(to);
		p.Write(rotation);
		Send(p);
	}

	internal static void Release(int token, ZDOID id) => Send(Packet(Op.Release, token, id));

	private static void Send(ZPackage p)
	{
		var net = ZNet.instance;
		if (net.IsServer())
		{
			p.SetPos(0);
			Receive(null, p);
		}
		else net.GetServerPeer()?.m_rpc?.Invoke(NetworkProtocol.MoveFurniture, p);
	}

	private static void Reply(Lease lease, bool success, bool placed = false)
	{
		if (lease.Connection == null)
		{
			MoveModule.Reply(lease.Token, lease.Id, success, placed);
			return;
		}
		var p = Packet(Op.Reply, lease.Token, lease.Id);
		p.Write(success);
		p.Write(placed);
		if (lease.Connection.IsConnected() && ZNet.instance.GetPeer(lease.Sender)?.m_rpc == lease.Connection)
			lease.Connection.Invoke(NetworkProtocol.MoveFurniture, p);
	}

	private static void Receive(ZRpc rpc, ZPackage p)
	{
		var net = ZNet.instance;
		if (!net || !ZNetScene.instance || ZDOMan.instance == null || !Settings.Ready || p == null ||
			p.Size() > 128 || !NetworkProtocol.TryReadHeader(p)) return;
		try
		{
			var op = (Op)p.ReadInt();
			int token = p.ReadInt();
			var id = p.ReadZDOID();
			if (token <= 0 || id.IsNone()) return;
			if (!net.IsServer())
			{
				if (rpc == null || net.GetServerPeer()?.m_rpc != rpc) return;
				if (op == Op.Reply) MoveModule.Reply(token, id, p.ReadBool(), p.ReadBool());
				if (op == Op.Apply && MoveModule.Active)
				{
					var approved = new Lease { Id = id, User = p.ReadLong(), Previous = p.ReadLong(),
						Expected = p.ReadLong(), From = p.ReadVector3(), To = p.ReadVector3(), Tool = p.ReadInt() };
					var rotation = p.ReadQuaternion();
					int revision = p.ReadInt();
					long until = p.ReadLong();
					if (p.GetPos() == p.Size() && net.GetTime().Ticks <= until)
						Apply(approved, rotation, revision);
				}
				return;
			}

			// Direct, connection-bound RPC. The packet cannot choose the sending player.
			var peer = PeerSession.GetClient(rpc);
			PeerState state = Host;
			if (rpc != null && (peer == null ||
				!Peers.TryGetValue(rpc, out state))) return;
			if (rpc == null && (Settings.Dedicated || !Player.m_localPlayer)) return;
			var sender = peer?.m_uid ?? ZNet.GetUID();
			if (op == Op.Pick)
			{
				if (token <= state.LastToken || Time.unscaledTime < state.Retry) return;
				state.LastToken = token;
				state.Retry = Time.unscaledTime + .15f;
				var lease = new Lease { Id = id, Token = token, Sender = sender, Connection = rpc, From = p.ReadVector3(), Previous = p.ReadLong(),
					Character = peer?.m_characterID ?? Player.m_localPlayer.GetZDOID(), Until = Time.unscaledTime + 120f };
				bool accepted = p.GetPos() == p.Size() && Start(lease);
				if (accepted) Leases.Add(id, lease);
				Reply(lease, accepted);
				return;
			}
			if (!Leases.TryGetValue(id, out var current) || current.Sender != sender || current.Connection != rpc ||
				current.Token != token || current.Expected != 0) return;
			if (op == Op.Release) Leases.Remove(id);
			if (op != Op.Place) return;
			current.To = p.ReadVector3();
			var rot = p.ReadQuaternion();
			if (p.GetPos() == p.Size() && Commit(current, rot)) return;
			Leases.Remove(id);
			Reply(current, false);
		}
		catch (Exception error)
		{
			AllInOnePlugin.Log.LogDebug("Invalid move request " + error.Message);
		}
	}

	private static bool Actor(Lease lease, out Vector3 position)
	{
		position = default;
		if (lease.Character.IsNone() || !WorldAccess.PlayerFor(lease.Sender, out var user, out position) ||
			user != lease.User) return false;
		if (lease.Connection != null)
		{
			var peer = ZNet.instance.GetPeer(lease.Connection);
			if (peer == null || peer.m_uid != lease.Sender || peer.m_characterID != lease.Character) return false;
		}
		var actor = ZDOMan.instance.GetZDO(lease.Character);
		return actor != null && actor.IsValid() && actor.GetOwner() == lease.Sender &&
			actor.GetInt(ZDOVars.s_rightItem) == lease.Tool && actor.GetFloat(ZDOVars.s_health, 1f) > 0;
	}

	private static bool Start(Lease lease)
	{
		if (!MoveModule.Active || Leases.ContainsKey(lease.Id) || Leases.Values.Any(l => l.Sender == lease.Sender) ||
			!WorldAccess.PlayerFor(lease.Sender, out lease.User, out _)) return false;
		var actor = ZDOMan.instance.GetZDO(lease.Character);
		if (actor == null || !actor.IsValid()) return false;
		lease.Tool = actor.GetInt(ZDOVars.s_rightItem);
		return Actor(lease, out var position) && Vector3.Distance(position, lease.From) <= MoveModule.Grip &&
			Source(lease, out _, out _);
	}

	private static bool Source(Lease lease, out ZDO record, out GameObject prefab)
	{
		prefab = null;
		record = ZDOMan.instance.GetZDO(lease.Id);
		if (record == null || !record.IsValid() || record.GetPosition() != lease.From ||
			record.GetLong(SaveKeys.MovedFurniture) != lease.Previous || record.GetFloat(ZDOVars.s_health, 1f) <= 0) return false;
		prefab = ZNetScene.instance.GetPrefab(record.GetPrefab());
		if (!MoveModule.Allowed(prefab, record, lease.User, lease.Tool) ||
			!WorldAccess.CanChange(record, lease.User) || Location.IsInsideNoBuildLocation(lease.From)) return false;
		var live = ZNetScene.instance.FindInstance(lease.Id);
		return !live || Available(live, lease.User);
	}

	private static bool Available(GameObject live, long user)
	{
		foreach (var box in live.GetComponentsInChildren<Container>(true))
			if (!ContainerAccess.AllowsLive(box, user) || box.IsInUse() || (box.m_open && box.m_open.activeSelf)) return false;
		return true;
	}

	private static bool Commit(Lease lease, Quaternion rotation)
	{
		if (!MoveModule.Active || Time.unscaledTime >= lease.Until ||
			!(Mathf.Abs(Quaternion.Dot(rotation, rotation) - 1f) < .001f) ||
			!Actor(lease, out var position) || !(Vector3.Distance(position, lease.To) <= MoveModule.Grip) ||
			!(Vector3.Distance(lease.From, lease.To) <= MoveModule.Carry) ||
			!(Vector3.Distance(position, lease.From) <= MoveModule.Carry) ||
			!Source(lease, out var record, out var prefab) || !PlacementRules.CanChange(lease.To, lease.User) ||
			!StationCoverage.CanPlace(prefab.GetComponent<Piece>(), lease.To, lease.Id)) return false;
		// The sign bit records an identity rotation, which vanilla omits on the wire.
		lease.Expected = (lease.Previous & long.MaxValue) + 1;
		if (rotation.eulerAngles == Vector3.zero) lease.Expected |= long.MinValue;
		lease.Until = Time.unscaledTime + 7;
		if (record.IsOwner()) return Apply(lease, rotation, record.OwnerRevision);
		// A headless server may only have the ZDO. The simulator must
		// always have the live object and recheck before changing it.
		var live = ZNetScene.instance.FindInstance(lease.Id);
		if (live && !Destination(live, lease.To, rotation)) return false;
		var owner = ZNet.instance.GetPeer(record.GetOwner());
		if (owner == null || !owner.IsReady() || !Peers.ContainsKey(owner.m_rpc)) return false;
		var p = Packet(Op.Apply, lease.Token, lease.Id);
		p.Write(lease.User);
		p.Write(lease.Previous);
		p.Write(lease.Expected);
		p.Write(lease.From);
		p.Write(lease.To);
		p.Write(lease.Tool);
		p.Write(rotation);
		p.Write((int)record.OwnerRevision);
		p.Write(ZNet.instance.GetTime().AddSeconds(5).Ticks);
		owner.m_rpc.Invoke(NetworkProtocol.MoveFurniture, p);
		return true;
	}

	private static bool Destination(GameObject live, Vector3 target, Quaternion rotation)
	{
		if (!StationGround.Ready || !live || !live.TryGetComponent(out Piece piece)) return false;
		if (!StationGround.Enabled) return true;
		var footing = StationGround.ForMove(piece);
		return footing == null || footing.CanMoveTo(piece, target, rotation);
	}

	private static bool Apply(Lease lease, Quaternion rotation, int revision)
	{
		var record = ZDOMan.instance.GetZDO(lease.Id);
		if (record == null || !record.IsValid() || !record.IsOwner() || record.OwnerRevision != revision ||
			record.GetLong(SaveKeys.MovedFurniture) != lease.Previous || record.GetPosition() != lease.From ||
			!MoveModule.Allowed(ZNetScene.instance.GetPrefab(record.GetPrefab()), record, lease.User, lease.Tool)) return false;
		var live = ZNetScene.instance.FindInstance(lease.Id);
		if (!Destination(live, lease.To, rotation) || !Available(live, lease.User) ||
			!WardAccess.Allows(lease.From, lease.User) || !WardAccess.Allows(lease.To, lease.User) ||
			Location.IsInsideNoBuildLocation(lease.From) || Location.IsInsideNoBuildLocation(lease.To)) return false;
		record.SetPosition(lease.To);
		record.SetRotation(rotation);
		record.Set(SaveKeys.MovedFurniture, lease.Expected);
		ZDOMan.instance.ForceSendZDO(lease.Id);
		SyncMovedPiece.Refresh(record);
		return true;
	}
}
