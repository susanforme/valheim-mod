using System;
using System.IO;
using System.IO.Compression;

namespace AllInOne;

// The server validates and relays exploration only. A dedicated server never
// initializes the minimap or decompresses another player's exploration data.
internal static class MapShareChannel
{
	internal const byte Delta = 1, Full = 2;
	private const int MaxPacket = 8 * 1024 * 1024;
	private static readonly PeerChannel<int> Connections = new(NetworkProtocol.MapShare, Receive);

	internal static void Poll() => Connections.Activate();
	internal static void Reset() => Connections.Clear();

	internal static bool Send(ZPackage packet)
	{
		if (!PeerSession.Current || !Settings.Ready || !MapShare.Enabled || packet.Size() > MaxPacket) return false;
		return Forward(packet, null);
	}

	private static bool Forward(ZPackage packet, ZRpc source)
	{
		bool sent = false;
		foreach (var target in Connections.Entries.Keys)
		{
			if (target == source || PeerSession.GetPeer(target) == null) continue;
			packet.SetPos(0);
			target.Invoke(NetworkProtocol.MapShare, packet);
			sent = true;
		}
		return sent;
	}

	private static void Receive(ZRpc rpc, ZPackage packet)
	{
		if (!MapShare.Enabled || PeerSession.GetPeer(rpc) == null || packet == null ||
			packet.Size() > MaxPacket || !NetworkProtocol.TryReadHeader(packet)) return;
		bool server = ZNet.instance.IsServer();
		if (!server && ZNet.instance.GetServerPeer()?.m_rpc != rpc) return;
		try
		{
			byte kind = packet.ReadByte();
			int count = packet.ReadInt();
			int start = packet.GetPos();
			if (count <= 0) return;
			if (kind == Delta)
			{
				if (packet.Size() - start != (long)count * sizeof(int)) return;
			}
			else if (kind == Full)
			{
				int size = packet.ReadInt();
				if (size <= 0 || packet.Size() - packet.GetPos() != size) return;
			}
			else return;
			if (server) Forward(packet, rpc);
			if (Settings.Dedicated) return;
			packet.SetPos(start);
			MapShare.Apply(packet, kind, count);
		}
		catch (Exception error) { AllInOnePlugin.Log.LogDebug(error); }
	}

	internal static byte[] Compress(byte[] bytes)
	{
		using var output = new MemoryStream();
		using (var encoder = new DeflateStream(output, CompressionMode.Compress, true))
			encoder.Write(bytes, 0, bytes.Length);
		return output.ToArray();
	}

	// Bound output by the local map dimensions, not the remote compressed stream.
	internal static byte[] Decode(byte[] compressed, int size)
	{
		using var data = new MemoryStream(compressed);
		using var decoder = new DeflateStream(data, CompressionMode.Decompress);
		var bytes = new byte[size];
		int offset = 0;
		while (offset < size)
		{
			int read = decoder.Read(bytes, offset, size - offset);
			if (read == 0) return null;
			offset += read;
		}
		return decoder.ReadByte() == -1 ? bytes : null;
	}
}
