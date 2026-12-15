using System;
using AllInOne;
using AllInOne.Networking;
using UnityEngine;

internal static class PositionTests
{
	internal static void Run()
	{
		var net = ZNet.instance = new ZNet(true);
		var peer = new ZNetPeer { m_characterID = new(2) };
		net.Peers.Add(peer);
		Settings.Dedicated = false;
		PublicPositions.Tick(net, 0);
		var packet = peer.m_rpc.Last;
		if (peer.m_rpc.Sent != 1 || !NetworkProtocol.TryReadHeader(packet) || packet.ReadInt() != 1 ||
			packet.ReadZDOID() != net.m_characterID || PublicPositions.Sample(net.m_characterID, 0, out _))
			throw new Exception("Host smoothing preference affected broadcast, private position or local tracks.");

		Settings.Dedicated = true;
		peer.m_publicRefPos = true;
		PublicPositions.Tick(net, 1);
		packet = peer.m_rpc.Last;
		if (peer.m_rpc.Sent != 2 || !NetworkProtocol.TryReadHeader(packet) || packet.ReadInt() != 1 ||
			packet.ReadZDOID() != peer.m_characterID) throw new Exception("Dedicated server did not publish the public position.");
		PublicPositions.Tick(net, 1.5f);
		if (peer.m_rpc.Sent != 3 || !ReferenceEquals(peer.m_rpc.Last, packet))
			throw new Exception("Unchanged positions should reuse the packet at the same cadence.");
		peer.m_publicRefPos = false;
		PublicPositions.Tick(net, 2f);
		if (peer.m_rpc.Sent != 4 || !NetworkProtocol.TryReadHeader(peer.m_rpc.Last) || peer.m_rpc.Last.ReadInt() != 0)
			throw new Exception("Private position remained in broadcast.");
		Settings.Dedicated = false;
		PublicPositions.Reset();
		net = ZNet.instance = new ZNet(false);
		peer.m_server = true;
		net.Peers.Add(peer);
		packet.SetPos(0);
		PublicPositions.Receive(peer.m_rpc, packet);
		if (packet.GetPos() != 0) throw new Exception("Disabled smoothing consumed a snapshot.");
		NetworkSettings.Interpolate = true;
		PublicPositions.Receive(new ZRpc(), packet);
		if (packet.GetPos() != 0) throw new Exception("Foreign snapshot accepted.");
		Time.unscaledTime = 2;
		PublicPositions.Receive(peer.m_rpc, packet);
		if (!PublicPositions.Sample(peer.m_characterID, 2, out _)) throw new Exception("Missing public marker.");
		void Move(float x, float now)
		{
			var update = NetworkProtocol.CreatePacket();
			update.Write(1);
			update.Write(peer.m_characterID);
			update.Write(new Vector3(x, 0, 0));
			update.SetPos(0);
			Time.unscaledTime = now;
			PublicPositions.Receive(peer.m_rpc, update);
		}
		Move(20, 2.5f);
		if (!PublicPositions.Sample(peer.m_characterID, 2.75f, out var half) || half.x != 10)
			throw new Exception("Short marker movement was not interpolated.");
		Move(70, 3);
		if (!PublicPositions.Sample(peer.m_characterID, 3, out var snap) || snap.x != 70)
			throw new Exception("Marker did not snap at the distance threshold.");
		NetworkSettings.Interpolate = false;
		PublicPositions.Tick(net, 3);
		if (PublicPositions.Sample(peer.m_characterID, 3, out _)) throw new Exception("Disabled smoothing kept stale tracks.");
		PublicPositions.Reset();
		Console.WriteLine("Public position broadcasts and client marker preferences passed.");
	}
}

namespace AllInOne.Networking
{
	internal static class NetworkSettings
	{
		internal static bool Share => true;
		internal static bool Interpolate;
		internal static readonly Option Broadcast = new(0.5f), Teleport = new(50);
		internal record Option(float Value);
		internal static float Finite(float value, float fallback) => float.IsFinite(value) ? value : fallback;
	}
	internal static class DevcommandsCompat { internal static bool HideHost => false; }
	internal static class WorldUpdates
	{
		internal static bool Valid(Vector3 pos) => true;
		internal static bool TryPlayer(ZNetPeer peer, out Vector3 position) { position = default; return true; }
	}
}
