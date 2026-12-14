using System;
using System.Collections.Generic;
using AllInOne;
using UnityEngine;
using static LongshipUpgrades.LongshipCustomizableParts;

namespace LongshipUpgrades;

// Grant the actual interacting player temporary exclusive access to the existing
// ship. Materials and the upgrade change together on that owner, after the grant.
internal static class ShipAuthority
{
	private sealed class Peer { internal int Last; }
	private sealed class Pending
	{
		internal LongshipPartController Part;
		internal int Serial, Key, Expected;
		internal float Deadline;
		internal bool Granted;
	}

	private static readonly PeerChannel<Peer> Connections = new(NetworkProtocol.ShipChange, Receive);
	private static readonly Dictionary<ZDOID, (int Key, int Before, float Until)> Busy = new();
	private static readonly List<ZDOID> Expired = new();
	private static int serial;
	private static Pending pending;
	private static ZNet session;
	private static float nextPoll;

	internal static void Tick()
	{
		var net = ZNet.instance;
		if (!ReferenceEquals(session, net))
		{
			session = net;
			Connections.Clear();
			pending = null;
			Busy.Clear();
			nextPoll = 0;
		}
		if (!net) return;
		float now = Time.unscaledTime;
		if (now >= nextPoll)
		{
			nextPoll = now + 0.5f;
			Connections.Activate();
			foreach (var pair in Busy)
			{
				var ship = ZDOMan.instance?.GetZDO(pair.Key);
				if (ship == null || now >= pair.Value.Until || ship.GetInt(pair.Value.Key) != pair.Value.Before)
					Expired.Add(pair.Key);
			}
			foreach (var id in Expired) Busy.Remove(id);
			Expired.Clear();
		}
		if (pending == null) return;
		var ticket = pending;
		if (!ticket.Part || !ticket.Part.m_nview || !ticket.Part.m_nview.IsValid() || now > ticket.Deadline)
		{
			Reject();
			return;
		}
		if (!ticket.Granted || !ticket.Part.m_nview.IsOwner()) return;
		pending = null;
		var record = ticket.Part.m_nview.GetZDO();
		var player = Player.m_localPlayer;
		if (!AllInOne.Settings.Ready || !player || player.IsDead() || !ticket.Part.isActiveAndEnabled ||
			!ticket.Part.InUseDistance(player) || record.GetInt(ticket.Key) != ticket.Expected ||
			ticket.Part.NextKey(record) != ticket.Key || !Allowed(record, ticket.Key) ||
			!PrivateArea.CheckAccess(ticket.Part.transform.position)) return;
		ticket.Part.Apply(player, record);
	}

	private static void Reject()
	{
		pending = null;
		if (Player.m_localPlayer) Player.m_localPlayer.Message(MessageHud.MessageType.Center, Loc.T("ship.busy"));
	}

	internal static bool Request(LongshipPartController part)
	{
		var net = ZNet.instance;
		if (!net || pending != null || !AllInOne.Settings.Ready) return false;
		var ship = part.m_nview.GetZDO();
		int key = part.NextKey(ship);
		if (key == 0 || !Allowed(ship, key)) return false;
		pending = new Pending { Part = part, Serial = ++serial, Key = key, Expected = ship.GetInt(key), Deadline = Time.unscaledTime + 3 };
		if (net.IsServer())
		{
			if (!Reserve(ZNet.GetUID(), ship.m_uid, key, pending.Expected)) { Reject(); return false; }
			pending.Granted = true;
		}
		else
		{
			var packet = NetworkProtocol.CreatePacket();
			packet.Write(serial);
			packet.Write(ship.m_uid);
			packet.Write(key);
			packet.Write(pending.Expected);
			net.GetServerPeer()?.m_rpc?.Invoke(NetworkProtocol.ShipChange, packet);
		}
		return true;
	}

	private static void Receive(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (!net || !AllInOne.Settings.Ready || packet == null || packet.Size() > 64 ||
			!Connections.TryGetValue(rpc, out var state) || !NetworkProtocol.TryReadHeader(packet)) return;
		var peer = net.GetPeer(rpc);
		if (peer == null || !peer.IsReady()) return;
		try
		{
			int token = packet.ReadInt();
			if (token <= state.Last) return;
			if (!net.IsServer())
			{
				if (net.GetServerPeer()?.m_rpc != rpc || pending?.Serial != token || packet.Size() - packet.GetPos() != 1) return;
				state.Last = token;
				if (packet.ReadBool()) pending.Granted = true;
				else Reject();
				return;
			}
			var id = packet.ReadZDOID();
			int key = packet.ReadInt(), expected = packet.ReadInt();
			if (packet.GetPos() != packet.Size()) return;
			state.Last = token;
			var reply = NetworkProtocol.CreatePacket();
			reply.Write(token);
			reply.Write(Reserve(peer.m_uid, id, key, expected));
			rpc.Invoke(NetworkProtocol.ShipChange, reply);
		}
		catch (Exception error) { AllInOnePlugin.Log.LogWarning(error.Message); }
	}

	internal static bool IsReserved(ZDOID id) =>
		Busy.TryGetValue(id, out var lease) && lease.Until > Time.unscaledTime ||
		pending is { Granted: true } && pending.Part && pending.Part.m_nview &&
			pending.Part.m_nview.IsValid() && pending.Part.m_nview.GetZDO().m_uid == id;

	private static bool Reserve(long sender, ZDOID id, int key, int expected)
	{
		if (!AllInOne.Settings.Ready || !ZNet.instance.IsServer() || ZDOMan.instance == null ||
			!WorldAccess.PlayerFor(sender, out long user, out var position, out _)) return false;
		var ship = ZDOMan.instance.GetZDO(id);
		if (!VehicleAccess.CanStart(ship) || ship.GetPrefab() != prefabInt ||
			ship.GetInt(key) != expected || !Allowed(ship, key) || Vector3.Distance(position, ship.GetPosition()) > 16 ||
			(LongshipUpgrades.onlyCreatorUpgrades.Value && ship.GetLong(ZDOVars.s_creator) != user) ||
			!WorldAccess.CanChange(ship, user)) return false;
		Busy[id] = (key, expected, Time.unscaledTime + 5);
		if (ship.GetOwner() != sender) ship.SetOwner(sender);
		if (sender != ZNet.GetUID()) ZDOMan.instance.ForceSendZDO(sender, id);
		return true;
	}

	private static bool Allowed(ZDO z, int key)
	{
		if (!z.GetBool(importedKey)) return false;
		if (key == s_sailStyle) return LongshipUpgrades.changeSail.Value;
		if (key == s_headStyle) return LongshipUpgrades.changeHead.Value;
		if (key == s_shieldsStyle) return LongshipUpgrades.changeShields.Value;
		if (key == s_tentStyle) return LongshipUpgrades.changeTent.Value && z.GetBool(s_tentUpgraded);
		if (key == s_tentDisabled) return LongshipUpgrades.tentRemovable.Value && z.GetBool(s_tentUpgraded);
		if (key == s_lanternDisabled) return LongshipUpgrades.lanternRemovable.Value && z.GetBool(s_lanternUpgraded);
		if (key == s_lightsDisabled) return LongshipUpgrades.lanternEnabled.Value && z.GetBool(s_lanternUpgraded);
		if (key == s_mastRemoved) return LongshipUpgrades.mastRemovable.Value;
		if (key == s_wispRemoved) return LongshipUpgrades.wispEnabled.Value && z.GetBool(s_wispUpgraded);
		if (key == s_turretsDisabled) return LongshipUpgrades.turretsEnabled.Value && z.GetBool(s_turretsUpgraded);
		if (z.GetBool(key)) return false;
		if (key == s_containerUpgradedLvl1) return LongshipUpgrades.containerEnabled.Value;
		if (key == s_containerUpgradedLvl2) return LongshipUpgrades.containerEnabled.Value && z.GetBool(s_containerUpgradedLvl1);
		if (key == s_healthUpgraded) return LongshipUpgrades.healthEnabled.Value;
		if (key == s_ashlandsUpgraded) return LongshipUpgrades.healthEnabled.Value && z.GetBool(s_healthUpgraded);
		if (key == s_mastUpgraded) return LongshipUpgrades.mastEnabled.Value;
		if (key == s_lanternUpgraded) return LongshipUpgrades.lanternEnabled.Value && z.GetBool(s_mastUpgraded);
		if (key == s_tentUpgraded) return LongshipUpgrades.tentEnabled.Value && z.GetBool(s_mastUpgraded);
		if (key == s_mapTableUpgraded) return LongshipUpgrades.ShipMapsEnabled;
		if (key == s_turretsUpgraded) return LongshipUpgrades.turretsEnabled.Value;
		return key == s_wispUpgraded && LongshipUpgrades.wispEnabled.Value;
	}
}
