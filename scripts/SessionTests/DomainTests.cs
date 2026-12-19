using System;
using AllInOne;
using AllInOne.Sailing;
using UnityEngine;

internal static class DomainTests
{
	internal static void Run()
	{
		CompressionTests.Run();
		Settings.Dedicated = true;
		ZNet.instance = new ZNet(true);
		var client = new ZNetPeer();
		ZNet.instance.Peers.Add(client);
		var second = new ZNetPeer { m_uid = 3 };
		ZNet.instance.Peers.Add(second);
		PeerSession.Tick();
		for (int i = 0; i < 100; i++) { ShipSession.Tick(); MapDomain.Tick(); }
		if (!client.m_rpc.Has(NetworkProtocol.MapShare)) throw new Exception("Dedicated map relay missing.");
		static ZPackage MapDelta(int count)
		{
			var packet = NetworkProtocol.CreatePacket();
			packet.Write((byte)1);
			packet.Write(count);
			packet.Write(42);
			packet.SetPos(0);
			return packet;
		}
		MapShare.Enabled = false;
		client.m_rpc.Send(NetworkProtocol.MapShare, MapDelta(1));
		MapShare.Enabled = true;
		client.m_rpc.Send(NetworkProtocol.MapShare, MapDelta(2));
		var invalidSnapshot = NetworkProtocol.CreatePacket();
		invalidSnapshot.Write(MapShareChannel.Full);
		invalidSnapshot.Write(32);
		invalidSnapshot.Write(120);
		invalidSnapshot.Write((object)new byte[4]);
		invalidSnapshot.SetPos(0);
		client.m_rpc.Send(NetworkProtocol.MapShare, invalidSnapshot);
		if (second.m_rpc.Sent != 0) throw new Exception("Forwarded disabled or truncated map share.");
		client.m_rpc.Send(NetworkProtocol.MapShare, MapDelta(1));
		if (client.m_rpc.Sent != 0 || second.m_rpc.Sent != 1 || MapShare.Received != 0)
			throw new Exception("Dedicated relay echoed the sender or touched the client map.");
		var snapshot = MapShareChannel.Compress(new byte[] { 1, 2, 3, 4 });
		if (MapShareChannel.Decode(snapshot, 4)?[3] != 4 || MapShareChannel.Decode(snapshot, 5) != null ||
			MapShareChannel.Decode(snapshot, 3) != null) throw new Exception("Map decompression size check failed.");
		if (!client.m_rpc.Has(NetworkProtocol.ShipMapRequest) || !client.m_rpc.Has(NetworkProtocol.ShipMapSubmit) ||
			client.m_rpc.Has(NetworkProtocol.ShipMapResponse) || client.m_rpc.RegisterCount != 3)
			throw new Exception("Ship table RPCs did not join the sailing session.");
		static ZPackage ShipPacket(bool valid)
		{
			var packet = NetworkProtocol.CreatePacket();
			packet.Write(new ZDOID(2));
			packet.Write(1);
			packet.Write(new byte[] { 1, 2, 3, 4 });
			if (!valid) packet.Write(99);
			packet.SetPos(0);
			return packet;
		}
		client.m_rpc.Send(NetworkProtocol.ShipMapSubmit, ShipPacket(false));
		var truncated = NetworkProtocol.CreatePacket();
		truncated.Write(new ZDOID(2));
		truncated.Write(1);
		truncated.Write(80);
		truncated.Write((object)new byte[4]);
		truncated.SetPos(0);
		client.m_rpc.Send(NetworkProtocol.ShipMapSubmit, truncated);
		if (LongshipUpgrades.LongshipUpgrades.LastSender != 0) throw new Exception("Malformed ship table upload.");
		client.m_rpc.Send(NetworkProtocol.ShipMapSubmit, ShipPacket(true));
		if (LongshipUpgrades.LongshipUpgrades.LastSender != client.m_uid) throw new Exception("Ship map identity mismatch.");
		if (SailingAuthority.Polls != 1 || BoatDismantle.Polls != 1 || LongshipUpgrades.ShipAuthority.Polls != 1 ||
			VehicleNames.Ticks == 0 || MapPins.Ticks != 0) throw new Exception("Dedicated domain dispatch failed.");
		Settings.Dedicated = false;
		ZNet.instance = new ZNet(false);
		var host = new ZNetPeer { m_server = true };
		ZNet.instance.Peers.Add(host);
		PeerSession.Tick();
		ShipSession.Tick();
		if (!host.m_rpc.Has(NetworkProtocol.ShipMapResponse) || host.m_rpc.Has(NetworkProtocol.ShipMapSubmit))
			throw new Exception("Ship table client installed a server RPC.");
		host.m_rpc.Send(NetworkProtocol.ShipMapResponse, ShipPacket(true));
		if (LongshipUpgrades.LongshipUpgrades.Responses != 1) throw new Exception("Ship table update was lost.");
		MapDomain.Tick();
		host.m_rpc.Send(NetworkProtocol.MapShare, MapDelta(1));
		if (MapShare.Received != 1 || host.m_rpc.Sent != 0)
			throw new Exception("Server map was not applied once or was sent back.");
		if (SailingAuthority.Polls != 2 || LongshipUpgrades.ShipAuthority.Resets != 2 ||
			BoatDismantle.Resets != 2 || MapPins.Ticks != 1) throw new Exception("Session replacement did not reset all ship operations.");
		int resets = MapPins.Resets;
		MapDomain.Tick();
		if (MapPins.Resets != resets) throw new Exception("Map state was discarded every frame.");
		Minimap.instance = new();
		MapDomain.Tick();
		if (MapPins.Resets != resets + 1 || MapShare.Resets != MapPins.Resets)
			throw new Exception("World change must invalidate both exploration and markers.");
		var local = ZNet.instance = new ZNet(true);
		var visitor = new ZNetPeer();
		local.Peers.Add(visitor);
		PeerSession.Tick();
		MapDomain.Tick();
		visitor.m_rpc.Send(NetworkProtocol.MapShare, MapDelta(1));
		if (MapShare.Received != 2 || visitor.m_rpc.Sent != 0)
			throw new Exception("Host applied map update more than once or echoed it.");
		if (!MapShareChannel.Send(MapDelta(1)) || visitor.m_rpc.Sent != 1 || MapShare.Received != 2)
			throw new Exception("Host exploration was not sent once to the joining client.");
		Console.WriteLine("Sailing and map lifecycle checks passed.");
	}
}

namespace LongshipUpgrades
{
	internal static class LongshipUpgrades
	{
		internal static long LastSender;
		internal static int Responses;
		internal static bool ShipMapsEnabled => true;
		internal static void PruneClientShipMapStore() { }
		internal static byte[] ReadShipMap(ZDOID ship, ref int revision) => null;
		internal static void ReceiveShipMap(ZDOID ship, int revision, byte[] bytes) => Responses++;
		internal static void SubmitShipMap(long sender, ZDOID ship, int revision, byte[] bytes) => LastSender = sender;
	}
}

partial class Player { internal static Player m_localPlayer = new(); public static implicit operator bool(Player p) => p != null; }
class Minimap { internal static Minimap instance = new(); public static implicit operator bool(Minimap p) => p != null; }
static class VehicleNames { internal static int Ticks; internal static void Tick() => Ticks++; internal static void Reset() { } }
static class MapPins { internal static int Ticks, Resets; internal static void Poll() => Ticks++; internal static void Reset() => Resets++; }
static class MapShare
{
	internal static bool Enabled;
	internal static int Resets, Received;
	internal static void Poll() { }
	internal static void Reset() => Resets++;
	internal static void Apply(ZPackage packet, byte kind, int count) => Received++;
}
static class Compass { internal static void Initialize() { } internal static void Reset() { } internal static void Tick() { } internal static void Draw() { } }
static class PortalPins { internal static void Poll() { } internal static void Reset() { } }
static class AutoPins { internal static void Poll() { } }
static class DungeonPins { internal static void Poll() { } }
static class MistlandsPins { internal static void Poll() { } }
namespace AllInOne.Sailing
{
	static class SailingModule { internal static void ResetClient() { } }
	static class RowVisuals { internal static void Reset() { } }
	static class BoatDismantle
	{
		internal static int Polls, Resets;
		internal static void Poll(float now) => Polls++;
		internal static void Reset() => Resets++;
	}
}
