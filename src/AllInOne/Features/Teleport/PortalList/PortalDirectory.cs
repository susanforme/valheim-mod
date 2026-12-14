// XPortal 1.2.26 directory and connection semantics, adapted for AllInOne.
// Only the server writes links. Clients never declare portals, remove portals or provide their positions.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AllInOne.PortalList;

internal static class PortalDirectory
{
	private enum Request { Refresh, Edit, Place, Ping }
	private enum Reply { Snapshot, Denied, Ping }
	private static readonly Dictionary<(long, Request), float> LastRequest = new();
	private static readonly Dictionary<ZDOID, Destination> Known = new();
	private static readonly Dictionary<ZDOID, float> NewPortals = new();
	private static readonly HashSet<ZDOID> ServerIds = new();
	private static bool restored, received, imported;
	private static readonly Dictionary<long, float> LastSeen = new();
	private static float checkAt, refreshAt, placeAt;

	internal static void Register(ZRoutedRpc rpc)
	{
		rpc.Register<ZPackage>(NetworkProtocol.PortalListRequest, OnRequest);
		rpc.Register<ZPackage>(NetworkProtocol.PortalListReply, OnReply);
	}

	internal static void Reset()
	{
		LastRequest.Clear();
		LastSeen.Clear();
		Known.Clear();
		NewPortals.Clear();
		ServerIds.Clear();
		restored = received = imported = false;
		checkAt = refreshAt = placeAt = 0;
		PortalPermissions.Clear();
		PortalDialog.Close();
	}

	internal static bool Find(ZDOID id, out Destination entry) => Known.TryGetValue(id, out entry);
	internal static List<Destination> Options(ZDOID source) =>
		Known.Values.Where(p => p.Id != source).OrderBy(p => p.Display, StringComparer.CurrentCultureIgnoreCase)
			.ThenBy(p => p.Id).ToList();

	internal static void Tick()
	{
		float now = Time.unscaledTime;
		if (ZNet.instance.IsServer() && now >= checkAt)
		{
			checkAt = now + 2f;
			if (LastSeen.Count > ZNet.instance.GetPeers().Count + 1)
			{
				foreach (var peer in LastSeen.Where(p => now - p.Value > 5).Select(p => p.Key).ToList())
				{
					LastSeen.Remove(peer);
					for (var action = Request.Refresh; action <= Request.Ping; action++) LastRequest.Remove((peer, action));
				}
			}
			var list = ZDOMan.instance.GetPortalList();
			if (!restored || list.Count != ServerIds.Count || list.Any(p => !ServerIds.Contains(p.m_uid)))
				RefreshServer(list);
		}
		if (Settings.Dedicated || !Player.m_localPlayer) return;
		if (!received) Refresh();
		if (NewPortals.Count == 0 || now < placeAt) return;
		placeAt = now + .5f;
		var target = Known.Values.FirstOrDefault(PortalListModule.IsDefault);
		foreach (var pair in NewPortals.ToArray())
		{
			if (now > pair.Value || (received && target == null) ||
				(Find(pair.Key, out var entry) && (!entry.Target.IsNone() || entry.Name.Length != 0)))
			{
				NewPortals.Remove(pair.Key);
				continue;
			}
			if (target == null || target.Id == pair.Key) continue;
			Send(Request.Place, pair.Key, target.Id);
			break;
		}
	}

	internal static void Placed(ZDO portal)
	{
		if (!PortalListModule.Enabled || Settings.Dedicated || !portal.IsOwner()) return;
		ZDOMan.instance.ForceSendZDO(portal.m_uid);
		// The creation ZDO can arrive after the first routed RPC on a remote server.
		NewPortals[portal.m_uid] = Time.unscaledTime + 10;
		placeAt = Time.unscaledTime + .2f;
		checkAt = 0;
	}

	internal static void Refresh()
	{
		if (Time.unscaledTime < refreshAt) return;
		refreshAt = Time.unscaledTime + 2f;
		Send(Request.Refresh, ZDOID.None, ZDOID.None);
	}

	internal static void Edit(Destination source, ZDOID target, string name)
	{
		NewPortals.Remove(source.Id);
		Send(Request.Edit, source.Id, target, name, source.Target, source.Name);
	}

	internal static void Ping(ZDOID source, ZDOID target) => Send(Request.Ping, source, target);

	private static void Send(Request action, ZDOID source, ZDOID target, string name = null,
		ZDOID previous = default, string oldName = null)
	{
		var rpc = ZRoutedRpc.instance;
		if (!PortalListModule.Enabled || rpc == null) return;
		var packet = NetworkProtocol.CreatePacket();
		packet.Write((int)action);
		packet.Write(source);
		packet.Write(target);
		if (action == Request.Edit)
		{
			packet.Write(name);
			packet.Write(previous);
			packet.Write(oldName);
		}
		rpc.InvokeRoutedRPC(NetworkProtocol.PortalListRequest, packet);
	}

	private static void OnRequest(long sender, ZPackage packet)
	{
		if (!ZNet.instance || !ZNet.instance.IsServer() || !PortalListModule.Enabled || ZDOMan.instance == null ||
			!NetworkProtocol.TryReadHeader(packet) || packet.Size() > 131072) return;
		try
		{
			var action = (Request)packet.ReadInt();
			if (action < Request.Refresh || action > Request.Ping) return;
			if (LastRequest.TryGetValue((sender, action), out float time) && Time.unscaledTime < time) return;
			if (!PortalPermissions.PlayerFor(sender, out long player, out Vector3 position, out string author)) return;
			LastSeen[sender] = Time.unscaledTime;
			LastRequest[(sender, action)] = Time.unscaledTime + (action == Request.Ping || action == Request.Refresh ? 1f : .15f);
			if (action == Request.Refresh)
			{
				if (restored) Snapshot(sender);
				return;
			}
			var id = packet.ReadZDOID();
			var target = packet.ReadZDOID();
			bool success = Handle(sender, player, position, author, action, id, target, packet);
			if (!success && action != Request.Place)
			{
				var rejected = NetworkProtocol.CreatePacket();
				rejected.Write((int)Reply.Denied);
				ZRoutedRpc.instance.InvokeRoutedRPC(sender, NetworkProtocol.PortalListReply, rejected);
			}
		}
		catch (Exception error) { AllInOnePlugin.Log.LogDebug("Portal request rejected: " + error.Message); }
	}

	private static bool Handle(long sender, long player, Vector3 position, string author, Request action,
		ZDOID id, ZDOID target, ZPackage packet)
	{
		if (!restored || id == target || id.IsNone() || (action != Request.Place && !ServerIds.Contains(id))) return false;
		var portal = ZDOMan.instance.GetZDO(id);
		if (!PortalMapNetwork.Prefab(portal)) return false;
		var delta = position - portal.GetPosition();
		if (!PortalMapPolicy.Near(delta.x, delta.y, delta.z, action == Request.Place ? 12f : 6f)) return false;
		var other = target.IsNone() ? null : ZDOMan.instance.GetZDO(target);
		if (!target.IsNone() && (!ServerIds.Contains(target) || !PortalMapNetwork.Prefab(other))) return false;
		if (!PortalPermissions.CanChange(portal, player)) return false;
		if (action == Request.Ping)
		{
			if (!PortalListModule.CanPing || other == null) return false;
			var ping = NetworkProtocol.CreatePacket();
			ping.Write((int)Reply.Ping);
			ping.Write(target);
			ZRoutedRpc.instance.InvokeRoutedRPC(sender, NetworkProtocol.PortalListReply, ping);
			return true;
		}

		string currentTag = Destination.Clean(portal.GetString(ZDOVars.s_tag));
		var currentTarget = portal.GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal);
		string name = currentTag;
		if (action == Request.Place)
		{
			if (other == null || currentTag != "" || !currentTarget.IsNone() ||
				portal.GetLong(ZDOVars.s_creator) != player) return false;
		}
		else
		{
			name = Destination.Clean(packet.ReadString());
			// Reject stale edits from another open dialog.
			if (packet.ReadZDOID() != currentTarget || Destination.Clean(packet.ReadString()) != currentTag) return false;
		}

		bool linkBack = other != null && other.GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal).IsNone() &&
			PortalPermissions.CanChange(other, player);
		portal.SetOwner(ZDOMan.GetSessionID());
		if (currentTag != name)
		{
			portal.Set(ZDOVars.s_tag, name);
			portal.Set(ZDOVars.s_tagauthor, author);
		}
		Link(portal, target);
		if (linkBack) Link(other, id);
		RefreshServer(ZDOMan.instance.GetPortalList());
		return true;
	}

	private static void Link(ZDO portal, ZDOID target)
	{
		portal.SetOwner(ZDOMan.GetSessionID());
		portal.Set(SaveKeys.PortalPreviousId, portal.m_uid);
		portal.Set(SaveKeys.PortalTargetId, target);
		portal.SetConnection(ZDOExtraData.ConnectionType.Portal, target);
		ZDOMan.instance.ForceSendZDO(portal.m_uid);
	}

	private static void RefreshServer(List<ZDO> portals)
	{
		// ZDOIDs change on world load. Build the complete old-to-current map before writing any keys.
		var aliases = new Dictionary<ZDOID, ZDOID>();
		ServerIds.Clear();
		foreach (var p in portals)
		{
			ServerIds.Add(p.m_uid);
			if (restored) continue;
			var previous = p.GetZDOID(SaveKeys.PortalPreviousId);
			if (previous.IsNone()) previous = p.GetZDOID("XPortal_PreviousId");
			if (!previous.IsNone()) aliases[previous] = p.m_uid;
		}
		foreach (var portal in portals)
		{
			var native = portal.GetConnectionZDOID(ZDOExtraData.ConnectionType.Portal);
			var target = native;
			if (!restored)
			{
				bool mapped = true;
				if (!portal.GetZDOID(SaveKeys.PortalPreviousId).IsNone())
					target = portal.GetZDOID(SaveKeys.PortalTargetId);
				else if (!portal.GetZDOID("XPortal_PreviousId").IsNone() ||
					!portal.GetZDOID("XPortal_TargetId").IsNone()) target = portal.GetZDOID("XPortal_TargetId");
				else mapped = false; // Native connections have already been remapped by ZDOMan.
				if (mapped && aliases.TryGetValue(target, out var replacement)) target = replacement;
			}
			if (target == portal.m_uid || !ServerIds.Contains(target)) target = ZDOID.None;
			if (target != native || portal.GetZDOID(SaveKeys.PortalPreviousId) != portal.m_uid ||
				portal.GetZDOID(SaveKeys.PortalTargetId) != target) Link(portal, target);
		}
		restored = true;
		Snapshot(0);
	}

	private static void Snapshot(long peer)
	{
		var packet = NetworkProtocol.CreatePacket();
		packet.Write((int)Reply.Snapshot);
		var list = ZDOMan.instance.GetPortalList();
		packet.Write(list.Count);
		foreach (var portal in list) new Destination(portal).Write(packet);
		ZRoutedRpc.instance.InvokeRoutedRPC(peer, NetworkProtocol.PortalListReply, packet);
	}

	private static void OnReply(long sender, ZPackage packet)
	{
		if (Settings.Dedicated || !PortalListModule.Enabled || !ZNet.instance ||
			(ZNet.instance.IsServer() ? sender != ZNet.GetUID() : ZNet.instance.GetPeer(sender)?.m_server != true) ||
			!NetworkProtocol.TryReadHeader(packet) ||
			packet.Size() > 8388608) return;
		try
		{
			switch ((Reply)packet.ReadInt())
			{
				case Reply.Denied:
					if (Player.m_localPlayer) Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$msg_blocked");
					refreshAt = 0;
					Refresh();
					return;
				case Reply.Ping:
					if (!PortalListModule.CanPing || !Find(packet.ReadZDOID(), out var selected) || !Minimap.instance) return;
					var user = UserInfo.GetLocalUser();
					user.Name = selected.FriendlyName;
					ZRoutedRpc.instance.InvokeRoutedRPC(0L, "ChatMessage", selected.Position, 3, user, "");
					Minimap.instance.ShowPointOnMap(selected.Position);
					return;
				case Reply.Snapshot:
					if (!ZNetScene.instance) return;
					int count = packet.ReadInt();
					if (count < 0 || count > PortalMapPolicy.MaxPortals) return;
					var entries = new Dictionary<ZDOID, Destination>();
					for (int i = 0; i < count; ++i)
					{
						var entry = new Destination(packet);
						entry.Prepare();
						entries.Add(entry.Id, entry);
					}
					Known.Clear();
					foreach (var entry in entries) Known.Add(entry.Key, entry.Value);
					received = true;
					if (!imported && Known.Count > 0)
					{
						imported = true;
						PortalListModule.ImportDefault(Known.Values);
					}
					break;
			}
		}
		catch (Exception error) { AllInOnePlugin.Log.LogWarning("Portal list update failed: " + error.Message); }
	}
}
