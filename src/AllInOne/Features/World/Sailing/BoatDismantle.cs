using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using AllInOne.Logistics;
using AllInOne.PortalList;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Sailing;

[HarmonyPatch]
internal static class BoatDismantle
{
	private enum Op : byte { Request, Permit, Receipt, Result }
	private enum Result : byte { Done, Denied, Crew, Cargo, Both }
	private sealed class Connection { internal int Last; internal float Next; }
	private sealed record Grant(ZRpc Requester, ZRpc Owner, int Request, int Permit, float Until);
	private static readonly Dictionary<ZDOID, Grant> Grants = new();
	private static ConditionalWeakTable<ZRpc, Connection> connections = new();
	private static ConfigEntry<bool> enabled;
	private static int serial, waiting;
	private static float deadline;
	private static Player actor;
	private static ItemDrop.ItemData hammer;
	private static Vector3 point;
	private static float stamina, durability;

	internal static void Initialize() =>
		enabled = Settings.Module("Sailing - Ships", "Boat dismantling", true, Loc.T("sailing.group"),
			Loc.T("sailing.config.dismantle"), Loc.T("sailing.config.dismantle.help"));

	internal static bool Pending(ZDOID id) =>
		Grants.TryGetValue(id, out var grant) && Time.unscaledTime < grant.Until;

	[HarmonyPostfix, HarmonyPatch(typeof(ZNet), nameof(ZNet.OnNewConnection))]
	private static void Connect(ZNetPeer peer)
	{
		if (peer?.m_rpc is not ZRpc rpc || connections.TryGetValue(rpc, out _)) return;
		connections.Add(rpc, new Connection());
		rpc.Register<ZPackage>(NetworkProtocol.BoatDismantle, Receive);
	}

	[HarmonyPrefix, HarmonyPatch(typeof(ZNet), nameof(ZNet.Shutdown))]
	private static void Reset()
	{
		Grants.Clear();
		connections = new();
		waiting = serial = 0;
		actor = null;
		hammer = null;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(ZNet), nameof(ZNet.Update))]
	private static void Expire()
	{
		if (waiting != 0 && Time.unscaledTime >= deadline)
		{
			Notify(Loc.T("sailing.dismantle.timeout"));
			waiting = 0;
			actor = null;
			hammer = null;
		}
		if (Grants.Count == 0) return;
		foreach (var id in Grants.Keys.Where(id => !Pending(id)).ToArray()) Grants.Remove(id);
	}

	// Do not change prefab flags. Disabling the setting immediately restores the
	// original removal path for every loaded boat, including other mods' patches.
	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Player), nameof(Player.RemovePiece))]
	private static bool Remove(Player __instance, ref bool __result)
	{
		if (Settings.Dedicated || !Settings.Ready || enabled?.Value != true ||
			__instance != Player.m_localPlayer || !__instance.InPlaceMode() || !GameCamera.instance) return true;
		var camera = GameCamera.instance.transform;
		if (!Physics.Raycast(camera.position, camera.forward, out var hit, 50f, __instance.m_removeRayMask)) return true;
		var piece = hit.collider.GetComponentInParent<Piece>();
		if (!piece || !piece.TryGetComponent<Ship>(out var ship)) return true;
		__result = false;
		if (waiting != 0) return false;
		var player = __instance;
		var tool = player.GetRightItem();
		if (!ZNet.instance || !player.IsOwner() || player.IsDead() || player.IsTeleporting() ||
			!tool?.m_shared?.m_buildPieces || !tool.m_shared.m_buildPieces.m_canRemovePieces ||
			!(Vector3.Distance(hit.point, player.m_eye.position) < player.m_maxPlaceDistance) ||
			!ship.m_nview || !ship.m_nview.IsValid() || !piece.IsPlacedByPlayer() ||
			!PrivateArea.CheckAccess(piece.transform.position) || Location.IsInsideNoBuildLocation(piece.transform.position))
			return Deny();
		var check = Inspect(ship);
		if (check != Result.Done) return Deny(check);
		if (!player.CheckCanRemovePiece(piece)) return false;
		var record = ship.m_nview.GetZDO();
		var net = ZNet.instance;
		var rpc = net.IsServer() ? null : net.GetServerPeer()?.m_rpc;
		if (!net.IsServer() && (rpc == null || !rpc.IsConnected() || !connections.TryGetValue(rpc, out _)))
			return Deny();
		waiting = ++serial;
		actor = player;
		hammer = tool;
		// The player can change tools while the server checks the request.
		stamina = player.GetBuildStamina();
		durability = player.GetPlaceDurability(tool) * Game.m_durabilityRate;
		point = hit.point;
		deadline = Time.unscaledTime + 6f;
		var local = Quaternion.Inverse(ship.transform.rotation) * (hit.point - ship.transform.position);
		if (net.IsServer()) Approve(null, waiting, record.m_uid, (int)record.OwnerRevision, local);
		else
		{
			var packet = Packet(Op.Request, waiting);
			packet.Write(record.m_uid);
			packet.Write((int)record.OwnerRevision);
			packet.Write(local);
			rpc.Invoke(NetworkProtocol.BoatDismantle, packet);
		}
		return false;
	}

	// The owner executes the native destruction only after a server permit.
	[HarmonyPrefix, HarmonyPatch(typeof(WearNTear), nameof(WearNTear.RPC_Remove))]
	private static bool Guard(WearNTear __instance) =>
		enabled?.Value != true || !__instance.GetComponent<Ship>();

	private static ZPackage Packet(Op op, int sequence)
	{
		var packet = NetworkProtocol.CreatePacket();
		packet.Write((byte)op);
		packet.Write(sequence);
		return packet;
	}

	private static void Receive(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (!net || !ZNetScene.instance || ZDOMan.instance == null || rpc == null ||
			!connections.TryGetValue(rpc, out var state) || packet == null || packet.Size() > 96 ||
			!NetworkProtocol.TryReadHeader(packet)) return;
		try
		{
			var op = (Op)packet.ReadByte();
			int sequence = packet.ReadInt();
			if (sequence <= 0) return;
			if (!net.IsServer())
			{
				if (rpc != net.GetServerPeer()?.m_rpc) return;
				if (op == Op.Result && packet.Size() == 10) Finish(sequence, (Result)packet.ReadByte());
				if (op != Op.Permit || sequence <= state.Last) return;
				var id = packet.ReadZDOID();
				int revision = packet.ReadInt();
				long user = packet.ReadLong();
				var position = packet.ReadVector3();
				var offset = packet.ReadVector3();
				long expires = packet.ReadLong();
				if (packet.GetPos() != packet.Size()) return;
				state.Last = sequence;
				var result = expires >= net.GetTime().Ticks ? Commit(id, revision, user, position, offset) : Result.Denied;
				var receipt = Packet(Op.Receipt, sequence);
				receipt.Write(id);
				receipt.Write((byte)result);
				rpc.Invoke(NetworkProtocol.BoatDismantle, receipt);
				return;
			}
			var peer = net.GetPeer(rpc);
			if (peer == null || peer.m_rpc != rpc || !peer.IsReady()) return;
			if (op == Op.Request && sequence > state.Last)
			{
				var id = packet.ReadZDOID();
				int revision = packet.ReadInt();
				var offset = packet.ReadVector3();
				if (packet.GetPos() != packet.Size()) return;
				state.Last = sequence;
				if (Time.unscaledTime < state.Next) { Reply(rpc, sequence, Result.Denied); return; }
				state.Next = Time.unscaledTime + .25f;
				Approve(rpc, sequence, id, revision, offset);
			}
			else if (op == Op.Receipt)
			{
				var id = packet.ReadZDOID();
				var result = (Result)packet.ReadByte();
				if (packet.GetPos() != packet.Size() || !Grants.TryGetValue(id, out var grant) ||
					grant.Owner != rpc || grant.Permit != sequence) return;
				if (result == Result.Done) Grants[id] = grant with { Permit = 0 };
				else Grants.Remove(id);
				Reply(grant.Requester, grant.Request, result);
			}
		}
		catch (Exception error) { AllInOnePlugin.Log.LogDebug(error.Message); }
	}

	private static void Approve(ZRpc requester, int sequence, ZDOID id, int revision, Vector3 offset)
	{
		var net = ZNet.instance;
		var peer = requester == null ? null : net.GetPeer(requester);
		if (requester != null && (peer == null || peer.m_rpc != requester || !peer.IsReady())) return;
		long sender = peer?.m_uid ?? ZNet.GetUID();
		var record = ZDOMan.instance.GetZDO(id);
		if (!Settings.Ready || enabled?.Value != true || !ObjectDB.instance ||
			!PortalPermissions.PlayerFor(sender, out var user, out var position, out _) ||
			!Available(record, revision) || Pending(id))
		{
			Reply(requester, sequence, Result.Denied);
			return;
		}
		var prefab = ZNetScene.instance.GetPrefab(record.GetPrefab());
		var character = peer == null ? null : ZDOMan.instance.GetZDO(peer.m_characterID);
		var table = peer == null ? Player.m_localPlayer.GetRightItem()?.m_shared.m_buildPieces :
			ObjectDB.instance.GetItemPrefab(character.GetInt(ZDOVars.s_rightItem))?.GetComponent<ItemDrop>()?.m_itemData?.m_shared.m_buildPieces;
		if (!table || !table.m_canRemovePieces || !prefab || !table.m_pieces.Contains(prefab) ||
			!prefab.TryGetComponent<Ship>(out var vessel) || !prefab.TryGetComponent<Piece>(out var piece) ||
			!InReach(vessel, record, position, offset) || !PortalPermissions.CanChange(record, user) ||
			Location.IsInsideNoBuildLocation(record.GetPosition()) || !HasStation(piece, position))
		{
			Reply(requester, sequence, Result.Denied);
			return;
		}
		foreach (var info in net.GetPlayerList())
		{
			if (info.m_characterID.IsNone()) continue;
			var passenger = ZDOMan.instance.GetZDO(info.m_characterID);
			if (passenger != null && passenger.GetConnectionZDOID(ZDOExtraData.ConnectionType.SyncTransform) == id)
			{
				Reply(requester, sequence, Result.Crew);
				return;
			}
		}
		if (record.IsOwner())
		{
			Reply(requester, sequence, Commit(id, revision, user, position, offset));
			return;
		}
		var owner = net.GetPeer(record.GetOwner())?.m_rpc;
		if (owner == null || !owner.IsConnected() || !connections.TryGetValue(owner, out _))
		{
			Reply(requester, sequence, Result.Denied);
			return;
		}
		var grant = new Grant(requester, owner, sequence, ++serial, Time.unscaledTime + 5f);
		Grants[id] = grant;
		var permit = Packet(Op.Permit, grant.Permit);
		permit.Write(id);
		permit.Write(revision);
		permit.Write(user);
		permit.Write(position);
		permit.Write(offset);
		permit.Write(net.GetTime().AddSeconds(3).Ticks);
		owner.Invoke(NetworkProtocol.BoatDismantle, permit);
	}

	private static bool Available(ZDO record, int revision)
	{
		if (record == null || !record.IsValid() || record.OwnerRevision != revision ||
			record.GetLong(ZDOVars.s_creator) == 0 || record.GetFloat(ZDOVars.s_health, 1f) <= 0 ||
			record.GetLong(ZDOVars.s_user) != 0 || record.GetInt(ZDOVars.s_inUse) != 0 ||
			!string.IsNullOrEmpty(record.GetString(SaveKeys.ChestReceipts)) ||
			LogisticsModule.Reserved(record) || Vehicles.VehicleAuthority.IsReserved(record.m_uid) ||
			LongshipUpgrades.ShipAuthority.IsReserved(record.m_uid) || SailingAuthority.IsAnchorPending(record.m_uid))
			return false;
		// Dedicated servers may only have the ship's serialized inventory.
		var data = record.GetByteArray(ZDOVars.s_items);
		if (data == null || data.Length == 0) return true;
		if (data.Length != 6 && data.Length != 8) return false;
		var package = new ZPackage(data);
		var version = (Version.Item)package.ReadInt();
		return version >= Version.Item.Smaller ? data.Length == 6 && package.ReadUShort() == 0 :
			data.Length == 8 && package.ReadInt() == 0;
	}

	private static bool InReach(Ship ship, ZDO record, Vector3 position, Vector3 offset)
	{
		// A longship's bow may be several metres away from the root. Validate
		// the claimed hit against the prefab hull as well as the player position.
		if (!((record.GetPosition() + record.GetRotation() * offset - position).sqrMagnitude <= 49f)) return false;
		var hull = ship.m_floatCollider;
		if (!hull) return offset.sqrMagnitude <= 16f;
		var hit = hull.transform.InverseTransformPoint(ship.transform.position + ship.transform.rotation * offset);
		var bounds = new Bounds(hull.center, hull.size);
		bounds.Expand(new Vector3(5f, 12f, 7f));
		return bounds.Contains(hit);
	}

	private static bool HasStation(Piece piece, Vector3 position)
	{
		var bench = piece.m_craftingStation;
		if (!bench || ZoneSystem.instance.GetGlobalKey(GlobalKeys.NoWorkbench)) return true;
		if (CraftingStation.HaveBuildStationInRange(bench.m_name, position)) return true;
		float range = AllInOnePlugin.StationRangeEnabled.Value ? AllInOnePlugin.StationBuildRange.Value : bench.m_rangeBuild;
		float max = range + bench.m_extraRangePerLevel * 10f;
		var nearby = LogisticsWorld.Nearby(position, max + 10f);
		foreach (var record in nearby)
		{
			if (record.GetFloat(ZDOVars.s_health, 1f) <= 0) continue;
			var prefab = ZNetScene.instance.GetPrefab(record.GetPrefab());
			if (!prefab || !prefab.TryGetComponent<CraftingStation>(out var station) || station.m_name != bench.m_name) continue;
			var delta = record.GetPosition() - position;
			delta.y = 0;
			if (delta.sqrMagnitude < range * range) return true;
			if (delta.sqrMagnitude >= max * max) continue;
			var names = new HashSet<string>();
			float actual = range;
			foreach (var extension in nearby)
			{
				var go = ZNetScene.instance.GetPrefab(extension.GetPrefab());
				if (!go || !go.TryGetComponent<StationExtension>(out var part) || !part.m_craftingStation ||
					part.m_craftingStation.m_name != bench.m_name || extension.GetFloat(ZDOVars.s_health, 1f) <= 0 ||
					Vector3.Distance(extension.GetPosition(), record.GetPosition()) >= part.m_maxStationDistance) continue;
				if (go.TryGetComponent<Piece>(out var upgrade) && (names.Add(upgrade.m_name) || part.m_stack))
					actual += bench.m_extraRangePerLevel;
			}
			if (delta.sqrMagnitude < actual * actual) return true;
		}
		return false;
	}

	private static Result Inspect(Ship ship)
	{
		bool crew = ship.HasPlayerOnboard() || ship.HaveControllingPlayer();
		foreach (var player in Player.GetAllPlayers())
		{
			if (crew) break;
			if (!player || player.IsDead() || (player.transform.position - ship.transform.position).sqrMagnitude > 900f) continue;
			crew = player.GetStandingOnShip() == ship || player.GetControlledShip() == ship ||
				player.m_attachPoint && player.m_attachPoint.GetComponentInParent<Ship>() == ship ||
				Physics.RaycastAll(player.transform.position + Vector3.up, Vector3.down, 4f, -1, QueryTriggerInteraction.Ignore)
					.Any(hit => hit.collider && hit.collider.GetComponentInParent<Ship>() == ship);
		}
		bool cargo = false;
		foreach (var box in ship.GetComponentsInChildren<Container>(true))
		{
			if (box.GetInventory() == null || box.m_loading || box.IsInUse()) return Result.Denied;
			if (box.GetInventory().NrOfItems() != 0) cargo = true;
		}
		if (cargo) return crew ? Result.Both : Result.Cargo;
		return crew ? Result.Crew : Result.Done;
	}

	private static Result Commit(ZDOID id, int revision, long user, Vector3 position, Vector3 offset)
	{
		var record = ZDOMan.instance.GetZDO(id);
		var obj = ZNetScene.instance.FindInstance(id);
		if (!Settings.Ready || enabled?.Value != true || !Available(record, revision) || !record.IsOwner() ||
			!obj || !obj.TryGetComponent<Ship>(out var ship) || !ship.m_nview || !ship.m_nview.IsValid() ||
			ship.m_nview.GetZDO() != record || !obj.TryGetComponent<WearNTear>(out var wear) ||
			!obj.TryGetComponent<Piece>(out var piece) || !piece.IsPlacedByPlayer() ||
			!InReach(ship, record, position, offset) || !PortalPermissions.CanChange(record, user) ||
			Location.IsInsideNoBuildLocation(obj.transform.position)) return Result.Denied;
		var result = Inspect(ship);
		if (result != Result.Done) return result;
		if (!piece.CanBeRemoved() || !record.IsOwner()) return Result.Denied;
		piece.GetComponent<IRemoved>()?.OnRemoved();
		// WearNTear.RPC_Remove calls this exact path, including Piece.DropResources,
		// ship upgrade destruction callbacks, save-state invalidation and effects.
		wear.Destroy(null, false);
		return Result.Done;
	}

	private static void Reply(ZRpc rpc, int sequence, Result result)
	{
		if (rpc == null) { Finish(sequence, result); return; }
		if (!rpc.IsConnected()) return;
		var packet = Packet(Op.Result, sequence);
		packet.Write((byte)result);
		rpc.Invoke(NetworkProtocol.BoatDismantle, packet);
	}

	private static void Finish(int sequence, Result result)
	{
		if (sequence != waiting || waiting == 0) return;
		waiting = 0;
		var player = actor;
		var tool = hammer;
		actor = null;
		hammer = null;
		if (!player || player != Player.m_localPlayer || player.IsDead()) return;
		if (result != Result.Done) { Deny(result); return; }
		// RemovePiece returned false while waiting. Charge the original hammer once,
		// and only after the legitimate owner confirms the boat was removed.
		player.m_lastToolUseTime = Time.time;
		player.AddNoise(50f);
		player.UseStamina(stamina);
		if (tool.m_shared.m_useDurability) tool.m_durability -= durability;
		var skill = tool.m_shared.m_buildPieces.m_skill;
		if (skill != Skills.SkillType.None && player.m_buildRemoveDebt < 20)
		{
			player.m_buildRemoveDebt++;
			if (skill == Skills.SkillType.Crafting) Game.instance.IncrementPlayerStat(PlayerStatType.BuildPiecesRemoved);
		}
		if (player.GetRightItem() == tool)
		{
			player.FaceLookDirection();
			player.m_zanim.SetTrigger(tool.m_shared.m_attack.m_attackAnimation);
			tool.m_shared.m_destroyEffect.Create(point, Quaternion.identity, null, 1f, -1, player.GetZDOID());
		}
	}

	private static bool Deny(Result reason = Result.Denied)
	{
		Notify(reason switch
		{
			Result.Crew => Loc.T("sailing.dismantle.crew"),
			Result.Cargo => Loc.T("sailing.dismantle.cargo"),
			Result.Both => Loc.T("sailing.dismantle.both"),
			_ => Loc.T("sailing.dismantle.denied")
		});
		return false;
	}

	private static void Notify(string message)
	{
		if (!Settings.Dedicated && Player.m_localPlayer)
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, message);
	}
}
