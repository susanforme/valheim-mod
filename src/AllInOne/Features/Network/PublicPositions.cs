using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Networking;

// Server snapshots affect presentation only. Never modify the vanilla player
// list, write ZDOs or accept client-supplied position RPCs.
internal static class PublicPositions
{
	private const int MaxPlayers = 256;
	private const int EntryBytes = 12 + 12; // ZDOID + Vector3
	private static readonly Dictionary<ZDOID, Vector3> Snapshot = new();
	private static Dictionary<ZDOID, Track> tracks = new(), staging = new();
	private static float next, expires;
	private static bool sent;
	private static ZPackage broadcast;
	private static readonly Dictionary<ZDOID, Vector3> Published = new();

	private readonly struct Track
	{
		private readonly Vector3 from, to;
		private readonly float start, duration;

		internal Track(Vector3 from, Vector3 to, float start, float duration)
		{
			this.from = from;
			this.to = to;
			this.start = start;
			this.duration = duration;
		}

		internal Vector3 At(float now) => Vector3.Lerp(from, to, (now - start) / duration);
	}

	private static float Interval => NetworkSettings.Finite(NetworkSettings.Broadcast.Value, 0.5f);

	internal static void Reset()
	{
		next = expires = 0;
		sent = false;
		broadcast = null;
		Published.Clear();
		Snapshot.Clear();
		tracks.Clear();
		staging.Clear();
	}

	internal static void Remove(ZNetPeer peer)
	{
		if (peer.m_server) Reset();
		else
		{
			tracks.Remove(peer.m_characterID);
			next = 0;
		}
	}

	internal static void Tick(ZNet net, float now)
	{
		if (!NetworkSettings.Share || net.m_peers.Count == 0)
		{
			if (sent || tracks.Count != 0 || next != 0) Reset();
			return;
		}
		if (tracks.Count != 0 && (now >= expires || !NetworkSettings.Interpolate)) tracks.Clear();
		if (!net.IsServer() || now < next) return;
		next = now + Interval;
		Snapshot.Clear();
		if (!Settings.Dedicated && net.m_publicReferencePosition && !net.m_characterID.IsNone() && !DevcommandsCompat.HideHost)
		{
			var host = net.GetReferencePosition();
			if (WorldUpdates.Valid(host)) Snapshot[net.m_characterID] = host;
		}
		foreach (var peer in net.m_peers)
		{
			if (Snapshot.Count >= MaxPlayers) break;
			if (peer.IsReady() && peer.m_publicRefPos && WorldUpdates.TryPlayer(peer, out var position))
				Snapshot[peer.m_characterID] = position;
		}
		if (!sent && Snapshot.Count == 0) return;
		sent = Snapshot.Count > 0;
		if (NetworkSettings.Interpolate) Commit(now);
		// Keep sending at the configured cadence, including to late arrivals.
		// Only reuse the serialized packet if every public ID and coordinate matches.
		if (!Unchanged())
		{
			broadcast = NetworkProtocol.CreatePacket();
			broadcast.Write(Snapshot.Count);
			Published.Clear();
			foreach (var pair in Snapshot)
			{
				broadcast.Write(pair.Key);
				broadcast.Write(pair.Value);
				Published.Add(pair.Key, pair.Value);
			}
		}
		broadcast.SetPos(0);
		foreach (var peer in net.m_peers)
			if (peer.IsReady() && peer.m_rpc.IsConnected())
				peer.m_rpc.Invoke(NetworkProtocol.PublicPositions, broadcast);
	}

	private static bool Unchanged()
	{
		if (broadcast == null || Published.Count != Snapshot.Count) return false;
		foreach (var pair in Snapshot)
			if (!Published.TryGetValue(pair.Key, out var position) || !position.Equals(pair.Value)) return false;
		return true;
	}

	internal static void Receive(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (!net || net.IsServer() || net.GetServerPeer()?.m_rpc != rpc || !NetworkSettings.Interpolate) return;
		if (ReadSnapshot(packet)) Commit(Time.unscaledTime);
	}

	private static bool ReadSnapshot(ZPackage packet)
	{
		Snapshot.Clear();
		if (!NetworkProtocol.TryReadHeader(packet) || packet.Size() - packet.GetPos() < sizeof(int)) return false;
		int count = packet.ReadInt();
		if (count < 0 || count > MaxPlayers || packet.Size() - packet.GetPos() != count * EntryBytes) return false;
		for (int i = 0; i < count; i++)
		{
			var id = packet.ReadZDOID();
			var pos = packet.ReadVector3();
			if (id.IsNone() || !WorldUpdates.Valid(pos) || Snapshot.ContainsKey(id)) return false;
			Snapshot.Add(id, pos);
		}
		return true;
	}

	private static void Commit(float now)
	{
		float interval = Interval;
		float snap = NetworkSettings.Finite(NetworkSettings.Teleport.Value, 50);
		foreach (var pair in Snapshot)
		{
			Vector3 from = pair.Value;
			if (now < expires && tracks.TryGetValue(pair.Key, out var last))
			{
				var current = last.At(now);
				if ((current - pair.Value).sqrMagnitude < snap * snap) from = current;
			}
			staging.Add(pair.Key, new Track(from, pair.Value, now, interval));
		}
		(tracks, staging) = (staging, tracks);
		staging.Clear();
		expires = now + interval * 3;
	}

	internal static bool Sample(ZDOID id, float now, out Vector3 pos)
	{
		pos = default;
		if (now >= expires || !tracks.TryGetValue(id, out var track)) return false;
		pos = track.At(now);
		return true;
	}
}
