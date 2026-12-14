// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using AllInOne.Portals;
using Splatform;
using UnityEngine;

namespace AllInOne;

internal static class PortalMapNetwork
{
	private sealed class Connection
	{
		internal string Session;
		internal int Serial;
		internal float NextRequest;
		internal readonly float[] DirectoryLimits = new float[4];
	}

	private static readonly float[] LocalLimits = new float[4];
	private static readonly PeerChannel<Connection> Connections = new(
		NetworkProtocol.PortalRequest, OnRequest, NetworkProtocol.PortalReply, OnReply,
		NetworkProtocol.PortalListRequest, EditDirectory, NetworkProtocol.PortalListReply, ReceiveDirectory);

	internal static void Poll() => Connections.Activate();

	internal static void Reset() => Array.Clear(LocalLimits, 0, LocalLimits.Length);

	private static void EditDirectory(ZRpc rpc, ZPackage packet)
	{
		var peer = PeerSession.GetPeer(rpc);
		if (peer == null || peer.m_uid == ZNet.GetUID() || !Connections.TryGetValue(rpc, out var state)) return;
		PortalDirectory.OnRequest(peer.m_uid, packet, state.DirectoryLimits);
	}

	private static void ReceiveDirectory(ZRpc rpc, ZPackage packet)
	{
		if (ZNet.instance.GetServerPeer()?.m_rpc == rpc) PortalDirectory.OnReply(packet);
	}

	internal static void RequestDirectory(ZPackage packet)
	{
		if (!PeerSession.Current || !Settings.Ready || Settings.Dedicated) return;
		var net = ZNet.instance;
		if (net.IsServer())
		{
			packet.SetPos(0);
			PortalDirectory.OnRequest(ZNet.GetUID(), packet, LocalLimits);
			return;
		}
		var rpc = net.GetServerPeer()?.m_rpc;
		if (rpc != null && rpc.IsConnected() && Connections.ContainsKey(rpc))
			rpc.Invoke(NetworkProtocol.PortalListRequest, packet);
	}

	internal static void ReplyDirectory(long target, ZPackage packet)
	{
		if (!PeerSession.Current || !ZNet.instance.IsServer()) return;
		foreach (var rpc in Connections.Entries.Keys)
		{
			var peer = PeerSession.GetPeer(rpc);
			if (peer != null && (target == 0 || target == peer.m_uid))
				rpc.Invoke(NetworkProtocol.PortalListReply, packet);
		}
		if (Settings.Dedicated || target != 0 && target != ZNet.GetUID()) return;
		packet.SetPos(0);
		PortalDirectory.OnReply(packet);
	}

	internal static bool Request(string session, int serial, ZDOID source, ZDOID destination)
	{
		var net = ZNet.instance;
		if (!PeerSession.Current || !Settings.Ready || Settings.Dedicated || !PortalMap.Enabled) return false;
		if (net.IsServer())
		{
			// A local host has no remote connection. Resolve once, without a packet round trip.
			if (!PortalMap.Accepts(session, serial)) return false;
			bool valid = Resolve(ZNet.GetUID(), source, destination, out var entries);
			PortalMap.Receive(valid, entries);
			return true;
		}
		var rpc = net.GetServerPeer()?.m_rpc;
		if (rpc == null || !Connections.ContainsKey(rpc) || !rpc.IsConnected()) return false;
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(session);
		packet.Write(serial);
		packet.Write(source);
		packet.Write(destination);
		rpc.Invoke(NetworkProtocol.PortalRequest, packet);
		return true;
	}

	internal static TeleportWorld Prefab(ZDO zdo)
	{
		if (zdo == null || !zdo.IsValid() || Game.instance == null || ZNetScene.instance == null || !Game.instance.PortalPrefabHash.Contains(zdo.GetPrefab()))
		{
			return null;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab(zdo.GetPrefab());
		if (!(prefab == null))
		{
			return prefab.GetComponent<TeleportWorld>();
		}
		return null;
	}

	internal static string WorldBlock()
	{
		if (Game.m_noMap || ZoneSystem.instance == null)
		{
			return "$msg_blocked";
		}
		if (ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoPortals))
		{
			return "$msg_blocked";
		}
		if (ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoBossPortals) && ((RandEventSystem.instance != null && RandEventSystem.instance.GetBossEvent() != null) || (ZoneSystem.instance.GetGlobalKey(GlobalKeys.killed_surtling, out float value) && value > 0f)))
		{
			return "$msg_blockedbyboss";
		}
		return null;
	}

	internal static string CleanTag(string tag)
	{
		tag = (tag ?? "").RemoveRichTextTags().Replace('\n', ' ').Replace('\r', ' ');
		if (tag.Length <= 64)
		{
			return tag;
		}
		return tag.Substring(0, (char.IsHighSurrogate(tag[63]) && char.IsLowSurrogate(tag[64])) ? 63 : 64);
	}

	internal static string FilterTag(string tag, string authorId)
	{
		try
		{
			PlatformUserID userId = (string.IsNullOrEmpty(authorId) ? PlatformUserID.None : new PlatformUserID(authorId));
			return CleanTag(CensorShittyWords.FilterUGC(CleanTag(tag), UGCType.Text, userId, 0L));
		}
		catch (Exception)
		{
			return "";
		}
	}

	private static PortalMapEntry Entry(ZDO zdo)
	{
		if (Prefab(zdo) == null)
		{
			return null;
		}
		Vector3 position = zdo.GetPosition();
		Quaternion rotation = zdo.GetRotation();
		if (!WorldRange.Near(position.x, position.y, position.z, 100000f) || !WorldRange.Finite(rotation.x) || !WorldRange.Finite(rotation.y) || !WorldRange.Finite(rotation.z) || !WorldRange.Finite(rotation.w))
		{
			return null;
		}
		string tag = CleanTag(zdo.GetString(ZDOVars.s_tag));
		string text = zdo.GetString(ZDOVars.s_tagauthor);
		if (text.Length > 128)
		{
			text = "";
		}
		return new PortalMapEntry
		{
			Id = zdo.m_uid,
			Position = position,
			Rotation = rotation,
			Prefab = zdo.GetPrefab(),
			Tag = tag,
			Author = text
		};
	}

	internal static void WriteEntry(ZPackage packet, PortalMapEntry entry)
	{
		packet.Write(entry.Id);
		packet.Write(entry.Position);
		packet.Write(entry.Rotation);
		packet.Write(entry.Prefab);
		packet.Write(entry.Tag);
		packet.Write(entry.Author);
	}

	internal static PortalMapEntry ReadEntry(ZPackage packet)
	{
		return new PortalMapEntry
		{
			Id = packet.ReadZDOID(),
			Position = packet.ReadVector3(),
			Rotation = packet.ReadQuaternion(),
			Prefab = packet.ReadInt(),
			Tag = packet.ReadString(),
			Author = packet.ReadString()
		};
	}

	private static bool Resolve(long sender, ZDOID source, ZDOID destination, out List<PortalMapEntry> entries)
	{
		entries = new List<PortalMapEntry>();
		if (ZDOMan.instance == null || WorldBlock() != null ||
			!WorldAccess.PlayerFor(sender, out _, out var position)) return false;
		var origin = ZDOMan.instance.GetZDO(source);
		var portal = Prefab(origin);
		if (portal == null) return false;
		var offset = position - origin.GetPosition();
		if (!WorldRange.Near(offset.x, offset.y, offset.z, PortalMapPolicy.SourceRange(portal.m_activationRange)))
			return false;
		if (!destination.IsNone())
		{
			var target = destination == source ? null : Entry(ZDOMan.instance.GetZDO(destination));
			if (target == null) return false;
			entries.Add(target);
			return true;
		}
		foreach (var record in ZDOMan.instance.GetPortalList())
		{
			if (record == null || record.m_uid == source) continue;
			var entry = Entry(record);
			if (entry == null) continue;
			if (entries.Count == PortalMapPolicy.MaxPortals)
			{
				entries.Clear();
				return false;
			}
			entries.Add(entry);
		}
		return true;
	}

	private static void OnRequest(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (!net.IsServer() || !PortalMap.Enabled || !Connections.TryGetValue(rpc, out var state) ||
			Time.unscaledTime < state.NextRequest || !NetworkProtocol.TryReadHeader(packet) || packet.Size() > 256) return;
		var peer = net.GetPeer(rpc);
		if (peer == null || !peer.IsReady() || peer.m_uid == ZNet.GetUID()) return;
		try
		{
			string session = packet.ReadString();
			int serial = packet.ReadInt();
			var source = packet.ReadZDOID();
			var destination = packet.ReadZDOID();
			if (packet.GetPos() != packet.Size() || !Guid.TryParseExact(session, "N", out _) || source.IsNone() ||
				serial < 1 || session == state.Session && serial <= state.Serial) return;
			state.NextRequest = Time.unscaledTime + 0.25f;
			state.Session = session;
			state.Serial = serial;
			bool valid = Resolve(peer.m_uid, source, destination, out var entries);
			var reply = NetworkProtocol.CreatePacket();
			reply.Write(session);
			reply.Write(serial);
			reply.Write(valid);
			reply.Write(entries.Count);
			foreach (var entry in entries) WriteEntry(reply, entry);
			rpc.Invoke(NetworkProtocol.PortalReply, reply);
		}
		catch (Exception error) { AllInOnePlugin.Log.LogDebug(error); }
	}

	private static void OnReply(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (net.IsServer() || net.GetServerPeer()?.m_rpc != rpc || !PortalMap.Enabled ||
			!NetworkProtocol.TryReadHeader(packet) || packet.Size() > 8388608) return;
		try
		{
			if (!PortalMap.Accepts(packet.ReadString(), packet.ReadInt())) return;
			bool valid = packet.ReadBool();
			int count = packet.ReadInt();
			if (count < 0 || count > PortalMapPolicy.MaxPortals || !valid && count != 0) return;
			var entries = new List<PortalMapEntry>(count);
			var seen = new HashSet<ZDOID>();
			for (int i = 0; i < count; i++)
			{
				var entry = ReadEntry(packet);
				var position = entry.Position;
				var rotation = entry.Rotation;
				if (entry.Id.IsNone() || !seen.Add(entry.Id) || entry.Tag.Length > 64 || entry.Author.Length > 128 ||
					!WorldRange.Near(position.x, position.y, position.z, 100000f) ||
					!WorldRange.Finite(rotation.x) || !WorldRange.Finite(rotation.y) ||
					!WorldRange.Finite(rotation.z) || !WorldRange.Finite(rotation.w)) return;
				entries.Add(entry);
			}
			if (packet.GetPos() == packet.Size()) PortalMap.Receive(valid, entries);
		}
		catch (Exception error) { AllInOnePlugin.Log.LogDebug(error); }
	}
}
