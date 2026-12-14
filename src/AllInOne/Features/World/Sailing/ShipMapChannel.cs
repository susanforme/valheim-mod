using System;
using Tables = LongshipUpgrades.LongshipUpgrades;

namespace AllInOne.Sailing;

// The map table stays on its existing ship ZDO. Use the connection, never a
// sender ID supplied in a routed message, to check who can change its data.
internal static class ShipMapChannel
{
	private const int MaxPacket = 4 * 1024 * 1024;
	private static readonly PeerChannel<int> Connections = new(
		NetworkProtocol.ShipMapRequest, Request, NetworkProtocol.ShipMapResponse, Response,
		NetworkProtocol.ShipMapSubmit, Upload);

	internal static void Reset() => Connections.Clear();

	internal static void Poll()
	{
		Connections.Activate();
		if (!Settings.Dedicated) Tables.PruneClientShipMapStore();
	}

	internal static bool Send(ZDOID ship, int revision, byte[] data = null)
	{
		if (!PeerSession.Current || !Settings.Ready || !Tables.ShipMapsEnabled ||
			ZNet.instance.IsServer() || ship.IsNone() || revision <= 0 || data?.Length == 0) return false;
		var rpc = ZNet.instance.GetServerPeer()?.m_rpc;
		if (rpc == null || !rpc.IsConnected() || !Connections.ContainsKey(rpc)) return false;
		return Write(rpc, data == null ? NetworkProtocol.ShipMapRequest : NetworkProtocol.ShipMapSubmit,
			ship, revision, data);
	}

	private static bool Write(ZRpc rpc, string method, ZDOID ship, int revision, byte[] data)
	{
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(ship);
		packet.Write(revision);
		if (data != null) packet.Write(data);
		if (packet.Size() > MaxPacket) return false;
		rpc.Invoke(method, packet);
		return true;
	}

	private static void Request(ZRpc rpc, ZPackage packet) => Receive(rpc, packet, false);
	private static void Response(ZRpc rpc, ZPackage packet) => Receive(rpc, packet, true);
	private static void Upload(ZRpc rpc, ZPackage packet) => Receive(rpc, packet, true);

	private static void Receive(ZRpc rpc, ZPackage packet, bool hasData)
	{
		var peer = PeerSession.GetPeer(rpc);
		if (peer == null || !Tables.ShipMapsEnabled || packet == null || packet.Size() > MaxPacket ||
			!NetworkProtocol.TryReadHeader(packet)) return;
		bool server = ZNet.instance.IsServer();
		if (!server && (!hasData || ZNet.instance.GetServerPeer()?.m_rpc != rpc)) return;
		try
		{
			var id = packet.ReadZDOID();
			int revision = packet.ReadInt();
			if (id.IsNone() || revision <= 0) return;
			if (!hasData)
			{
				if (packet.GetPos() != packet.Size()) return;
				var bytes = Tables.ReadShipMap(id, ref revision);
				if (bytes != null) Write(rpc, NetworkProtocol.ShipMapResponse, id, revision, bytes);
				return;
			}
			int length = packet.ReadInt();
			if (length <= 0 || packet.Size() - packet.GetPos() != length) return;
			var data = packet.ReadByteArray(length);
			if (data == null || data.Length != length) return;
			if (server) Tables.SubmitShipMap(peer.m_uid, id, revision, data);
			else Tables.ReceiveShipMap(id, revision, data);
		}
		catch (Exception error) { AllInOnePlugin.Log.LogDebug(error); }
	}
}
