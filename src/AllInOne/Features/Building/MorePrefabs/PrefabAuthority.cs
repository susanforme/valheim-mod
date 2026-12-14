using Jotunn.Configs;
using System;
using System.Collections.Generic;
using System.Linq;
using AllInOne;
using AllInOne.PortalList;
using HarmonyLib;
using Jotunn.Managers;
using Jotunn.Utils;
using MVBP.Extensions;
using MVBP.Functions;
using MVBP.PrefabManagement;
using UnityEngine;
using CameraConfig = Valheim_Build_Camera.Valheim_Build_CameraPlugin;
using PackSettings = AllInOne.Settings;

namespace MVBP;

// A client may request an action only on its authenticated connection. The server checks
// the actual character and tool. The player owns placement and the current ZDO owner removes.
[HarmonyPatch]
internal static class PrefabAuthority
{
	private static readonly Dictionary<ZRpc, int> Connections = new();
	private static readonly Dictionary<ZDOID, float> Removing = new();
	private static readonly AccessTools.FieldRef<Player, GameObject> Ghost =
		AccessTools.FieldRefAccess<Player, GameObject>("m_placementGhost");
	private static readonly AccessTools.FieldRef<Player, bool> Free =
		AccessTools.FieldRefAccess<Player, bool>("m_noPlacementCost");
	private static readonly Func<Player, Piece, bool> Place = AccessTools.MethodDelegate<Func<Player, Piece, bool>>(
		AccessTools.Method(typeof(Player), "TryPlacePiece", new[] { typeof(Piece) }));
	private static int sequence, pending;
	private static float nextPoll, expires;
	private static Piece selected, approved;
	private static Vector3 target;
	private static bool lastAdmin;

	internal static bool LocalAdmin => ZNet.instance && (ZNet.instance.IsServer() ||
		!PackSettings.Dedicated && SynchronizationManager.Instance.PlayerIsAdmin);

	internal static void Reset()
	{
		Connections.Clear();
		Removing.Clear();
		pending = 0;
		selected = approved = null;
		nextPoll = 0;
	}

	internal static void Poll()
	{
		var net = ZNet.instance;
		if (!net || Time.unscaledTime < nextPoll) return;
		nextPoll = Time.unscaledTime + .25f;
		if (pending != 0 && expires < Time.unscaledTime)
		{
			pending = 0;
			Notice(Loc.T("PrefabAuthority.Build_request_timed_out_Check_the_server"));
		}
		if (lastAdmin != LocalAdmin) { lastAdmin = LocalAdmin; MorePrefabs.Dirty = true; }
		foreach (var rpc in Connections.Keys.Where(r => !r.IsConnected()).ToArray()) Connections.Remove(rpc);
		foreach (var id in Removing.Where(kv => kv.Value < Time.unscaledTime).Select(kv => kv.Key).ToArray()) Removing.Remove(id);
		foreach (var peer in net.GetPeers())
		{
			var rpc = peer.m_rpc;
			if (rpc == null || !peer.IsReady() || Connections.ContainsKey(rpc) || !(net.IsServer() || peer.m_server)) continue;
			Connections.Add(rpc, 0);
			if (net.IsServer())
			{
				rpc.Register<ZPackage>(NetworkProtocol.PrefabIntent, PlaceRequest);
				rpc.Register<ZPackage>(NetworkProtocol.PrefabRemoval, RemoveRequest);
			}
			else
			{
				rpc.Register<ZPackage>(NetworkProtocol.PrefabPermit, Permit);
				rpc.Register<ZPackage>(NetworkProtocol.PrefabOwner, RemoveAtOwner);
			}
		}
	}

	private static void Notice(string text)
	{
		if (!PackSettings.Dedicated && Player.m_localPlayer)
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, text);
	}

	private static bool FromServer(ZRpc rpc) => ZNet.instance && !ZNet.instance.IsServer() &&
		ZNet.instance.GetServerPeer()?.m_rpc == rpc && Connections.ContainsKey(rpc);
	private static bool Begin(ZRpc rpc, ZPackage packet, out int nonce)
	{
		nonce = 0;
		if (!ZNet.instance || !ZNet.instance.IsServer() || !Connections.TryGetValue(rpc, out int last) ||
			!NetworkProtocol.TryReadHeader(packet) || packet.Size() < 8) return false;
		nonce = packet.ReadInt();
		if (nonce <= last) return false;
		Connections[rpc] = nonce;
		return true;
	}

	private static bool Allowed(ZRpc rpc, int hash, Vector3 point, ZDO removed = null)
	{
		if (!MorePrefabs.Ready || !ZNet.instance || !ZNet.instance.IsServer() || !ZNetScene.instance || !ObjectDB.instance) return false;
		var net = ZNet.instance;
		var peer = rpc == null ? null : net.GetPeer(rpc);
		if (rpc != null && (peer == null || peer.m_rpc != rpc || peer.m_uid == ZNet.GetUID())) return false;
		long sender = peer?.m_uid ?? ZNet.GetUID();
		if (!PortalPermissions.PlayerFor(sender, out var player, out var position, out _)) return false;
		bool admin = rpc == null || net.IsAdmin(rpc.GetSocket().GetHostName());
		var prefab = ZNetScene.instance.GetPrefab(hash);
		if (!prefab) return false;
		bool seasonal = MorePrefabs.IsSeasonal(prefab);
		PrefabConfigManager.TryGetPrefabConfig(prefab.name, out var config, true);
		if (seasonal)
		{
			if (removed != null || !MorePrefabs.SeasonalPiecePatchesEnabled) return false;
		}
		else if (config == null || !config.IsBound || !MorePrefabs.Enabled(config, admin)) return false;
		var character = peer == null ? null : ZDOMan.instance.GetZDO(peer.m_characterID);
		if (peer != null && (character == null || character.GetOwner() != sender)) return false;
		var tool = peer == null ? Player.m_localPlayer.GetRightItem()?.m_shared.m_buildPieces :
			ObjectDB.instance.GetItemPrefab(character.GetInt(ZDOVars.s_rightItem))?.GetComponent<ItemDrop>()?.m_itemData?.m_shared.m_buildPieces;
		if (!tool || !tool.m_pieces.Contains(prefab)) return false;
		float reach = 7f;
		if (CameraConfig.Enabled?.Value == true) reach = Mathf.Max(reach, CameraConfig.distanceCanBuildFromAvatar.Value);
		if (!((position - point).sqrMagnitude <= reach * reach) || !PortalPermissions.CanChange(point, player) ||
			Location.IsInsideNoBuildLocation(point)) return false;
		if (removed == null) return !Character.InInterior(point) || prefab.GetComponent<Piece>().m_allowedInDungeons;
		long creator = removed.GetLong(ZDOVars.s_creator);
		return creator != 0 && (!MVPrefabManager.IsNonRemovablePiece(config.Piece) ||
			creator == player || admin && MorePrefabs.IsAdminDeconstructOtherPlayers);
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Player), "TryPlacePiece")]
	private static bool Authorize(Player __instance, Piece piece)
	{
		if (!piece || (!MVPrefabManager.IsPatchedByMVBP(piece) && !MorePrefabs.IsSeasonal(piece.gameObject))) return true;
		if (PackSettings.Dedicated || !MorePrefabs.Ready || __instance != Player.m_localPlayer ||
			!__instance.IsOwner() || !Ghost(__instance) || !ZNet.instance) return false;
		if (approved) return approved == piece;
		if (__instance.GetPlacementStatus() != Player.PlacementStatus.Valid) return false;
		var point = Ghost(__instance).transform.position;
		int hash = piece.gameObject.GetPrefabName().GetStableHashCode();
		if (ZNet.instance.IsServer()) return Allowed(null, hash, point);
		var server = ZNet.instance.GetServerPeer()?.m_rpc;
		if (pending != 0 || server == null || !Connections.ContainsKey(server)) return false;
		pending = ++sequence;
		selected = piece;
		target = point;
		expires = Time.unscaledTime + 3;
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(pending);
		packet.Write(hash);
		packet.Write(target);
		server.Invoke(NetworkProtocol.PrefabIntent, packet);
		return false;
	}

	private static void PlaceRequest(ZRpc rpc, ZPackage packet)
	{
		if (packet == null || packet.Size() != 24 || !Begin(rpc, packet, out int nonce)) return;
		var reply = NetworkProtocol.CreatePacket();
		reply.Write(nonce);
		reply.Write(Allowed(rpc, packet.ReadInt(), packet.ReadVector3()));
		rpc.Invoke(NetworkProtocol.PrefabPermit, reply);
	}

	private static void Permit(ZRpc rpc, ZPackage packet)
	{
		if (!FromServer(rpc) || pending == 0 || packet == null || packet.Size() != 9 ||
			!NetworkProtocol.TryReadHeader(packet) || packet.ReadInt() != pending) return;
		pending = 0;
		if (!packet.ReadBool() || !MorePrefabs.Ready || expires < Time.unscaledTime)
		{
			Notice(Loc.T("PrefabAuthority.Server_denied_building_Check_permissions_distance_and"));
			return;
		}
		var player = Player.m_localPlayer;
		if (!selected || !player || !player.IsOwner() || player.IsDead() || !player.InPlaceMode() ||
			!Ghost(player) || player.GetSelectedPiece() != selected || !selected.m_enabled ||
			player.GetPlacementStatus() != Player.PlacementStatus.Valid || !ZoneSystem.instance ||
			(Ghost(player).transform.position - target).sqrMagnitude > .01f ||
			!PrivateArea.CheckAccess(target) || Location.IsInsideNoBuildLocation(target)) return;
		var tool = player.GetRightItem();
		if (tool == null || !tool.m_shared.m_buildPieces || !tool.m_shared.m_buildPieces.m_pieces.Contains(selected.gameObject)) return;
		bool free = Free(player) || ZoneSystem.instance.GetGlobalKey(selected.FreeBuildKey());
		float stamina = Free(player) ? 0f : player.GetBuildStamina();
		if ((!free && !player.HaveRequirements(selected, Player.RequirementMode.CanBuild)) ||
			!player.HaveStamina(stamina) || tool.m_shared.m_useDurability && tool.m_durability <= 0) return;
		// The original update received false. Only charge once, after successful placement.
		approved = selected;
		try
		{
			if (!Place(player, approved)) return;
			if (!free) player.ConsumeResources(approved.m_resources, 0);
			if (stamina > 0) player.UseStamina(stamina);
			if (!Free(player) && tool.m_shared.m_useDurability)
				tool.m_durability -= player.GetPlaceDurability(tool) * Game.m_durabilityRate;
		}
		finally { approved = null; }
	}

	internal static bool CanRemove(Piece piece) => piece.IsPlacedByPlayer() &&
		PrefabConfigManager.TryGetPrefabConfig(piece.gameObject, out var config, true) &&
		MorePrefabs.Enabled(config, LocalAdmin) && (!MVPrefabManager.IsNonRemovablePiece(piece) ||
		piece.IsCreator() || LocalAdmin && MorePrefabs.IsAdminDeconstructOtherPlayers);

	internal static bool RequestRemoval(ZNetView view)
	{
		if (!view.IsValid() || !ZNet.instance) return false;
		var id = view.GetZDO().m_uid;
		if (ZNet.instance.IsServer()) return Dispatch(null, id);
		var server = ZNet.instance.GetServerPeer()?.m_rpc;
		if (server == null || !Connections.ContainsKey(server)) return false;
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(++sequence);
		packet.Write(id);
		server.Invoke(NetworkProtocol.PrefabRemoval, packet);
		return true;
	}

	private static void RemoveRequest(ZRpc rpc, ZPackage packet)
	{
		if (packet == null || packet.Size() != 20 || !Begin(rpc, packet, out _)) return;
		Dispatch(rpc, packet.ReadZDOID());
	}

	private static bool Dispatch(ZRpc rpc, ZDOID id)
	{
		var zdo = ZDOMan.instance?.GetZDO(id);
		if (zdo == null || !zdo.IsValid() || Removing.ContainsKey(id) ||
			!Allowed(rpc, zdo.GetPrefab(), zdo.GetPosition(), zdo)) return false;
		Removing[id] = Time.unscaledTime + 3;
		if (zdo.IsOwner()) return Remove(id);
		var owner = ZNet.instance.GetPeer(zdo.GetOwner())?.m_rpc;
		if (owner == null || !Connections.ContainsKey(owner)) return false;
		var command = NetworkProtocol.CreatePacket();
		command.Write(id);
		owner.Invoke(NetworkProtocol.PrefabOwner, command);
		return true;
	}

	private static void RemoveAtOwner(ZRpc rpc, ZPackage packet)
	{
		if (FromServer(rpc) && packet != null && packet.Size() == 16 && NetworkProtocol.TryReadHeader(packet))
			Remove(packet.ReadZDOID());
	}

	private static bool Remove(ZDOID id)
	{
		if (!MorePrefabs.Ready || !ZNetScene.instance) return false;
		var obj = ZNetScene.instance.FindInstance(id);
		if (!obj || !obj.TryGetComponent<Piece>(out var piece) || !piece.IsPlacedByPlayer() ||
			!MVPrefabManager.IsPatchedByMVBP(piece) || !piece.CanBeRemoved() || !piece.m_nview ||
			!piece.m_nview.IsValid() || !piece.m_nview.IsOwner() || piece.m_nview.GetZDO().GetBool(SaveKeys.PrefabRefunded)) return false;
		Removal.PlayerPatch.RemoveOwned(piece);
		return true;
	}
}
