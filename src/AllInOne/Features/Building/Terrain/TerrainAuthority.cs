// Authorize each click on the authenticated connection. Vanilla still checks tool costs,
// placement and durability. Only the current TerrainComp owner commits the terrain change.
using System;
using System.Collections.Generic;
using AllInOne.PortalList;
using HarmonyLib;
using UnityEngine;
using CameraConfig = Valheim_Build_Camera.Valheim_Build_CameraPlugin;

namespace AllInOne.TerrainTools;

[HarmonyPatch]
internal static class TerrainAuthority
{
	private sealed class Permit
	{
		internal int Id;
		internal Brush Action;
		internal float Expires;
		internal float Next;
		internal ZDOID Character;
	}

	// A failed ownership check may be redirected. An unacknowledged request is
	// never replayed because the old owner may already have changed the height.
	private sealed class Route
	{
		internal ZDOID Tile;
		internal Brush Action;
		internal float Expires;
		internal ZRpc Owner;
		internal bool Sent;
		internal int Request;
	}

	private static readonly Dictionary<int, Route> Routes = new();
	private static readonly List<int> Expired = new();
	private static readonly Dictionary<ZRpc, Permit> Connections = new();
	private static readonly List<ZRpc> Closed = new();
	private static readonly HashSet<ZDOID> Tiles = new();
	internal static readonly AccessTools.FieldRef<Player, GameObject> Ghost = AccessTools.FieldRefAccess<Player, GameObject>("m_placementGhost");
	private static readonly AccessTools.FieldRef<Player, bool> Free = AccessTools.FieldRefAccess<Player, bool>("m_noPlacementCost");
	private static readonly Func<Player, Piece, bool> Place = AccessTools.MethodDelegate<Func<Player, Piece, bool>>(
		AccessTools.Method(typeof(Player), "TryPlacePiece", new[] { typeof(Piece) }));
	private static Permit waiting, running;
	private static int nonce, dispatch, received;
	private static float nextPoll;

	internal static void Reset()
	{
		Connections.Clear();
		Routes.Clear();
		Tiles.Clear();
		waiting = running = null;
		nextPoll = 0;
		received = 0;
	}

	internal static void Poll(ZNet net)
	{
		if (Time.unscaledTime < nextPoll) return;
		nextPoll = Time.unscaledTime + .25f;
		if (waiting != null && Time.unscaledTime > waiting.Expires)
		{
			waiting = null;
			Notice(Loc.T("TerrainAuthority.Terrain_request_timed_out_Check_your_connection"));
		}
		Closed.Clear();
		foreach (var rpc in Connections.Keys)
			if (!rpc.IsConnected()) Closed.Add(rpc);
		foreach (var rpc in Closed) Connections.Remove(rpc);
		foreach (var peer in net.GetPeers())
		{
			var rpc = peer.m_rpc;
			if (rpc == null || !peer.IsReady() || Connections.ContainsKey(rpc) || !(net.IsServer() || peer.m_server)) continue;
			Connections.Add(rpc, new Permit());
			if (net.IsServer())
			{
				rpc.Register<ZPackage>(NetworkProtocol.TerrainIntent, Request);
				rpc.Register<ZPackage>(NetworkProtocol.TerrainApply, Commit);
			}
			else
			{
				rpc.Register<ZPackage>(NetworkProtocol.TerrainPermit, Reply);
				rpc.Register<ZPackage>(NetworkProtocol.TerrainApply, Owner);
			}
		}
		if (net.IsServer() && Routes.Count > 0)
		{
			Expired.Clear();
			foreach (var pair in Routes)
			{
				var route = pair.Value;
				if (route.Expires < Time.unscaledTime || !route.Action.Valid())
				{
					Expired.Add(pair.Key);
					AllInOnePlugin.Log.LogWarning(Loc.T("TerrainAuthority.Area_owner_did_not_confirm_Retries_stopped"));
				}
				else if (!route.Sent && Send(route)) Expired.Add(pair.Key);
			}
			foreach (int id in Expired) Routes.Remove(id);
		}
	}

	private static void Notice(string text)
	{
		if (!Settings.Dedicated && Player.m_localPlayer) Player.m_localPlayer.Message(MessageHud.MessageType.Center, text);
	}

	private static bool Header(ZPackage packet, int size) =>
		packet != null && packet.Size() == size && NetworkProtocol.TryReadHeader(packet);

	private static bool Allowed(long sender, Brush brush)
	{
		if (!ZNet.instance || !ZNet.instance.IsServer() || !ZNetScene.instance || ZDOMan.instance == null ||
			!brush.Valid() || !PortalPermissions.PlayerFor(sender, out var id, out var position, out _)) return false;
		if (sender != ZNet.GetUID())
		{
			var character = ZDOMan.instance.GetZDO(ZNet.instance.GetPeer(sender).m_characterID);
			if (character == null || character.GetOwner() != sender ||
				character.GetInt(ZDOVars.s_rightItem) != brush.Tool.Item.GetStableHashCode()) return false;
		}
		float reach = 7f;
		if (CameraConfig.Enabled?.Value == true) reach = Mathf.Max(reach, CameraConfig.distanceCanBuildFromAvatar.Value);
		return (position - brush.Point).sqrMagnitude <= reach * reach &&
			PortalPermissions.CanChange(brush.Point, id, brush.Footprint) && brush.AreaAllowed();
	}

	[HarmonyPatch(typeof(Player), "TryPlacePiece"), HarmonyPrefix, HarmonyPriority(Priority.First)]
	private static bool Authorize(Player __instance, Piece piece, out bool __state)
	{
		__state = false;
		if (Settings.Dedicated || !piece || __instance != Player.m_localPlayer || !TerrainCatalog.TryGet(piece, out var tool)) return true;
		if (!Settings.Ready || !ZNet.instance) return false;
		if (!TerrainModule.Active) return !tool.Custom;
		if (!tool.Allowed || !Ghost(__instance) || !__instance.IsOwner()) return false;
		if (running != null) return running.Action.Tool == tool;
		if (__instance.GetPlacementStatus() != Player.PlacementStatus.Valid) return false;
		var brush = TerrainModule.Current(tool, Ghost(__instance).transform.position);
		if (!brush.Valid() || !PrivateArea.CheckAccess(brush.Point, brush.Footprint, true) || !brush.AreaAllowed())
		{
			Notice(Loc.T("TerrainAuthority.Cannot_modify_this_area"));
			return false;
		}
		if (ZNet.instance.IsServer())
		{
			if (!Allowed(ZNet.GetUID(), brush))
			{
				Notice(Loc.T("TerrainAuthority.Out_of_range_or_protected"));
				return false;
			}
			__state = true;
			running = new Permit { Action = brush };
			return true;
		}
		if (waiting != null) return false;
		var server = ZNet.instance.GetServerPeer()?.m_rpc;
		if (server == null || !Connections.ContainsKey(server))
		{
			Notice(Loc.T("TerrainAuthority.Waiting_for_terrain_settings"));
			return false;
		}
		waiting = new Permit { Action = brush, Id = ++nonce, Expires = Time.unscaledTime + 3 };
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(waiting.Id);
		brush.Write(packet);
		server.Invoke(NetworkProtocol.TerrainIntent, packet);
		return false;
	}

	[HarmonyPatch(typeof(Player), "TryPlacePiece"), HarmonyFinalizer]
	private static void FinishHost(bool __state, bool __result, Exception __exception)
	{
		if (!__state) return;
		try
		{
			if (__result && __exception == null)
				foreach (var id in Tiles) Dispatch(id, running.Action);
		}
		finally { Tiles.Clear(); running = null; }
	}

	private static void Request(ZRpc rpc, ZPackage packet)
	{
		if (!ZNet.instance || !ZNet.instance.IsServer() || !Connections.TryGetValue(rpc, out var state) || !Header(packet, 36)) return;
		var peer = ZNet.instance.GetPeer(rpc);
		int id = packet.ReadInt();
		if (peer == null || !peer.IsReady() || id <= state.Id) return;
		state.Id = id;
		state.Expires = 0;
		var brush = Brush.Read(packet);
		bool accepted = Time.unscaledTime >= state.Next && Allowed(peer.m_uid, brush);
		if (accepted)
		{
			state.Next = Time.unscaledTime + .1f;
			state.Action = brush;
			state.Character = peer.m_characterID;
			state.Expires = Time.unscaledTime + 4;
		}
		var answer = NetworkProtocol.CreatePacket();
		answer.Write(id);
		answer.Write(accepted);
		rpc.Invoke(NetworkProtocol.TerrainPermit, answer);
	}

	private static bool FromServer(ZRpc rpc) => ZNet.instance && !ZNet.instance.IsServer() &&
		ZNet.instance.GetServerPeer()?.m_rpc == rpc && Connections.ContainsKey(rpc);

	private static void Reply(ZRpc rpc, ZPackage packet)
	{
		if (waiting == null || !FromServer(rpc) || !Header(packet, 9) || packet.ReadInt() != waiting.Id) return;
		var permit = waiting;
		waiting = null;
		var brush = permit.Action;
		if (!packet.ReadBool() || !brush.Valid() || permit.Expires < Time.unscaledTime)
		{
			Notice(Loc.T("TerrainAuthority.Server_denied_terrain_changes_Check_range_tool"));
			return;
		}
		var player = Player.m_localPlayer;
		if (!player || !player.IsOwner() || player.IsDead() || !player.InPlaceMode() || !Ghost(player) ||
			Hud.IsPieceSelectionVisible() || player.GetPlacementStatus() != Player.PlacementStatus.Valid ||
			(Ghost(player).transform.position - brush.Point).sqrMagnitude > 1f) return;
		var piece = player.GetSelectedPiece();
		var item = player.GetRightItem();
		if (!piece || piece.gameObject != brush.Tool.Operation.gameObject || item == null ||
			item.m_shared.m_buildPieces != brush.Tool.Table || !ZoneSystem.instance) return;
		bool free = Free(player) || ZoneSystem.instance.GetGlobalKey(piece.FreeBuildKey());
		float stamina = Free(player) ? 0 : player.GetBuildStamina();
		if ((!free && !player.HaveRequirements(piece, Player.RequirementMode.CanBuild)) ||
			!player.HaveStamina(stamina) || (item.m_shared.m_useDurability && item.m_durability <= 0)) return;
		running = permit;
		try
		{
			// The original UpdatePlacement already saw a failed attempt. Pay only for a successful replay.
			if (!Place(player, piece) || Tiles.Count == 0) return;
			// A newly created compiler may not yet exist on the server. The approved
			// actor already owns it and can commit locally without a second RPC.
			Tiles.RemoveWhere(id => TerrainWriter.Apply(id, brush));
			if (!free) player.ConsumeResources(piece.m_resources, 0);
			if (stamina > 0) player.UseStamina(stamina);
			if (!Free(player) && item.m_shared.m_useDurability)
				item.m_durability -= player.GetPlaceDurability(item) * Game.m_durabilityRate;
			if (Tiles.Count == 0) return;
			var commit = NetworkProtocol.CreatePacket();
			commit.Write(permit.Id);
			commit.Write(Tiles.Count);
			foreach (var id in Tiles) commit.Write(id);
			rpc.Invoke(NetworkProtocol.TerrainApply, commit);
		}
		finally { Tiles.Clear(); running = null; }
	}

	// Capture only the operation currently authorized. Other mods (in particular MyDirtyHoe)
	// keep their original serialization, ownership and undo implementation.
	private static bool Ours(TerrainOp operation) => running != null && operation &&
		Utils.GetPrefabName(operation.gameObject.name) == running.Action.Tool.Id;

	[HarmonyPatch(typeof(TerrainOp), "Awake"), HarmonyPrefix]
	private static void PrepareOperation(TerrainOp __instance)
	{
		if (!Ours(__instance) || TerrainOp.m_forceDisableTerrainOps) return;
		__instance.m_settings = running.Action.Make();
		__instance.transform.position = running.Action.Point;
	}

	[HarmonyPatch(typeof(TerrainOp), nameof(TerrainOp.GetRadius)), HarmonyPostfix]
	private static void Radius(TerrainOp __instance, ref float __result)
	{
		if (Ours(__instance)) __result = running.Action.Tool.Square ? 1.415f : running.Action.Range;
	}

	[HarmonyPatch(typeof(TerrainComp), nameof(TerrainComp.ApplyOperation)), HarmonyPrefix]
	private static bool Tile(TerrainComp __instance, TerrainOp modifier)
	{
		if (!Ours(modifier)) return true;
		var view = __instance.GetComponent<ZNetView>();
		if (view && view.IsValid()) Tiles.Add(view.GetZDO().m_uid);
		return false;
	}

	private static void Commit(ZRpc rpc, ZPackage packet)
	{
		if (!ZNet.instance || !ZNet.instance.IsServer() || !Connections.TryGetValue(rpc, out var state)) return;
		if (Header(packet, 9))
		{
			int serial = packet.ReadInt();
			if (!Routes.TryGetValue(serial, out var route) || !route.Sent || route.Owner != rpc) return;
			if (packet.ReadBool()) Routes.Remove(serial);
			else route.Sent = false;
			return;
		}
		if (state.Expires <= Time.unscaledTime || packet == null || packet.Size() < 12 || packet.Size() > 120 ||
			!NetworkProtocol.TryReadHeader(packet) || packet.ReadInt() != state.Id) return;
		state.Expires = 0; // consume before dispatch, including on malformed or stale submissions
		var peer = ZNet.instance.GetPeer(rpc);
		int count = packet.ReadInt();
		if (count < 1 || count > 9 || packet.Size() != 12 + count * 12 || peer == null ||
			state.Character != peer.m_characterID || !Allowed(peer.m_uid, state.Action)) return;
		var ids = new HashSet<ZDOID>();
		for (int i = 0; i < count; i++) ids.Add(packet.ReadZDOID());
		foreach (var id in ids) Dispatch(id, state.Action);
	}

	private static void Dispatch(ZDOID id, Brush brush)
	{
		var route = new Route { Request = ++dispatch, Tile = id, Action = brush, Expires = Time.unscaledTime + 4f };
		if (!Send(route)) Routes.Add(route.Request, route);
	}

	private static bool Send(Route route)
	{
		var zdo = ZDOMan.instance?.GetZDO(route.Tile);
		if (zdo == null || !zdo.IsValid() || !ZNetScene.instance) return false;
		var prefab = ZNetScene.instance.GetPrefab(zdo.GetPrefab());
		if (!prefab || !prefab.GetComponent<TerrainComp>()) return true;
		var offset = zdo.GetPosition() - route.Action.Point;
		if (Math.Abs(offset.x) > 33 + route.Action.Range || Math.Abs(offset.z) > 33 + route.Action.Range) return true;
		if (zdo.IsOwner()) return TerrainWriter.Apply(route.Tile, route.Action);
		var rpc = ZNet.instance.GetPeer(zdo.GetOwner())?.m_rpc;
		if (rpc == null || !Connections.ContainsKey(rpc) || rpc == route.Owner) return false;
		route.Owner = rpc;
		route.Sent = true;
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(route.Request);
		packet.Write(++dispatch);
		packet.Write(route.Tile);
		route.Action.Write(packet);
		rpc.Invoke(NetworkProtocol.TerrainApply, packet);
		return false;
	}

	private static void Owner(ZRpc rpc, ZPackage packet)
	{
		if (!FromServer(rpc) || !Header(packet, 52)) return;
		int request = packet.ReadInt();
		int serial = packet.ReadInt();
		if (serial <= received) return;
		received = serial;
		var id = packet.ReadZDOID();
		var brush = Brush.Read(packet);
		bool applied = brush.Valid() && TerrainWriter.Apply(id, brush);
		var receipt = NetworkProtocol.CreatePacket();
		receipt.Write(request);
		receipt.Write(applied);
		rpc.Invoke(NetworkProtocol.TerrainApply, receipt);
	}
}
