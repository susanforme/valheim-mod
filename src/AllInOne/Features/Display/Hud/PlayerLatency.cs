using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using Valheim.UI;

namespace AllInOne.Display;

// Read-only, on demand. The server samples each connection at most once
// per interval even if several people have the player list open.
[HarmonyPatch(typeof(SessionPlayerList), "SetEntries")]
internal static class PlayerLatency
{
	private sealed class Sample
	{
		internal float NextRequest, NextSample, Sent, Expires;
		internal int Token, Ping = -1;
	}

	private const int Limit = 256;
	private static readonly PeerChannel<Sample> Channel = new(NetworkProtocol.PlayerLatency, Receive);
	private static readonly Dictionary<ZDOID, int> Values = new();
	private static readonly List<(TextMeshProUGUI Label, string Name, ZDOID Id)> Rows = new();
	private static SessionPlayerList menu;
	private static ZNet session;
	private static float next, expires;
	private static int sequence;

	[HarmonyPostfix]
	private static void AllInOne_PlayerPing(SessionPlayerList __instance, List<SessionPlayerListEntry> ____allPlayers)
	{
		Rows.Clear();
		menu = __instance;
		next = 0;
		if (!PeerSession.Current || !Player.m_localPlayer) return;
		var players = ZNet.instance.GetPlayerList();
		var ids = new Dictionary<Splatform.PlatformUserID, ZDOID>();
		foreach (var info in players) ids[info.m_userInfo.m_id] = info.m_characterID;
		foreach (var entry in ____allPlayers)
		{
			if (!entry) continue;
			if (!ids.TryGetValue(entry.User, out var id) && !entry.IsOwnPlayer) continue;
			if (entry.IsOwnPlayer) id = Player.m_localPlayer.GetZDOID();
			var label = entry._characterNameText;
			if (label && !id.IsNone()) Rows.Add((label, label.text, id));
		}
	}

	internal static void Tick()
	{
		var active = PeerSession.Current ? ZNet.instance : null;
		if (!ReferenceEquals(session, active))
		{
			session = active;
			Values.Clear();
			Rows.Clear();
			menu = null;
			next = expires = 0;
		}
		if (!active || !Settings.Ready) return;
		Channel.Activate();
		if (Settings.Dedicated || Rows.Count == 0) return;
		if (!menu) { Rows.Clear(); return; }
		if (!menu.isActiveAndEnabled || Time.unscaledTime < next) return;
		next = Time.unscaledTime + 2;
		if (session.IsServer())
		{
			if (Channel.Entries.Count == 0)
			{
				foreach (var row in Rows)
					if (row.Label) row.Label.text = row.Name;
				return;
			}
			SamplePeers();
			DisplayRows();
			return;
		}
		var server = session.GetServerPeer()?.m_rpc;
		if (server != null && Channel.ContainsKey(server)) server.Invoke(NetworkProtocol.PlayerLatency, Packet(0));
		if (Time.unscaledTime > expires) { Values.Clear(); DisplayRows(); }
	}

	private static void DisplayRows()
	{
		if (!menu || !menu.isActiveAndEnabled) return;
		foreach (var (label, name, id) in Rows)
		{
			if (!label) continue;
			string value = Values.TryGetValue(id, out int ms) && ms >= 0 ? Loc.T("hud.ping", ms) : Loc.T("hud.network.unavailable");
			label.text = name + "   " + value;
		}
	}

	private static ZPackage Packet(int code)
	{
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(code);
		return packet;
	}

	private static void SamplePeers()
	{
		Values.Clear();
		if (!Settings.Dedicated && Player.m_localPlayer) Values[Player.m_localPlayer.GetZDOID()] = 0;
		float now = Time.unscaledTime;
		foreach (var pair in Channel.Entries)
		{
			var rpc = pair.Key;
			var sample = pair.Value;
			var peer = PeerSession.GetPeer(rpc);
			if (peer == null || peer.m_uid == ZNet.GetUID() || peer.m_characterID.IsNone() || Values.Count >= Limit) continue;
			if (now >= sample.NextSample)
			{
				sample.NextSample = now + 1.8f;
				if (peer.m_socket is ZSteamSocket socket)
				{
					socket.GetConnectionQuality(out var local, out var remote, out int ping, out _, out _);
					var steam = new SteamSamples();
					steam.Add(ping, local, remote);
					sample.Ping = steam.Ping;
					sample.Expires = now + 5;
				}
				else
				{
					// PlayFab's local relay statistic cannot measure a specific peer.
					sample.Sent = now;
					sample.Token = sequence = sequence == int.MaxValue ? 1 : sequence + 1;
					rpc.Invoke(NetworkProtocol.PlayerLatency, Packet(sample.Token));
				}
			}
			Values[peer.m_characterID] = now <= sample.Expires ? sample.Ping : -1;
		}
	}

	// Zero requests a list, positive tokens measure a round trip. Negative
	// codes encode a bounded snapshot from the server, never a client report.
	private static void Receive(ZRpc rpc, ZPackage packet)
	{
		if (packet == null || packet.Size() < 8 || packet.Size() > 8 + Limit * 16 ||
			!NetworkProtocol.TryReadHeader(packet)) return;
		int code = packet.ReadInt();
		float now = Time.unscaledTime;
		if (ZNet.instance.IsServer())
		{
			if (packet.Size() != 8 || !Channel.TryGetValue(rpc, out var sample)) return;
			if (code > 0 && code == sample.Token)
			{
				sample.Token = 0;
				sample.Ping = Mathf.RoundToInt((now - sample.Sent) * 1000);
				sample.Expires = now + 5;
			}
			if (code != 0 || now < sample.NextRequest) return;
			sample.NextRequest = now + 1.5f;
			SamplePeers();
			var reply = Packet(-1 - Values.Count);
			foreach (var pair in Values) { reply.Write(pair.Key); reply.Write(pair.Value); }
			rpc.Invoke(NetworkProtocol.PlayerLatency, reply);
			return;
		}
		if (code > 0 && packet.Size() == 8) { rpc.Invoke(NetworkProtocol.PlayerLatency, Packet(code)); return; }
		if (!menu || !menu.isActiveAndEnabled || code >= 0 || code < -1 - Limit || packet.Size() != 8 + (-1 - code) * 16) return;
		Values.Clear();
		while (packet.GetPos() < packet.Size()) Values[packet.ReadZDOID()] = packet.ReadInt();
		expires = now + 5;
		DisplayRows();
	}
}
