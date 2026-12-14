using System;
using System.Collections.Generic;
using AllInOne.PortalList;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using CameraConfig = Valheim_Build_Camera.Valheim_Build_CameraPlugin;

namespace AllInOne.DirtyHoe;

// Bind requests to a live ZRpc, not the sender field supplied in a routed message.
// The player's owner still executes the normal placement path, including materials and durability.
[HarmonyPatch]
internal static partial class HoeAuthority
{
	internal enum Operation { Place, Reset, ResetCommand, Forestry, Pieces, Undo, Remove, PlantUndo, River, Path }
	private sealed class Peer
	{
		internal int Last;
		internal float Next;
	}
	private static readonly Dictionary<ZRpc, Peer> peers = new();
	private static readonly List<ZRpc> disconnected = new();
	private static readonly Dictionary<ZDOID, float> removing = new();
	private static readonly List<ZDOID> expired = new();
	private static readonly AccessTools.FieldRef<Player, float> pressed =
		AccessTools.FieldRefAccess<Player, float>("m_placePressedTime");
	private static Piece approved;
	private static Vector3 approvedPoint;
	private static float approvedRadius;
	private static ZNet net;
	private static Action waiting;
	private static float deadline, nextPoll;
	private static int request;
	private static Piece replaying;
	internal static bool Replaying => replaying;

	internal static void Invalidate()
	{
		waiting = null;
		approved = replaying = null;
		approvedPath = null;
	}

	internal static void Poll()
	{
		if (!ReferenceEquals(net, ZNet.instance))
		{
			net = ZNet.instance;
			peers.Clear();
			removing.Clear();
			Invalidate();
			nextPoll = 0;
		}
		if (!net || Time.unscaledTime < nextPoll) return;
		nextPoll = Time.unscaledTime + .2f;
		if (waiting != null && Time.unscaledTime > deadline)
		{
			waiting = null;
			Notice(Loc.T("HoeAuthority.Dirty_Hoe_received_no_confirmation_Action_canceled"));
		}
		disconnected.Clear();
		foreach (var rpc in peers.Keys) if (!rpc.IsConnected()) disconnected.Add(rpc);
		foreach (var rpc in disconnected) peers.Remove(rpc);
		expired.Clear();
		foreach (var pair in removing) if (pair.Value < Time.unscaledTime) expired.Add(pair.Key);
		foreach (var key in expired) removing.Remove(key);
		foreach (var peer in net.GetPeers())
		{
			var rpc = peer.m_rpc;
			if (rpc == null || !peer.IsReady() || peers.ContainsKey(rpc) || (!net.IsServer() && !peer.m_server)) continue;
			peers.Add(rpc, new Peer());
			if (net.IsServer()) rpc.Register<ZPackage>(NetworkProtocol.HoeIntent, Request);
			else rpc.Register<ZPackage>(NetworkProtocol.HoeReply, Reply);
		}
	}

	private static void Notice(string message)
	{
		if (!Settings.Dedicated && Player.m_localPlayer) Player.m_localPlayer.Message(MessageHud.MessageType.Center, message);
	}

	private static bool Allowed(long sender, Operation op, Vector3 point, float radius, int hash, long river, ZDOID target)
	{
		if (!net || !net.IsServer() || !MyDirtyHoeMod.Enabled || !ZNetScene.instance || ZDOMan.instance == null ||
			!(radius >= 0 && radius <= 256f) || !PortalPermissions.PlayerFor(sender, out var player, out var origin, out _))
			return false;
		float reach = 9f;
		if (CameraConfig.Enabled?.Value == true) reach = Mathf.Max(reach, CameraConfig.distanceCanBuildFromAvatar.Value);
		if (op is Operation.Reset or Operation.Forestry or Operation.Pieces or Operation.ResetCommand) reach = 4f;
		else
		{
			if (sender != ZNet.GetUID())
			{
				var actor = ZDOMan.instance.GetZDO(net.GetPeer(sender).m_characterID);
				if (actor == null || actor.GetInt(ZDOVars.s_rightItem) != "DirtyHoe".GetStableHashCode()) return false;
			}
			if (op is Operation.Undo or Operation.PlantUndo) reach = Mathf.Max(reach, 128f + radius);
		}
		var delta = point - origin;
		if (!(delta.x * delta.x + delta.z * delta.z <= reach * reach) ||
			!PortalPermissions.CanChange(point, player, radius)) return false;
		switch (op)
		{
			case Operation.Path:
			case Operation.Place:
				var table = PieceManager.Instance.GetPieceTable("_DirtyHoePieceTable");
				var prefab = table ? table.m_pieces.Find(p => p && p.name.GetStableHashCode() == hash) : null;
				return prefab && MyDirtyHoeMod.Allowed(prefab.name) && IsPath(prefab.name) == (op == Operation.Path) &&
					(!prefab.GetComponent<ClutterBrush>() || radius <= ClutterBrush.MaxRadius);
			case Operation.Reset:
				return radius == MainConfig.hotKeyRadius.Value;
			case Operation.ResetCommand:
				return MainConfig.enableCommands.Value && radius > 0;
			case Operation.Forestry:
				return MainConfig.enableCommands.Value && radius == MainConfig.forestRadius.Value;
			case Operation.Pieces:
				return MainConfig.enableCommands.Value && radius == MainConfig.pieceRadius.Value;
			case Operation.Undo:
				return MainConfig.undoSteps.Value > 0 && (river == 0 || RiverSection.TryRemove(player, origin, river, 2));
			case Operation.River:
				return RiverSection.TryRemove(player, origin, river, 1);
			case Operation.Remove:
			case Operation.PlantUndo:
				var obj = ZDOMan.instance.GetZDO(target);
				if (obj == null || !obj.IsValid() || removing.ContainsKey(target) ||
					obj.GetPrefab() != hash || (obj.GetPosition() - point).sqrMagnitude > 1f ||
					!PortalPermissions.CanChange(obj, player)) return false;
				if (op == Operation.PlantUndo)
				{
					if (!MainConfig.enablePlanting.Value || obj.GetLong(ZDOVars.s_creator) != player) return false;
				}
				else
				{
					var piece = ZNetScene.instance.GetPrefab(hash);
					if (!piece || !(piece.name.StartsWith("mm_place_", StringComparison.Ordinal) || piece.name == PondFrog.PrefabName)) return false;
				}
				if (obj.GetOwner() != sender) obj.SetOwner(sender);
				ZDOMan.instance.ForceSendZDO(target);
				removing[target] = Time.unscaledTime + 4f;
				return true;
			default: return false;
		}
	}

	private static void Request(ZRpc rpc, ZPackage packet)
	{
		if (!net || !net.IsServer() || !peers.TryGetValue(rpc, out var state) || packet == null ||
			packet.Size() < 52 || packet.Size() > 64 + MaxRows * 16 || !NetworkProtocol.TryReadHeader(packet)) return;
		var peer = net.GetPeer(rpc);
		int id = packet.ReadInt();
		if (peer == null || !peer.IsReady() || id <= state.Last) return;
		state.Last = id;
		var op = (Operation)packet.ReadInt();
		var point = packet.ReadVector3();
		float radius = packet.ReadSingle();
		int hash = packet.ReadInt();
		long river = packet.ReadLong();
		var target = packet.ReadZDOID();
		bool accepted = false;
		if (Time.unscaledTime >= state.Next)
		{
			state.Next = Time.unscaledTime + .05f;
			if (op == Operation.Path)
			{
				int length = packet.Size() - 56;
				accepted = length > 0 && packet.ReadInt() == length &&
					Allowed(peer.m_uid, op, point, radius, hash, river, target) &&
					PortalPermissions.PlayerFor(peer.m_uid, out var player, out _, out _) && CheckPath(packet, point, player);
			}
			else if (packet.Size() == 52) accepted = Allowed(peer.m_uid, op, point, radius, hash, river, target);
		}
		var reply = NetworkProtocol.CreatePacket();
		reply.Write(id);
		reply.Write(accepted);
		rpc.Invoke(NetworkProtocol.HoeReply, reply);
	}

	private static void Reply(ZRpc rpc, ZPackage packet)
	{
		if (!net || net.IsServer() || net.GetServerPeer()?.m_rpc != rpc || waiting == null ||
			packet == null || packet.Size() != 9 || !NetworkProtocol.TryReadHeader(packet) || packet.ReadInt() != request) return;
		var commit = waiting;
		waiting = null;
		if (!packet.ReadBool() || !MyDirtyHoeMod.Enabled || Time.unscaledTime > deadline)
		{
			Notice(Loc.T("HoeAuthority.Server_denied_the_action_Check_settings_distance"));
			return;
		}
		if (Player.m_localPlayer && Player.m_localPlayer.IsOwner() && !Player.m_localPlayer.IsDead()) commit();
	}

	internal static void Run(Operation op, Vector3 point, float radius, Action commit, int hash = 0, long river = 0, ZDOID target = default, byte[] path = null)
	{
		if (!MyDirtyHoeMod.Enabled || !net || !Player.m_localPlayer)
		{
			Notice(Loc.T("HoeAuthority.Dirty_Hoe_is_off_or_waiting_for"));
			return;
		}
		if (net.IsServer())
		{
			if (Allowed(ZNet.GetUID(), op, point, radius, hash, river, target)) commit();
			else Notice(Loc.T("HoeAuthority.Rules_or_ward_access_prevent_this_action"));
			return;
		}
		if (waiting != null) return;
		var server = net.GetServerPeer()?.m_rpc;
		if (server == null || !peers.ContainsKey(server))
		{
			Notice(Loc.T("HoeAuthority.Waiting_for_Dirty_Hoe_settings_from_the"));
			return;
		}
		waiting = commit;
		deadline = Time.unscaledTime + 3f;
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(++request);
		packet.Write((int)op);
		packet.Write(point);
		packet.Write(radius);
		packet.Write(hash);
		packet.Write(river);
		packet.Write(target);
		if (path != null) packet.Write(path);
		server.Invoke(NetworkProtocol.HoeIntent, packet);
	}

	[HarmonyPatch(typeof(Player), "TryPlacePiece"), HarmonyPrefix, HarmonyPriority(Priority.First)]
	private static bool Authorize(Player __instance, Piece piece)
	{
		if (!piece || !Selection_Patches.IsHoeTable(__instance.m_buildPieces)) return true;
		if (!MyDirtyHoeMod.Allowed(piece.name) || __instance != Player.m_localPlayer || !__instance.IsOwner() ||
			!net || !__instance.m_placementGhost) return false;
		if (replaying)
		{
			return piece == replaying && Radius(piece) == approvedRadius &&
				(__instance.m_placementGhost.transform.position - approvedPoint).sqrMagnitude < 1f;
		}
		var point = __instance.m_placementGhost.transform.position;
		float radius = Radius(piece);
		int hash = piece.name.GetStableHashCode();
		if (net.IsServer()) return Allowed(ZNet.GetUID(), IsPath(piece.name) ? Operation.Path : Operation.Place, point, radius, hash, 0, default);
		if (IsPath(piece.name)) return waiting == null && !approved;
		if (waiting != null) return false;
		if (piece.TryGetComponent(out ClutterBrush brush) && !brush.EraseMode && !Clutter_Patches.TryConsumePlaceClick()) return false;
		Run(Operation.Place, point, radius, () =>
		{
			if (__instance != Player.m_localPlayer) return;
			approved = piece;
			approvedPoint = point;
			approvedRadius = radius;
		}, hash);
		return false;
	}

	private static float Radius(Piece piece)
	{
		if (piece.TryGetComponent(out ClutterBrush brush)) return brush.CurrentRadius;
		if (piece.TryGetComponent(out TerrainOp operation))
		{
			if (TerrainReset_Patches.IsResetPiece(piece) || TerrainReset_Patches.CheckKeyHeld(MyDirtyHoeMod.GetToolModKey()))
				return TerrainReset_Patches.PieceRadius(piece);
			return Mathf.Max(0, operation.GetRadius() + MyDirtyHoeMod.lastTotalDelta);
		}
		return 0;
	}

	// Return a single authorized click to the normal input loop. The game owns the success
	// path including farming XP, build history, stamina, materials, effects and durability.
	[HarmonyPatch(typeof(Player), "UpdatePlacement"), HarmonyPrefix, HarmonyPriority(Priority.First)]
	private static void Replay(Player __instance, bool takeInput)
	{
		if (!approved || __instance != Player.m_localPlayer) return;
		var piece = approved;
		approved = null;
		if (!takeInput || !net || net.IsServer() || Time.unscaledTime > deadline || !MyDirtyHoeMod.Enabled ||
			!__instance.IsOwner() || __instance.IsDead() || !Selection_Patches.IsUsingHoe(__instance) ||
			!__instance.m_placementGhost || __instance.GetSelectedPiece() != piece || Hud.IsPieceSelectionVisible() ||
			(__instance.m_placementGhost.transform.position - approvedPoint).sqrMagnitude > 1f ||
			Radius(piece) != approvedRadius) return;
		replaying = piece;
		pressed(__instance) = Time.time;
	}

	[HarmonyPatch(typeof(Player), "UpdatePlacement"), HarmonyFinalizer]
	private static void Finish(Player __instance)
	{
		if (!replaying || __instance != Player.m_localPlayer) return;
		pressed(__instance) = -9999f;
		replaying = null;
		approvedPath = null;
	}
}
