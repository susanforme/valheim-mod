using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

internal static partial class VoxelWorld
{
	private sealed class Grant
	{
		internal ZDOID Actor;
		internal Intent Kind;
		internal CarveOp Operation;
		internal float Until;
		internal readonly HashSet<ZDOID> Tiles = new();
	}

	private sealed class Sent
	{
		internal ZRpc Owner;
		internal ZDOID Tile;
		internal CarveOp Operation;
		internal HashSet<int> Removals;
		internal float Until;
	}
	private static readonly PendingRequests<int, Sent> InFlight = new(static (_, entry, now) => entry.Until < now);
	private static int activeGrant;

	// Only route remote writes covered by a live, authenticated gesture.
	// No operation list from the network is ever deserialized as a world save.
	private static bool Route(ZNetView view, CarveOp op, HashSet<int> removals = null)
	{
		if (!view || !view.IsValid() || !Settings.Ready) return false;
		var zdo = view.GetZDO();
		if (ZNet.instance.IsServer()) return Dispatch(zdo, op, removals);
		var rpc = ZNet.instance.GetServerPeer()?.m_rpc;
		if (!replay || rpc == null || !Channels.ContainsKey(rpc)) return false;
		var packet = Write(activeGrant, zdo.m_uid, op, removals);
		rpc.Invoke(NetworkProtocol.CaveCommit, packet);
		return true;
	}

	private static ZPackage Write(int token, ZDOID tile, CarveOp op, HashSet<int> removals)
	{
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(token);
		packet.Write(tile);
		packet.Write(removals?.Count ?? 0);
		if (removals == null) op.Write(packet);
		else foreach (int id in removals) packet.Write(id);
		return packet;
	}

	private static bool Read(ZPackage packet, out int token, out ZDO zdo, out CarveOp op, out HashSet<int> removals)
	{
		token = 0;
		zdo = null;
		op = default;
		removals = null;
		if (!NetworkProtocol.TryReadHeader(packet) || packet.Size() < 28 || ZDOMan.instance == null) return false;
		token = packet.ReadInt();
		zdo = ZDOMan.instance.GetZDO(packet.ReadZDOID());
		if (zdo == null || !zdo.IsValid() || !ZNetScene.instance || !ZNetScene.instance.GetPrefab(zdo.GetPrefab())?.GetComponent<TerrainComp>()) return false;
		int count = packet.ReadInt();
		if (count == 0) return ReadOp(packet, out op);
		if (count < 0 || count > CaveSettings.MaxOpsPerZone.Value || packet.Size() - packet.GetPos() != count * 4L) return false;
		removals = new HashSet<int>();
		for (int i = 0; i < count; ++i) removals.Add(packet.ReadInt());
		return true;
	}

	private static void Forward(ZRpc rpc, ZPackage packet)
	{
		if (!ZNet.instance.IsServer() || !Channels.TryGetValue(rpc, out var channel)) return;
		var peer = PeerSession.GetClient(rpc);
		if (peer == null) return;
		// Retry only an explicit "no longer owner" response, never a timeout.
		if (packet.Size() == 9 && NetworkProtocol.TryReadHeader(packet))
		{
			int serial = packet.ReadInt();
			if (!InFlight.Entries.TryGetValue(serial, out var sent) || sent.Owner != rpc) return;
			InFlight.Entries.Remove(serial);
			if (packet.ReadBool() || Time.unscaledTime >= sent.Until) return;
			var current = ZDOMan.instance?.GetZDO(sent.Tile);
			if (current != null && current.IsValid() && current.GetOwner() != peer.m_uid)
				Dispatch(current, sent.Operation, sent.Removals, sent.Until);
			return;
		}
		if (!Read(packet, out int token, out var tile, out var submitted, out var ids) ||
			!channel.Grants.Entries.TryGetValue(token, out var grant) || grant.Until < Time.unscaledTime ||
			peer.m_characterID != grant.Actor || !Allowed(peer, grant.Kind, grant.Operation)) return;
		var op = grant.Operation;
		bool restore = grant.Kind is Intent.Restore or Intent.Clear or Intent.Spot;
		var delta = tile.GetPosition() - op.Point;
		float reach = 32f + op.Reach + (restore ? 10f : 3f);
		if (Math.Abs(delta.x) > reach || Math.Abs(delta.z) > reach || restore != (ids != null) ||
			!grant.Tiles.Add(tile.m_uid)) return;
		if (restore)
		{
			if (CarveData.Read(tile.GetByteArray(CarveData.ZdoKey), out var saved) != CarveDataState.Ok) return;
			var inRange = new HashSet<int>();
			foreach (var carve in saved)
			{
				if (!ids.Contains(carve.Id)) continue;
				var offset = carve.Point - op.Point;
				if (grant.Kind == Intent.Clear ? Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.z)) <= 32f + carve.Reach + 3f :
					offset.magnitude <= Math.Max(op.Radius, carve.Reach + 8f))
					inRange.Add(carve.Id);
			}
			if (inRange.Count == 0) return;
			ids = inRange;
		}
		else
		{
			// Keep the same deduplication key on either side of a chunk boundary.
			if (submitted.IsBox || submitted.Type != op.Type || submitted.Shape != op.Shape ||
				!WorldAccess.Within(submitted.Point, op.Point, .5f)) return;
			op.Id = submitted.Id;
		}
		Dispatch(tile, op, ids);
	}

	private static bool Dispatch(ZDO tile, CarveOp op, HashSet<int> ids, float until = 0)
	{
		if (tile.IsOwner()) return WriteOwned(tile, op, ids);
		var owner = ZNet.instance.GetPeer(tile.GetOwner())?.m_rpc;
		if (owner == null || !Channels.ContainsKey(owner)) return false;
		if (!Dispatches.TryIssue(out int number)) return false;
		InFlight.Entries[number] = new Sent { Owner = owner, Tile = tile.m_uid, Operation = op, Removals = ids,
			Until = until > 0 ? until : Time.unscaledTime + 4f };
		owner.Invoke(NetworkProtocol.CaveApply, Write(number, tile.m_uid, op, ids));
		return true;
	}

	private static void Apply(ZRpc rpc, ZPackage packet)
	{
		if (ZNet.instance.IsServer() || rpc != ZNet.instance.GetServerPeer()?.m_rpc ||
			!Read(packet, out int number, out var tile, out var op, out var ids) || !Received.TryAccept(number)) return;
		bool owner = tile.IsOwner();
		if (owner) WriteOwned(tile, op, ids);
		var receipt = NetworkProtocol.CreatePacket();
		receipt.Write(number);
		receipt.Write(owner);
		rpc.Invoke(NetworkProtocol.CaveCommit, receipt);
	}

	private static bool WriteOwned(ZDO tile, CarveOp op, HashSet<int> removals)
	{
		var compiler = ZNetScene.instance.FindInstance(tile.m_uid)?.GetComponent<TerrainComp>();
		if (OwnedZdo(compiler) != tile) return false;
		if (removals != null) { RemoveOps(compiler, removals); return true; }
		return ApplyOwned(compiler, op);
	}
}
