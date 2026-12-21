using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Networking;

// Inspect only the current roster. Missing public pins are never evidence that
// a player has left, and a map position alone must never create a character.
internal static class RemotePlayers
{
	private enum Fault { None, Missing, Sector, Orphan, Inactive, Drift }
	private sealed class Sample
	{
		internal Fault Problem;
		internal ZDO Data;
		internal ZNetView View;
		internal float Since, Seen, Retry, Sent;
		internal int Token;
		internal Vector3 Position;
	}

	private sealed class Connection { internal float Next; }
	private static readonly PeerChannel<Connection> Channel = new(NetworkProtocol.PlayerRefresh, Request,
		NetworkProtocol.PlayerPresent, Confirm);
	private static readonly Dictionary<ZDOID, Sample> Pending = new();
	private static readonly List<ZDOID> Expired = new();
	private static int sequence;
	private const float Radius = 48f;

	internal static void Reset()
	{
		Channel.Clear();
		Pending.Clear();
		Expired.Clear();
	}

	internal static void Disconnect(ZNetPeer peer)
	{
		if (peer.m_server) Pending.Clear();
		else Pending.Remove(peer.m_characterID);
	}

	internal static void Tick(ZNet net, float now)
	{
		if (!PeerSession.Current || !ZNetScene.instance || ZDOMan.instance == null) return;
		Channel.Activate();
		if (Settings.Dedicated) return;
		if (!Observing(net))
		{
			Pending.Clear();
			return;
		}
		bool sent = false;
		foreach (var info in net.GetPlayerList())
		{
			var id = info.m_characterID;
			if (id.IsNone() || id == net.LocalPlayerCharacterID) continue;
			var fault = Inspect(info, out var data, out var view);
			if (!Pending.TryGetValue(id, out var sample))
			{
				if (fault == Fault.None) continue;
				Pending.Add(id, sample = new Sample());
			}
			if (sample.Problem != fault || !ReferenceEquals(sample.Data, data) ||
				!ReferenceEquals(sample.View, view) || now - sample.Seen > 2.5f)
			{
				sample.Problem = fault;
				sample.Data = data;
				sample.View = view;
				sample.Since = now;
				sample.Token = 0;
			}
			sample.Seen = now;
			if (fault == Fault.None || now - sample.Since < 3 || now < sample.Retry || sent) continue;
			if (net.IsServer())
			{
				if (fault != Fault.Missing && fault != Fault.Sector && Nearby(net, id, Player.m_localPlayer.transform.position, out _))
				{
					sample.Retry = now + 20;
					sent = true;
					Recover(id, fault, view);
				}
				continue;
			}
			var rpc = net.GetServerPeer()?.m_rpc;
			if (rpc == null || !Channel.ContainsKey(rpc)) continue;
			sample.Token = sequence = sequence == int.MaxValue ? 1 : sequence + 1;
			sample.Sent = now;
			sample.Retry = now + 15;
			sample.Position = data?.GetPosition() ?? Vector3.zero;
			var packet = NetworkProtocol.CreatePacket();
			packet.Write(id);
			packet.Write(sample.Token);
			packet.Write((byte)fault);
			if (fault == Fault.Sector) packet.Write(sample.Position);
			rpc.Invoke(NetworkProtocol.PlayerRefresh, packet);
			sent = true;
		}
		foreach (var pair in Pending)
			if (pair.Value.Seen != now || pair.Value.Problem == Fault.None && now >= pair.Value.Retry)
				Expired.Add(pair.Key);
		foreach (var id in Expired) Pending.Remove(id);
		Expired.Clear();
	}

	private static bool Observing(ZNet net)
	{
		var local = Player.m_localPlayer;
		return net.GetPeers().Count > 0 && local && local.m_nview && local.m_nview.IsValid() &&
			local.m_nview.IsOwner() && !local.IsDead() && !local.IsTeleporting() && !local.InIntro() &&
			!local.m_isLoading && ZoneSystem.instance && ZNetScene.instance && ZDOMan.instance != null;
	}

	private static bool Eligible(ZDO data) =>
		data.IsValid() && data.HasOwner() && !data.Persistent && !DevcommandsCompat.HidePeer(data) &&
		!data.GetBool(ZDOVars.s_dead) && !data.GetBool(ZDOVars.s_inBed) && data.GetFloat(ZDOVars.s_health, 1) > 0 &&
		data.GetConnectionZDOID(ZDOExtraData.ConnectionType.SyncTransform).IsNone();

	private static Fault Inspect(ZNet.PlayerInfo info, out ZDO data, out ZNetView view)
	{
		view = null;
		var origin = Player.m_localPlayer.transform.position;
		data = ZDOMan.instance.GetZDO(info.m_characterID);
		if (data != null && (data.IsOwner() || !Eligible(data))) return Fault.None;
		if (data == null || !WorldAccess.Within(origin, data.GetPosition(), Radius))
			return info.m_publicPosition && WorldAccess.Within(origin, info.m_position, Radius) ? Fault.Missing : Fault.None;
		if (!ZNetScene.InActiveArea(data.GetPosition(), origin)) return Fault.None;
		if (data.OutsideZones)
			return info.m_publicPosition && !WorldAccess.Within(origin, info.m_position, Radius) ? Fault.None : Fault.Sector;
		view = ZNetScene.instance.FindInstance(data);
		if (!view) return data.Created ? Fault.Orphan : Fault.None;
		if (!ReferenceEquals(view.GetZDO(), data) || !view.TryGetComponent<Player>(out var player) ||
			player == Player.m_localPlayer || player.m_nview != view || player.IsTeleporting() || player.InIntro() ||
			player.InGhostMode() || player.IsAttached() || player.GetStandingOnShip()) return Fault.None;
		var visual = player.GetVisual();
		if (!player.isActiveAndEnabled || !visual || !player.m_animator ||
			(!visual.activeSelf && visual.name == "Visual")) return Fault.Inactive;
		return WorldAccess.Within(player.transform.position, data.GetPosition(), 16f) ? Fault.None : Fault.Drift;
	}

	// Never infer the sender or an arbitrary object's owner from the request.
	private static bool Nearby(ZNet net, ZDOID id, Vector3 observer, out ZDO data)
	{
		data = null;
		if (!Settings.Dedicated && id == net.LocalPlayerCharacterID)
		{
			var host = Player.m_localPlayer;
			if (!host || !host.m_nview || !host.m_nview.IsValid() || !host.m_nview.IsOwner() ||
				host.IsTeleporting() || host.InIntro() || host.InGhostMode() || host.IsAttached()) return false;
			data = host.m_nview.GetZDO();
		}
		else
		{
			foreach (var peer in net.GetPeers())
				if (peer.m_characterID == id && WorldAccess.RemotePlayer(peer, out _, out _, out data)) break;
		}
		return data != null && data.m_uid == id && Eligible(data) &&
			WorldAccess.Within(observer, data.GetPosition(), Radius) && ZNetScene.InActiveArea(data.GetPosition(), observer);
	}

	private static void Request(ZRpc rpc, ZPackage packet)
	{
		var sender = PeerSession.GetClient(rpc);
		if (sender == null || !Channel.TryGetValue(rpc, out var state) || Time.unscaledTime < state.Next ||
			!NetworkProtocol.TryReadHeader(packet) || packet.Size() - packet.GetPos() < 17) return;
		state.Next = Time.unscaledTime + .5f;
		var id = packet.ReadZDOID();
		int token = packet.ReadInt();
		var fault = (Fault)packet.ReadByte();
		if (id.IsNone() || id == sender.m_characterID || token <= 0 || fault is < Fault.Missing or > Fault.Drift ||
			packet.Size() - packet.GetPos() != (fault == Fault.Sector ? 12 : 0) ||
			!WorldAccess.RemotePlayer(sender, out _, out var origin, out _) ||
			!Nearby(ZNet.instance, id, origin, out var data)) return;

		if (fault == Fault.Missing || fault == Fault.Sector && data.GetPosition() != packet.ReadVector3())
		{
			// ForceSend alone still calls ShouldSend. Forget only this peer's
			// receipt and let the normal range, priority and bandwidth checks run.
			ZDOMan.instance.FindPeer(sender)?.m_zdos.Remove(id);
			return;
		}
		var reply = NetworkProtocol.CreatePacket();
		reply.Write(id);
		reply.Write(token);
		rpc.Invoke(NetworkProtocol.PlayerPresent, reply);
	}

	private static void Confirm(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (!net || net.IsServer() || net.GetServerPeer()?.m_rpc != rpc || !Observing(net) ||
			!NetworkProtocol.TryReadHeader(packet) || packet.Size() - packet.GetPos() != 16) return;
		var id = packet.ReadZDOID();
		if (!Pending.TryGetValue(id, out var sample) || sample.Token == 0 || sample.Token != packet.ReadInt() ||
			Time.unscaledTime - sample.Sent > 4) return;
		sample.Token = 0;
		foreach (var info in net.GetPlayerList())
		{
			if (info.m_characterID != id) continue;
			if (Inspect(info, out var data, out var view) != sample.Problem || !ReferenceEquals(data, sample.Data) ||
				!ReferenceEquals(view, sample.View)) return;
			if (sample.Problem == Fault.Sector && data.GetPosition() != sample.Position) return;
			Recover(id, sample.Problem, view);
			return;
		}
	}

	private static void Recover(ZDOID id, Fault problem, ZNetView view)
	{
		var data = ZDOMan.instance.GetZDO(id);
		if (data == null || data.IsOwner() || !Eligible(data)) return;
		var scene = ZNetScene.instance;
		if (problem == Fault.Sector)
		{
			if (ZNet.instance.IsServer() || !data.OutsideZones) return;
			var index = data.GetSectorIndex();
			if (index.Sector == 0) return;
			// Vanilla skips SetSector on identical coordinates. Only re-index
			// this verified remote record, without changing position or revision.
			ZDOMan.instance.RemoveFromSector(data, ZoneSystem.SectorZero);
			data.OutsideZones = false;
			ZDOMan.instance.AddToSector(data, index);
			CommunityPatch.SectorChanges.Changed();
		}
		else if (problem == Fault.Orphan)
		{
			if (scene.FindInstance(data) || !data.Created) return;
			foreach (var player in Player.GetAllPlayers())
				if (player && player.m_nview && ReferenceEquals(player.m_nview.GetZDO(), data))
				{
					scene.AddInstance(data, player.m_nview);
					return;
				}
			scene.m_instances.Remove(data);
			data.Created = false;
		}
		else if (problem is Fault.Inactive or Fault.Drift && view && ReferenceEquals(view.GetZDO(), data))
		{
			// The normal unload path clears Created. Never spawn a second
			// character, take ownership, or send a destroy RPC.
			scene.Destroy(view.gameObject);
		}
		else return;
		AllInOnePlugin.Log.LogWarning($"Recovered remote player {id} ({problem}).");
	}
}
