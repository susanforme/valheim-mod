using System;
using System.Collections.Generic;
using AllInOne;
using UnityEngine;

internal static class PortalTests
{
	internal static void Run()
	{
		static void Require(bool pass, string message) { if (!pass) throw new Exception(message); }
		static ZPackage Packet(int serial = 1, bool malformed = false)
		{
			var packet = NetworkProtocol.CreatePacket();
			packet.Write(PortalMap.Token);
			packet.Write(serial);
			packet.Write(new ZDOID(1));
			packet.Write(default(ZDOID));
			if (malformed) packet.Write(2);
			packet.SetPos(0);
			return packet;
		}

		var net = ZNet.instance = new ZNet(true);
		var rpc = new ZNetPeer();
		net.Peers.Add(rpc);
		Settings.Dedicated = true;
		PeerSession.Tick();
		PortalMapNetwork.Poll();
		PortalMapNetwork.Poll();
		Require(rpc.m_rpc.Has(NetworkProtocol.PortalListRequest) && !rpc.m_rpc.Has(NetworkProtocol.PortalListReply)
			&& rpc.m_rpc.RegisterCount == 2, "Portal list and selection must share a single server channel.");
		rpc.m_rpc.Send(NetworkProtocol.PortalListRequest, Packet());
		Require(AllInOne.Portals.PortalDirectory.Last == rpc.m_uid, "Untrusted portal editor identity.");
		Require(rpc.m_rpc.Has(NetworkProtocol.PortalRequest) && !rpc.m_rpc.Has(NetworkProtocol.PortalReply),
			"Dedicated portal server must install a request handler on each actual connection.");
		rpc.m_rpc.Send(NetworkProtocol.PortalRequest, Packet(malformed: true));
		PortalMap.Enabled = false;
		rpc.m_rpc.Send(NetworkProtocol.PortalRequest, Packet());
		Require(rpc.m_rpc.Sent == 0, "Disabled or malformed request was accepted.");
		PortalMap.Enabled = true;
		rpc.m_rpc.Send(NetworkProtocol.PortalRequest, Packet());
		Require(WorldAccess.Last == rpc.m_uid && rpc.m_rpc.Sent == 1, "Server did not validate the actual sender.");
		var response = rpc.m_rpc.Last;
		Time.unscaledTime += 1;
		rpc.m_rpc.Send(NetworkProtocol.PortalRequest, Packet());
		Require(rpc.m_rpc.Sent == 1, "Portal request replay caused another full scan.");
		PeerSession.Disconnect(rpc.m_rpc);
		rpc.m_rpc.Send(NetworkProtocol.PortalListRequest, Packet());
		Require(AllInOne.Portals.PortalDirectory.Edits == 1, "A disconnected portal editor was accepted.");
		rpc.m_rpc.Send(NetworkProtocol.PortalRequest, Packet(2));
		Require(rpc.m_rpc.Sent == 1, "Portal request accepted after disconnect.");

		Settings.Dedicated = false;
		ZNet.instance = new ZNet(true);
		PeerSession.Tick();
		PortalMapNetwork.Poll();
		PortalMapNetwork.Request(PortalMap.Token, 1, new ZDOID(1), default);
		Require(WorldAccess.Last == ZNet.GetUID() && PortalMap.Received == 1, "Host request did not execute exactly once.");

		ZNet.instance = new ZNet(false);
		var host = new ZNetPeer { m_server = true };
		ZNet.instance.Peers.Add(host);
		PeerSession.Tick();
		PortalMapNetwork.Poll();
		Require(!host.m_rpc.Has(NetworkProtocol.PortalRequest) && host.m_rpc.Has(NetworkProtocol.PortalReply),
			"Client did not bind replies exclusively.");
		Settings.Ready = false;
		host.m_rpc.Send(NetworkProtocol.PortalListReply, Packet());
		Require(AllInOne.Portals.PortalDirectory.Received == 0, "Directory applied before server rules.");
		host.m_rpc.Send(NetworkProtocol.PortalReply, response);
		Require(PortalMap.Received == 1, "Portal reply applied before initial settings.");
		Settings.Ready = true;
		host.m_rpc.Send(NetworkProtocol.PortalListReply, Packet());
		Require(AllInOne.Portals.PortalDirectory.Received == 1, "Directory reply routing failed.");
		host.m_rpc.Send(NetworkProtocol.PortalReply, response);
		Require(PortalMap.Received == 2, "Active server response did not reach the current client.");
		PeerSession.Reset();
		Console.WriteLine("Portal connection tests passed.");
	}
}

namespace AllInOne.Portals
{
	internal static class PortalDirectory
	{
		internal static long Last;
		internal static int Edits, Received;
		internal static void OnRequest(long sender, ZPackage packet, float[] limits) { Last = sender; Edits++; }
		internal static void OnReply(ZPackage packet) => Received++;
	}
}

internal static class PortalMap
{
	internal static readonly string Token = Guid.NewGuid().ToString("N");
	internal static bool Enabled = true;
	internal static int Received;
	internal static bool Accepts(string session, int serial) => session == Token && serial == 1;
	internal static void Receive(bool valid, List<PortalMapEntry> entries)
	{
		if (valid && entries.Count == 1 && entries[0].Id == new ZDOID(2)) Received++;
	}
}

internal static class WorldAccess
{
	internal static long Last;
	internal static bool PlayerFor(long id, out long user, out Vector3 position)
	{
		user = Last = id;
		position = default;
		return true;
	}
}

internal sealed class ZPackage
{
	private readonly List<object> fields = new();
	private int pos;
	internal void Write(object value) { fields.Add(value); pos++; }
	internal void Write(byte[] value) { Write(value.Length); Write((object)value); }
	private int Bytes(int count)
	{
		int bytes = 0;
		for (int i = 0; i < count; i++) bytes += fields[i] is ZDOID or Vector3 ? 12 : 4;
		return bytes;
	}
	internal int Size() => Bytes(fields.Count);
	internal void SetPos(int value)
	{
		pos = 0;
		while (pos < fields.Count && GetPos() < value) pos++;
		if (GetPos() != value) throw new System.ArgumentOutOfRangeException(nameof(value));
	}
	internal int GetPos() => Bytes(pos);
	internal string ReadString() => (string)fields[pos++];
	internal int ReadInt() => (int)fields[pos++];
	internal byte ReadByte() => (byte)fields[pos++];
	internal bool ReadBool() => (bool)fields[pos++];
	internal byte[] ReadByteArray() { ReadInt(); return (byte[])fields[pos++]; }
	internal byte[] ReadByteArray(int count) => (byte[])fields[pos++];
	internal ZDOID ReadZDOID() => (ZDOID)fields[pos++];
	internal Vector3 ReadVector3() => (Vector3)fields[pos++];
	internal Quaternion ReadQuaternion() => (Quaternion)fields[pos++];
}

internal sealed class ZDOMan
{
	internal static readonly ZDOMan instance = new();
	private readonly List<ZDO> portals = new() { new(1), new(2) };
	internal ZDO GetZDO(ZDOID id) => portals.Find(p => p.m_uid == id);
	internal List<ZDO> GetPortalList() => portals;
}
internal sealed class Game
{
	internal static readonly Game instance = new();
	internal static bool m_noMap => false;
	internal readonly HashSet<int> PortalPrefabHash = new() { 7 };
}
internal sealed class ZNetScene
{
	internal static readonly ZNetScene instance = new();
	internal GameObject GetPrefab(int hash) => new();
}
internal sealed class TeleportWorld { internal float m_activationRange => 3; }
internal enum GlobalKeys { NoPortals, NoBossPortals, killed_surtling }
internal sealed class ZoneSystem
{
	internal static readonly ZoneSystem instance = new();
	internal bool GetGlobalKey(GlobalKeys key) => false;
	internal bool GetGlobalKey(GlobalKeys key, out float value) { value = 0; return false; }
}
internal sealed class RandEventSystem
{
	internal static readonly RandEventSystem instance = new();
	internal object GetBossEvent() => null;
}
namespace UnityEngine
{
	internal readonly record struct Vector3(float x, float y, float z)
	{
		internal float sqrMagnitude => x*x + y*y + z*z;
		internal static Vector3 Lerp(Vector3 a, Vector3 b, float t)
		{
			t = System.Math.Clamp(t, 0, 1);
			return new(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
		}
		public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
	}
	internal readonly record struct Quaternion(float x, float y, float z, float w);
	internal sealed class GameObject { internal T GetComponent<T>() where T : new() => new(); }
}
namespace Splatform
{
	internal readonly record struct PlatformUserID(string Value)
	{
		internal static PlatformUserID None => default;
	}
	internal enum UGCType { Text }
	internal static class CensorShittyWords
	{
		internal static string FilterUGC(string tag, UGCType type, PlatformUserID user, long id) => tag;
		internal static string RemoveRichTextTags(this string tag) => tag;
	}
}
