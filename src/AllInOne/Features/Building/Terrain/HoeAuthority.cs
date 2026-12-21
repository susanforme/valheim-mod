using System;
using System.Collections.Generic;
using AllInOne.Terrain.Caves.Voxels;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.TerrainTools;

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
	private static readonly PeerChannel<Peer> peers = new(NetworkProtocol.HoeIntent, Request, NetworkProtocol.HoeReply, Reply);
	private static readonly Dictionary<ZDOID, float> removing = new();
	private static readonly List<ZDOID> expired = new();
	private static readonly AccessTools.FieldRef<Player, float> pressed =
		AccessTools.FieldRefAccess<Player, float>("m_placePressedTime");
	private static Piece approved;
	private static Piece awaitingPlacement;
	internal static bool HoldsPlacement(Piece piece) => piece && (piece == awaitingPlacement || piece == approved);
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
		awaitingPlacement = null;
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
			awaitingPlacement = null;
			Notice(Loc.T("HoeAuthority.Dirty_Hoe_received_no_confirmation_Action_canceled"));
		}
		expired.Clear();
		foreach (var pair in removing) if (pair.Value < Time.unscaledTime) expired.Add(pair.Key);
		foreach (var key in expired) removing.Remove(key);
		peers.Activate();
	}

	private static void Notice(string message)
	{
		if (!Settings.Dedicated && Player.m_localPlayer) Player.m_localPlayer.Message(MessageHud.MessageType.Center, message);
	}

	private static bool Allowed(long sender, Operation op, Vector3 point, float radius, int hash, long river, ZDOID target)
	{
		if (!net || !net.IsServer() || !LandscapeTools.Enabled || !ZNetScene.instance || ZDOMan.instance == null ||
			!(radius >= 0 && radius <= 256f) || !WorldAccess.ResolvePlayer(sender, out var player, out var origin, out var actor))
			return false;
		float reach = PlacementRules.Reach(9f);
		if (op is Operation.Reset or Operation.Forestry or Operation.Pieces or Operation.ResetCommand) reach = 4f;
		else
		{
			if (sender != ZNet.GetUID())
			{
				if (actor.GetInt(ZDOVars.s_rightItem) != "DirtyHoe".GetStableHashCode()) return false;
			}
			if (op is Operation.Undo or Operation.PlantUndo) reach = Mathf.Max(reach, 128f + radius);
		}
		var delta = point - origin;
		if (!(delta.x * delta.x + delta.z * delta.z <= reach * reach) ||
			!PlacementRules.CanChange(point, player, radius)) return false;
		switch (op)
		{
			case Operation.Path:
			case Operation.Place:
				var table = PieceManager.Instance.GetPieceTable("_DirtyHoePieceTable");
				var prefab = table ? table.m_pieces.Find(p => p && p.name.GetStableHashCode() == hash) : null;
				return prefab && LandscapeTools.Allowed(prefab.name) && IsPath(prefab.name) == (op == Operation.Path) &&
					(!prefab.GetComponent<ClutterBrush>() || radius <= ClutterBrush.MaxRadius);
			case Operation.Reset:
				return radius == LandscapeSettings.hotKeyRadius.Value;
			case Operation.ResetCommand:
				return LandscapeSettings.enableCommands.Value && radius > 0;
			case Operation.Forestry:
				return LandscapeSettings.enableCommands.Value && radius == LandscapeSettings.forestRadius.Value;
			case Operation.Pieces:
				return LandscapeSettings.enableCommands.Value && radius == LandscapeSettings.pieceRadius.Value;
			case Operation.Undo:
				return LandscapeSettings.undoSteps.Value > 0 && (river == 0 || RiverSection.TryRemove(player, origin, river, 2));
			case Operation.River:
				return RiverSection.TryRemove(player, origin, river, 1);
			case Operation.Remove:
			case Operation.PlantUndo:
				var obj = ZDOMan.instance.GetZDO(target);
				if (obj == null || !obj.IsValid() || removing.ContainsKey(target) ||
					obj.GetPrefab() != hash || (obj.GetPosition() - point).sqrMagnitude > 1f ||
					!WorldAccess.CanChange(obj, player)) return false;
				if (op == Operation.PlantUndo)
				{
					if (!LandscapeSettings.enablePlanting.Value || obj.GetLong(ZDOVars.s_creator) != player) return false;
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
		var peer = PeerSession.GetClient(rpc);
		int id = packet.ReadInt();
		if (peer == null || id <= state.Last) return;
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
					WorldAccess.PlayerFor(peer.m_uid, out var player, out _) && CheckPath(packet, point, player);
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
		awaitingPlacement = null;
		if (!packet.ReadBool() || !LandscapeTools.Enabled || Time.unscaledTime > deadline)
		{
			Notice(Loc.T("HoeAuthority.Server_denied_the_action_Check_settings_distance"));
			return;
		}
		if (Player.m_localPlayer && Player.m_localPlayer.IsOwner() && !Player.m_localPlayer.IsDead()) commit();
	}

	internal static void Run(Operation op, Vector3 point, float radius, Action commit, int hash = 0, long river = 0, ZDOID target = default, byte[] path = null)
	{
		if (!LandscapeTools.Enabled || !net || !Player.m_localPlayer)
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
	private static bool AllInOne_AuthorizeHoe(Player __instance, Piece piece, bool __runOriginal)
	{
		// HarmonyX still runs this prefix while the earlier material request is pending.
		if (!__runOriginal || !piece || !Selection_Patches.IsHoeTable(__instance.m_buildPieces)) return true;
		if (!LandscapeTools.Allowed(piece.name) || __instance != Player.m_localPlayer || !__instance.IsOwner() ||
			!net || !__instance.m_placementGhost) return false;
		if (replaying)
		{
			return piece == replaying && Radius(piece) == approvedRadius &&
				(__instance.m_placementGhost.transform.position - approvedPoint).sqrMagnitude < 1f;
		}
		var point = __instance.m_placementGhost.transform.position;
		float radius = Radius(piece);
		int hash = piece.name.GetStableHashCode();
		if (net.IsServer())
		{
			if (Allowed(ZNet.GetUID(), IsPath(piece.name) ? Operation.Path : Operation.Place, point, radius, hash, 0, default)) return true;
			Notice(Loc.T("HoeAuthority.Rules_or_ward_access_prevent_this_action"));
			return false;
		}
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
		if (waiting != null) awaitingPlacement = piece;
		return false;
	}

	private static float Radius(Piece piece)
	{
		if (piece.TryGetComponent(out ClutterBrush brush)) return brush.CurrentRadius;
		if (piece.TryGetComponent(out TerrainOp operation))
		{
			if (TerrainReset_Patches.IsResetPiece(piece) || TerrainReset_Patches.CheckKeyHeld(LandscapeTools.GetToolModKey()))
				return TerrainReset_Patches.PieceRadius(piece);
			float radius = Mathf.Max(0, operation.GetRadius() + LandscapeTools.lastTotalDelta);
			return piece.name == LandscapeTools.RaisePiece && VoxelWorld.IsCarvedGroundAt(Player.m_localPlayer.m_placementGhost.transform.position)
				? VoxelWorld.RaiseRadius(radius) : radius;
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
		if (!takeInput || !net || net.IsServer() || Time.unscaledTime > deadline || !LandscapeTools.Enabled ||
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
