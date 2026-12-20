using HarmonyLib;
using UnityEngine;
using TorchAction = AllInOne.NetworkProtocol.TorchAction;

namespace AllInOne;

// Only the server creates the nonpersistent ZDO. A permit reserves a checked
// location, not a torch. Vanilla can still reject the click before PlacePiece.
[HarmonyPatch]
internal static class TorchAuthority
{
	private sealed class Permit
	{
		internal readonly RequestSequence Sequence = new();
		internal long Ticket;
		internal float Until, Next;
		internal Vector3 Point;
		internal long Player;
		internal ZDOID Character;
	}

	private static readonly PeerChannel<Permit> Peers = new(NetworkProtocol.TorchIntent, Request,
		NetworkProtocol.TorchPermit, Reply, NetworkProtocol.TorchCommit, Commit, NetworkProtocol.TorchResult, Result);
	private static readonly TorchReceipts Receipts = new();
	private static readonly TorchLifetime<ZDOID> Live = new();
	private static readonly RequestSequence Clicks = new();
	private static int pending;
	private static long approved;
	private static float deadline, next, queryAt;
	private static string journalKey;
	private static GameObject ghost;
	private static Vector3 target;

	internal static void Reset()
	{
		Peers.Clear();
		Live.Clear();
		Receipts.Clear();
		Clicks.Reset();
		Hammer.Clear();
		journalKey = null;
		ghost = null;
		next = queryAt = 0;
		pending = 0;
		approved = 0;
	}

	internal static void Tick()
	{
		if (Time.unscaledTime < next) return;
		next = Time.unscaledTime + .25f;
		Peers.Activate();
		if (Live.Count > 0 && ZNet.instance.IsServer())
			Live.Expire(ZNet.instance.GetTime().Ticks, Destroy);
		if (!ZNet.instance.IsServer() && Time.unscaledTime >= queryAt)
			Recover();
		if (pending != 0 && Time.unscaledTime > deadline)
		{
			pending = 0;
			Notice(Loc.T("PrefabAuthority.Build_request_timed_out_Check_the_server"));
		}
	}

	private static void Notice(string text)
	{
		if (!Settings.Dedicated && Player.m_localPlayer)
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, text);
	}

	private static bool Allowed(long sender, Vector3 point, out long player, bool placement)
	{
		player = 0;
		if (!PeerSession.Current || !ZNet.instance.IsServer() || !ZNetScene.instance || !ObjectDB.instance ||
			ZDOMan.instance == null || !TemporaryTorch.Recipe || !ZNetScene.instance.GetPrefab(TemporaryTorch.Hash) ||
			!WorldAccess.ResolvePlayer(sender, out player, out var origin, out var character)) return false;
		var table = character == null ? Player.m_localPlayer.GetRightItem()?.m_shared.m_buildPieces :
			ObjectDB.instance.GetItemPrefab(character.GetInt(ZDOVars.s_rightItem))?.GetComponent<ItemDrop>()?.m_itemData?.m_shared.m_buildPieces;
		if (!table || !table.m_pieces.Contains(TemporaryTorch.Recipe.gameObject) ||
			!WorldAccess.Within(origin, point, PlacementRules.Reach(7f)) || !PlacementRules.CanChange(point, player)) return false;
		// A dedicated server need not have the sender's terrain instantiated.
		return !placement || TemporaryTorch.Minutes > 0 && !Character.InInterior(point) &&
			(!Heightmap.GetHeight(point, out float y) || Mathf.Abs(point.y - y) <= 1f);
	}

	private static void Request(ZRpc rpc, ZPackage packet)
	{
		if (packet == null || packet.Size() != 20 || !NetworkProtocol.TryReadHeader(packet) ||
			!Peers.TryGetValue(rpc, out var permit) || PeerSession.GetClient(rpc) is not { } peer) return;
		int id = packet.ReadInt();
		if (!permit.Sequence.TryAccept(id)) return;
		var point = packet.ReadVector3();
		permit.Ticket = 0;
		if (Time.unscaledTime >= permit.Next)
		{
			permit.Next = Time.unscaledTime + .1f;
			if (Allowed(peer.m_uid, point, out permit.Player, true))
			{
				permit.Character = peer.m_characterID;
				permit.Ticket = Receipts.Grant(permit.Player);
				permit.Point = point;
				permit.Until = Time.unscaledTime + 4f;
			}
		}
		var reply = NetworkProtocol.CreatePacket();
		reply.Write(id);
		reply.Write(permit.Ticket);
		rpc.Invoke(NetworkProtocol.TorchPermit, reply);
	}

	private static bool SamePreview(Player player) => ghost && player && player.m_placementGhost == ghost &&
		player.GetSelectedPiece() == TemporaryTorch.Recipe && player.GetPlacementStatus() == Player.PlacementStatus.Valid &&
		(ghost.transform.position - target).sqrMagnitude <= .01f && Time.unscaledTime <= deadline;

	private static void Reply(ZRpc rpc, ZPackage packet)
	{
		if (pending == 0 || ZNet.instance.IsServer() || ZNet.instance.GetServerPeer()?.m_rpc != rpc ||
			packet == null || packet.Size() != 16 || !NetworkProtocol.TryReadHeader(packet) || packet.ReadInt() != pending) return;
		long ticket = packet.ReadLong();
		pending = 0;
		if (ticket == 0)
		{
			Notice(Loc.T("PrefabAuthority.Server_denied_building_Check_permissions_distance_and"));
			return;
		}
		var player = Player.m_localPlayer;
		if (!SamePreview(player) || player.IsDead() || !player.TakeInput()) return;
		approved = ticket;
		// Replay input, not payment. The ordinary hammer path rechecks the tool,
		// stamina and materials, including asynchronous nearby-container access.
		player.m_placePressedTime = Time.time;
	}

	private static void Commit(ZRpc rpc, ZPackage packet)
	{
		if (packet == null || packet.Size() != 13 || !NetworkProtocol.TryReadHeader(packet) ||
			!Peers.TryGetValue(rpc, out var permit) || PeerSession.GetClient(rpc) is not { } peer ||
			!WorldAccess.PlayerFor(peer.m_uid, out long player, out _)) return;
		var action = (TorchAction)packet.ReadByte();
		long ticket = packet.ReadLong();
		if (ticket == 0) return;
		if (action == TorchAction.Acknowledge)
		{
			Receipts.Acknowledge(player, ticket);
			return;
		}
		if (action is not (TorchAction.Commit or TorchAction.Query)) return;
		// Only the connection that obtained the permit can spawn the torch.
		// Reconnecting may settle its receipt, but can never replay placement.
		bool valid = action == TorchAction.Commit && ticket == permit.Ticket && player == permit.Player &&
			peer.m_characterID == permit.Character && Time.unscaledTime <= permit.Until;
		var decision = Receipts.Resolve(player, ticket, valid, () =>
		{
			// A withdrawal can take several seconds. Recheck the hammer,
			// reach, ward and server settings before committing the ZDO.
			if (!Allowed(peer.m_uid, permit.Point, out long current, true) || current != player) return false;
			Spawn(permit.Point, player, TemporaryTorch.Minutes);
			return true;
		});
		var reply = NetworkProtocol.CreatePacket();
		reply.Write(ticket);
		reply.Write((byte)decision);
		rpc.Invoke(NetworkProtocol.TorchResult, reply);
	}

	private static string JournalKey => journalKey ??= SaveKeys.TorchPending + ZNet.instance.GetWorldUID();

	private static void Send(ZRpc rpc, TorchAction action, long ticket)
	{
		var packet = NetworkProtocol.CreatePacket();
		packet.Write((byte)action);
		packet.Write(ticket);
		rpc.Invoke(NetworkProtocol.TorchCommit, packet);
	}

	private static void Recover()
	{
		var player = Player.m_localPlayer;
		if (!player || player.IsDead() || player.m_isLoading || !player.m_customData.TryGetValue(JournalKey, out var text)) return;
		if (!long.TryParse(text, out long ticket) || ticket == 0)
		{
			player.m_customData.Remove(JournalKey);
			AllInOnePlugin.Log.LogWarning("Invalid temporary torch receipt. No refund issued.");
			return;
		}
		var rpc = ZNet.instance.GetServerPeer()?.m_rpc;
		if (rpc == null || !rpc.IsConnected() || !Peers.ContainsKey(rpc)) return;
		queryAt = Time.unscaledTime + 3f;
		Send(rpc, TorchAction.Query, ticket);
	}

	private static void Result(ZRpc rpc, ZPackage packet)
	{
		if (ZNet.instance.IsServer() || ZNet.instance.GetServerPeer()?.m_rpc != rpc ||
			packet == null || packet.Size() != 13 || !NetworkProtocol.TryReadHeader(packet)) return;
		var player = Player.m_localPlayer;
		if (!player || player.IsDead() || player.m_isLoading || !TemporaryTorch.Recipe ||
			!player.m_customData.TryGetValue(JournalKey, out var text) || !long.TryParse(text, out long ticket) ||
			packet.ReadLong() != ticket) return;
		var decision = (TorchReceipts.Result)packet.ReadByte();
		if (decision is not (TorchReceipts.Result.Placed or TorchReceipts.Result.Rejected or TorchReceipts.Result.Unknown)) return;
		// Consume the local ticket before any inventory callbacks. A missing
		// server record (e.g. a restarted world) is not evidence of rejection.
		player.m_customData.Remove(JournalKey);
		if (decision == TorchReceipts.Result.Unknown)
		{
			AllInOnePlugin.Log.LogWarning("Temporary torch receipt no longer available. No refund issued.");
			Notice(Loc.T("PrefabAuthority.Build_request_timed_out_Check_the_server"));
			return;
		}
		Send(rpc, TorchAction.Acknowledge, ticket);
		if (decision != TorchReceipts.Result.Rejected) return;
		foreach (var cost in TemporaryTorch.Recipe.m_resources)
		{
			var item = cost.m_resItem.m_itemData.Clone();
			item.m_dropPrefab = cost.m_resItem.gameObject;
			item.m_stack = cost.GetAmount(0);
			if (!player.GetInventory().AddItem(item) && item.m_stack > 0)
				ItemDrop.DropItem(item, item.m_stack, player.transform.position + Vector3.up, Quaternion.identity);
		}
		Notice(Loc.T("PrefabAuthority.Server_denied_building_Check_permissions_distance_and"));
	}

	private static void Spawn(Vector3 point, long player, int minutes)
	{
		long until = ZNet.instance.GetTime().AddMinutes(minutes).Ticks;
		var record = ZDOMan.instance.CreateNewZDO(point, TemporaryTorch.Hash);
		record.Persistent = record.Distant = false;
		record.Type = TemporaryTorch.Recipe.GetComponent<ZNetView>().m_type;
		record.SetPrefab(TemporaryTorch.Hash);
		record.Set(ZDOVars.s_creator, player);
		record.Set(SaveKeys.TorchUntil, until);
		Live.Add(record.m_uid, player, until, Destroy);
	}

	internal static bool Remove(ZRpc rpc, ZDO record)
	{
		var peer = PeerSession.GetClient(rpc);
		return (rpc == null || peer != null) && Allowed(peer?.m_uid ?? ZNet.GetUID(), record.GetPosition(), out _, false) &&
			Live.Remove(record.m_uid, Destroy);
	}

	private static void Destroy(ZDOID id)
	{
		var record = ZDOMan.instance.GetZDO(id);
		if (record == null || !record.IsValid() || record.GetPrefab() != TemporaryTorch.Hash) return;
		if (!record.IsOwner()) record.SetOwner(ZDOMan.GetSessionID());
		ZDOMan.instance.DestroyZDO(record);
	}

	// Vanilla and the budgeted scene sweeper both reset the view, then destroy
	// nonpersistent objects. Keep only the server record until expiry or removal.
	[HarmonyPrefix, HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.DestroyZDO))]
	private static bool AllInOne_KeepTorch(ZDO zdo) =>
		Live.Count == 0 || zdo.GetPrefab() != TemporaryTorch.Hash || !Live.Contains(zdo.m_uid);

	[HarmonyPatch]
	internal static class Hammer
	{
		private static Player payer;
		private static Vector3 position;
		private static long ticket, creator;
		private static int duration;

		internal static void Clear()
		{
			payer = null;
			ticket = creator = 0;
		}

		[HarmonyPrefix, HarmonyPriority(Priority.First + 100), HarmonyPatch(typeof(Player), nameof(Player.TryPlacePiece))]
		private static bool AllInOne_RequestTorch(Player __instance, Piece piece, bool __runOriginal)
		{
			if (!piece || piece != TemporaryTorch.Recipe) return true;
			if (!__runOriginal || TemporaryTorch.Minutes <= 0 || !PeerSession.Current ||
				__instance != Player.m_localPlayer || !__instance.IsOwner() || !__instance.m_placementGhost) return false;
			var point = __instance.m_placementGhost.transform.position;
			if (ZNet.instance.IsServer()) return true;
			if (__instance.m_customData.ContainsKey(JournalKey)) return false;
			var server = ZNet.instance.GetServerPeer()?.m_rpc;
			if (server == null || !Peers.ContainsKey(server))
			{
				Notice(Loc.T("PrefabAuthority.Build_request_timed_out_Check_the_server"));
				return false;
			}
			if (approved != 0 && SamePreview(__instance)) return true;
			approved = 0;
			if (pending != 0 || __instance.GetPlacementStatus() != Player.PlacementStatus.Valid ||
				!Clicks.TryIssue(out pending)) return false;
			ghost = __instance.m_placementGhost;
			target = point;
			deadline = Time.unscaledTime + 3f;
			var request = NetworkProtocol.CreatePacket();
			request.Write(pending);
			request.Write(point);
			server.Invoke(NetworkProtocol.TorchIntent, request);
			return false;
		}

		// Suppress the local clone. UpdatePlacement still handles the single
		// vanilla payment, including any granted container withdrawals.
		[HarmonyPrefix, HarmonyPatch(typeof(Player), nameof(Player.PlacePiece))]
		private static bool AllInOne_SkipLocalTorch(Piece piece) => !piece || piece != TemporaryTorch.Recipe;

		[HarmonyPostfix, HarmonyPatch(typeof(Player), nameof(Player.TryPlacePiece))]
		private static void AllInOne_PlaceTorch(Player __instance, Piece piece, bool __runOriginal, ref bool __result)
		{
			if (!__result || !piece || piece != TemporaryTorch.Recipe) return;
			__result = false;
			if (!__runOriginal || __instance != Player.m_localPlayer || !PeerSession.Current ||
				!__instance.m_placementGhost || TemporaryTorch.Minutes <= 0) return;
			var preview = __instance.m_placementGhost.transform;
			Clear();
			if (ZNet.instance.IsServer())
			{
				if (!Allowed(ZNet.GetUID(), preview.position, out creator, true)) return;
				position = preview.position;
				duration = TemporaryTorch.Minutes;
			}
			else
			{
				var server = ZNet.instance.GetServerPeer()?.m_rpc;
				if (approved == 0 || !SamePreview(__instance) || server == null || !Peers.ContainsKey(server) ||
					!server.IsConnected()) return;
				ticket = approved;
				approved = 0;
			}
			payer = __instance;
			if (__instance.m_noPlacementCost || ZoneSystem.instance.GetGlobalKey(piece.FreeBuildKey()))
				Finish(false);
			__result = true;
			if (__instance.GetRightItem() is { } tool)
			{
				__instance.FaceLookDirection();
				__instance.m_zanim.SetTrigger(tool.m_shared.m_attack.m_attackAnimation);
			}
			piece.m_placeEffect.Create(preview.position, preview.rotation, null, 1f, -1, __instance.GetZDOID());
		}

		[HarmonyPostfix, HarmonyPatch(typeof(Player), nameof(Player.ConsumeResources))]
		private static void AllInOne_TorchPaid(Player __instance, Piece.Requirement[] requirements, bool __runOriginal)
		{
			if (!payer || payer != __instance || !TemporaryTorch.Recipe ||
				TemporaryTorch.Recipe.m_resources != requirements) return;
			if (__runOriginal || CraftFromContainers.PlacementPaid(requirements)) Finish(true);
		}

		[HarmonyFinalizer, HarmonyPatch(typeof(Player), nameof(Player.UpdatePlacement))]
		private static void AllInOne_EndTorchPlacement() => Clear();

		private static void Finish(bool paid)
		{
			var player = payer;
			payer = null;
			if (ticket == 0)
			{
				Spawn(position, creator, duration);
				return;
			}
			if (paid)
			{
				player.m_customData[JournalKey] = ticket.ToString();
				queryAt = Time.unscaledTime + 3f;
			}
			var server = ZNet.instance.GetServerPeer()?.m_rpc;
			if (server != null && server.IsConnected() && Peers.ContainsKey(server))
				Send(server, TorchAction.Commit, ticket);
		}
	}
}
