using System;
using System.Collections.Generic;
using AllInOne.Storage;
using UnityEngine;
using Failure = AllInOne.NetworkProtocol.ChestFailure;

namespace AllInOne.MultiUser;

// Direct peer connections authenticate both legs of the exchange. A client cannot
// address another player with a forged permit or fabricate a successful withdrawal.
internal static partial class ChestAuthority
{
	private enum Message : byte { Request, Apply, Reject, Reply, Query, Probe, Acknowledge, Forget }
	private sealed class Route
	{
		internal ZRpc Requester, Owner;
		internal ZDOID Chest;
		internal int Revision;
		internal float ProbeAt;
	}

	private static readonly PeerChannel<int> Connections = new(NetworkProtocol.ChestTransfer, Receive);
	private static readonly Dictionary<string, Route> Pending = new();
	private static readonly Dictionary<string, ZDOID> Undelivered = new();
	private static readonly List<string> Work = new();
	private static int serial, lastPermit;
	private static float nextDiagnostic;

	// A permit sent to an owner may already be changing cargo even before its
	// receipt is replicated. A vehicle must not move or change owner in that gap.
	internal static bool InFlight(ZDOID id)
	{
		foreach (var entry in Pending)
			if (entry.Value.Chest == id) return true;
		return false;
	}

	internal static void Clear()
	{
		Connections.Clear();
		Pending.Clear();
		Undelivered.Clear();
		Cleanup.Clear();
		Work.Clear();
		lastPermit = serial = 0;
		nextDiagnostic = 0;
	}

	internal static void Tick()
	{
		var net = ZNet.instance;
		Connections.Activate();
		if (!net.IsServer()) return;
		Cleanup.Tick(Time.unscaledTime, Retire);
		if (Pending.Count == 0) return;
		Work.Clear();
		Work.AddRange(Pending.Keys);
		foreach (var token in Work)
		{
			var route = Pending[token];
			var zdo = ZDOMan.instance.GetZDO(route.Chest);
			if (PendingResult(zdo, token, route.Revision, route.Owner) is bool result)
				Finish(token, result);
			else if (Time.unscaledTime >= route.ProbeAt && route.Owner.IsConnected())
			{
				// Ask on the same ordered connection. Never retry the mutation or
				// refund merely because the owner's replicated ZDO is running late.
				route.ProbeAt = Time.unscaledTime + 3f;
				Send(route.Owner, Packet(Message.Probe, route.Chest, token));
			}
		}
	}

	private static ZPackage Packet(Message kind, ZDOID id, string token)
	{
		var packet = NetworkProtocol.CreatePacket();
		packet.Write((byte)kind);
		packet.Write(id);
		packet.Write(token);
		return packet;
	}

	private static void Send(ZRpc rpc, ZPackage packet)
	{
		if (rpc != null && rpc.IsConnected()) rpc.Invoke(NetworkProtocol.ChestTransfer, packet);
	}

	private static bool ToServer(ZPackage packet)
	{
		if (packet.Size() > 60000) return false;
		var net = ZNet.instance;
		if (net.IsServer())
		{
			packet.SetPos(0);
			Receive(null, packet);
			return true;
		}
		var rpc = net.GetServerPeer()?.m_rpc;
		if (rpc == null || !rpc.IsConnected() || !Connections.ContainsKey(rpc)) return false;
		Send(rpc, packet);
		return true;
	}

	internal static bool Submit(ZDOID id, int revision, string token, ChestOrder order)
	{
		var packet = Packet(Message.Request, id, token);
		packet.Write(++serial);
		packet.Write(revision);
		order.Write(packet);
		return ToServer(packet);
	}

	internal static void Acknowledge(ZDOID id, string token) => ToServer(Packet(Message.Acknowledge, id, token));

	internal static void Query(ZDOID id, string token) => ToServer(Packet(Message.Query, id, token));

	private static void Receive(ZRpc rpc, ZPackage packet)
	{
		var net = ZNet.instance;
		if (!net || !ZNetScene.instance || ZDOMan.instance == null || packet == null ||
			packet.Size() > 65536 || rpc != null && !Connections.ContainsKey(rpc)) return;
		try
		{
			if (!NetworkProtocol.TryReadHeader(packet)) return;
			var message = (Message)packet.ReadByte();
			var id = packet.ReadZDOID();
			string token = packet.ReadString();
			if (id.IsNone() || token.Length != 48 || !Guid.TryParseExact(token.Substring(16), "N", out _)) return;
			var zdo = ZDOMan.instance.GetZDO(id);
			if (!net.IsServer())
			{
				if (rpc == null || rpc != net.GetServerPeer()?.m_rpc) return;
				switch (message)
				{
					case Message.Apply:
						int permit = packet.ReadInt();
						if (permit <= lastPermit) return;
						lastPermit = permit;
						int revision = packet.ReadInt();
						long player = packet.ReadLong();
						if (Committed(zdo, token)) break;
						if (zdo == null || zdo.OwnerRevision != revision ||
							!Commit(zdo, token, player, ReadOrder(packet)))
							Send(rpc, Packet(Message.Reject, id, token));
						break;
					case Message.Probe:
						if (!Committed(zdo, token)) Send(rpc, Packet(Message.Reject, id, token));
						else if (zdo.IsOwner()) ZDOMan.instance.ForceSendZDO(id);
						break;
					case Message.Forget:
						if (Committed(zdo, token) && zdo.IsOwner())
						{
							Forget(zdo, token);
							ZDOMan.instance.ForceSendZDO(id);
						}
						break;
					case Message.Acknowledge:
						Client.ChestTransfers.Confirmed(id, token);
						break;
					case Message.Reply:
						var result = ChestResult.Read(packet);
						Deliver(id, token, result.Success, result.Failure);
						break;
				}
				return;
			}
			if (message == Message.Reject)
			{
				if (rpc != null && Pending.TryGetValue(token, out var route) && route.Owner == rpc && route.Chest == id)
					Finish(token, Committed(zdo, token));
				return;
			}
			var peer = PeerSession.GetClient(rpc);
			if (rpc != null && peer == null) return;
			long sender = rpc == null ? ZNet.GetUID() : peer.m_uid;
			if (!WorldAccess.PlayerFor(sender, out var user, out var point) ||
				!token.StartsWith(user.ToString("X16"), StringComparison.Ordinal)) return;
			if (message == Message.Acknowledge)
			{
				if (Pending.ContainsKey(token)) return;
				if (Undelivered.TryGetValue(token, out var delivered) && delivered == id) Undelivered.Remove(token);
				BeginCleanup(id, token, rpc, Time.unscaledTime);
				return;
			}
			if (message != Message.Request && message != Message.Query) return;
			if (Pending.TryGetValue(token, out var waiting))
			{
				if (waiting.Chest == id) waiting.Requester = rpc;
				return;
			}
			// A reconnect can ask about a prepared craft before its ownership
			// handoff finishes. A missing receipt is not yet a rejection.
			if (message == Message.Query && Logistics.LogisticsModule.Reserved(zdo)) return;
			bool completed = Committed(zdo, token) || Undelivered.TryGetValue(token, out var committed) && committed == id;
			if (message == Message.Query || completed)
			{
				Reply(rpc, id, token, completed);
				return;
			}
			int sequence = packet.ReadInt();
			if (rpc != null)
			{
				if (sequence <= Connections[rpc]) return;
				Connections[rpc] = sequence;
			}
			int expected = packet.ReadInt();
			var order = ReadOrder(packet);
			// Even an exclusive chest routes a multi-drag through the server.
			// With sharing off, only its actual owner may submit it.
			if (ChestRequests.Blocked(zdo) || !MatchesOwner(rpc, zdo, expected, user, order))
			{
				Reply(rpc, id, token, false, Failure.Busy);
				return;
			}
			var failure = Failure.Changed;
			if (!ChestModule.Enabled && !order.Warehouse && (order.Parts == null || zdo.GetOwner() != sender) ||
				!Allowed(zdo, order, user, point, out failure))
			{
				Reply(rpc, id, token, false, failure);
				return;
			}
			// Only take over after checking the requester, access and base range.
			if (order.Warehouse && !InFlight(id) && (!zdo.HasOwner() || ChestRequests.OwnerGone(zdo)))
				zdo.SetOwner(ZNet.GetUID());
			if (zdo.IsOwner())
			{
				Reply(rpc, id, token, Commit(zdo, token, user, order));
				return;
			}
			var owner = net.GetPeer(zdo.GetOwner())?.m_rpc;
			if (owner == null || !Connections.ContainsKey(owner) || !owner.IsConnected() || owner == rpc && !order.Warehouse && order.Parts == null)
			{
				Reply(rpc, id, token, false, Failure.Connection);
				return;
			}
			ResourceTurn.Manual(zdo);
			var approval = Packet(Message.Apply, id, token);
			approval.Write(++serial);
			int revisionNow = zdo.OwnerRevision;
			approval.Write(revisionNow);
			approval.Write(user);
			order.Write(approval);
			Pending.Add(token, new Route
			{
				Requester = rpc, Owner = owner, Chest = id, Revision = revisionNow, ProbeAt = Time.unscaledTime + 3f
			});
			Send(owner, approval);
		}
		catch (Exception e) { AllInOnePlugin.Log.LogWarning("Shared chest request failed " + e.Message); }
	}

	private static bool MatchesOwner(ZRpc rpc, ZDO chest, int expected, long user, ChestOrder order)
	{
		if (chest.OwnerRevision == expected) return true;
		if (!order.Warehouse) return false;
		if (Logistics.BaseStock.ServerClaimed(rpc, chest, expected)) return true;
		return order.Kind == ActionKind.Take && order.Offer == null &&
			Logistics.BaseStock.WithdrawalOwner(rpc, chest, expected, user);
	}

	private static ChestOrder ReadOrder(ZPackage packet)
	{
		var order = ChestOrder.Read(packet);
		if (packet.GetPos() != packet.Size()) throw new FormatException();
		return order;
	}

	// One deposit can submit dozens of requests. Record the first rejection
	// at the server/owner without logging player names, tokens or item data.
	private static bool Reject(ZDO zdo, ChestOrder order, string stage)
	{
		if (order.Warehouse && Time.unscaledTime >= nextDiagnostic)
		{
			nextDiagnostic = Time.unscaledTime + 1f;
			AllInOnePlugin.Log.LogWarning(string.Format("Nearby storage transfer rejected. Action {0}, container {1}, check {2}.", order.Kind, zdo.m_uid, stage));
		}
		return false;
	}

	private static bool Allowed(ZDO zdo, ChestOrder order, long player, Vector3 point, out Failure failure)
	{
		failure = Failure.Changed;
		var prefab = ZNetScene.instance.GetPrefab(zdo.GetPrefab());
		var box = prefab ? prefab.GetComponentInChildren<Container>(true) : null;
		if (!box || zdo.GetBool(SaveKeys.ChestIgnore) || prefab.GetComponent<Player>()) return Reject(zdo, order, "prefab");
		if (!ContainerAccess.Allows(box, zdo, player)) { failure = Failure.Access; return false; }
		if (order.Parts != null && (!order.ValidSelection() || !Logistics.LogisticsModule.StorageType(box)))
			return Reject(zdo, order, "selection");
		if (!order.AllowsOffers(box.m_name)) return Reject(zdo, order, "container.rules");
		if (order.Warehouse)
		{
			var target = Logistics.LogisticsWorld.FindBox(zdo);
			if (!Logistics.LogisticsModule.Enabled || !order.ValidWarehouse()) return Reject(zdo, order, "request");
			if (target == null) return Reject(zdo, order, "storage");
			if (!target.AllowsTransfer) { failure = Failure.Busy; return false; }
			if (!target.CanAccess(player)) { failure = Failure.Access; return false; }
			if (!BaseDetection.At(point).Contains(target.Position)) { failure = Failure.Range; return false; }
			return !order.Nearby || WarehouseAreaAllowed(target, order) || Reject(zdo, order, "area");
		}
		float range = 6f + Mathf.Max(0, box.m_hoverOffset);
		if (order.Nearby)
		{
			if (order.Kind == ActionKind.Put && order.Slot == ChestOrder.Any && order.Offer?.m_shared.m_maxStackSize > 1 &&
				Logistics.GroundStorage.Allows(zdo, order.Offer))
				range = StorageSettings.QuickStackConfig.QuickStackToNearbyRange.Value;
			else if (order.Kind == ActionKind.Take && order.Offer == null && order.PlayerSlot != ChestOrder.Any &&
				order.Expected?.m_shared.m_maxStackSize > 1 && order.Expected.m_customData.Count == 0 &&
				(!StorageSettings.RestockConfig.RestockOnlyAmmoAndConsumables.Value ||
					order.Expected.m_shared.m_itemType is ItemDrop.ItemData.ItemType.Ammo or ItemDrop.ItemData.ItemType.Consumable))
				range = StorageSettings.RestockConfig.RestockFromNearbyRange.Value;
			else return false;
			if (box.GetComponent<Piece>() ? zdo.GetLong(ZDOVars.s_creator) == 0 &&
				!StorageSettings.QuickStackRestockConfig.AllowAreaStackingToPhysicalNonPlayerBuiltContainers.Value :
				box.m_name != "piece_chest_drawer" && !StorageSettings.QuickStackRestockConfig.AllowAreaStackingToNonPhysicalContainers.Value)
				return false;
		}
		var position = zdo.GetPosition() + zdo.GetRotation() * (box.transform.position - prefab.transform.position);
		return range > 0 && Vector3.Distance(point, position) <= range &&
			(!box.m_checkGuardStone || WorldAccess.CanChange(position, player));
	}

	private static bool Commit(ZDO zdo, string token, long player, ChestOrder order)
	{
		if ((!ChestModule.Enabled && !order.Warehouse && order.Parts == null) || ChestRequests.Blocked(zdo) || !zdo.IsOwner())
			return Reject(zdo, order, "owner");
		if (order.Warehouse) return CommitWarehouse(zdo, token, player, order);
		var instance = ZNetScene.instance.FindInstance(zdo.m_uid);
		var box = instance ? instance.GetComponentInChildren<Container>() : null;
		if (!ChestModule.Shareable(box) || box.m_nview.GetZDO() != zdo || box.m_loading || !ContainerAccess.AllowsLive(box, player) ||
			box.m_checkGuardStone && !WardAccess.Allows(box.transform.position, player)) return false;
		string receipts = zdo.GetString(SaveKeys.ChestReceipts);
		if (receipts.Contains(token)) return true;
		if (receipts.Length >= 48 * 512) return false;
		if (!box.m_inUse) box.Load();
		ChestSizes.Apply(box);
		var inventory = box.GetInventory();
		if (order.Nearby && order.Kind == ActionKind.Put &&
			(!Logistics.GroundStorage.Allows(zdo, order.Offer) || !new StorageTransfers.StackTargets(inventory).Matches(order.Offer))) return false;
		var copy = ChestOrder.Copy(inventory);
		if (!order.Accepts(box) || !order.Apply(copy) || !zdo.IsOwner()) return false;
		ResourceTurn.Manual(zdo);

		// Publish the result and receipt in the same Unity turn. The server waits for
		// the replicated receipt, so a stale owner cannot issue a withdrawal grant.
		var data = new ZPackage();
		copy.Save(data);
		zdo.Set(ZDOVars.s_items, data.GetArray());
		zdo.Set(SaveKeys.ChestReceipts, receipts + token);
		box.m_lastRevision = zdo.DataRevision;
		inventory.m_inventory.Clear();
		inventory.m_inventory.AddRange(copy.m_inventory);
		inventory.Changed();
		if (!Settings.Dedicated) Client.ChestPatches.RefreshDrag(inventory);
		ZDOMan.instance.ForceSendZDO(zdo.m_uid);
		return true;
	}

	internal static bool AreaBox(Logistics.LogisticsWorld.Box box) =>
		box.Prefab.GetComponent<Piece>() ? box.Record.GetLong(ZDOVars.s_creator) != 0 ||
			StorageSettings.QuickStackRestockConfig.AllowAreaStackingToPhysicalNonPlayerBuiltContainers.Value :
			box.Prefab.m_name == "piece_chest_drawer" ||
			StorageSettings.QuickStackRestockConfig.AllowAreaStackingToNonPhysicalContainers.Value;

	private static bool WarehouseAreaAllowed(Logistics.LogisticsWorld.Box box, ChestOrder order)
	{
		if (!CompatibilitySupport.AllowAreaStackingRestocking() || !AreaBox(box)) return false;
		if (order.Kind == ActionKind.Take)
			return StorageSettings.RestockConfig.RestockFromNearbyRange.Value > 0 &&
				order.Expected?.m_shared.m_maxStackSize > 1 && order.Expected.m_customData.Count == 0 &&
				(!StorageSettings.RestockConfig.RestockOnlyAmmoAndConsumables.Value ||
					order.Expected.m_shared.m_itemType is ItemDrop.ItemData.ItemType.Ammo or ItemDrop.ItemData.ItemType.Consumable);
		return StorageSettings.QuickStackConfig.QuickStackToNearbyRange.Value > 0 &&
			WarehouseDeposit.CanBulkStore(order.Offer) &&
			Logistics.GroundStorage.Allows(box.Record, order.Offer) &&
			(!CompatibilitySupport.TryGetRestrictedContainer(box.Prefab.m_name, out var restricted) ||
				restricted == order.Offer.m_dropPrefab.name);
	}

	private static bool CommitWarehouse(ZDO zdo, string token, long player, ChestOrder order)
	{
		string receipts = zdo.GetString(SaveKeys.ChestReceipts);
		if (receipts.Contains(token)) return true;
		var target = Logistics.LogisticsWorld.FindBox(zdo);
		if (!order.ValidWarehouse() || receipts.Length >= 48 * 512 || !Logistics.LogisticsModule.Enabled || target == null)
			return Reject(zdo, order, "owner.request");
		if (!target.AllowsTransfer || !target.CanAccess(player)) return Reject(zdo, order, "owner.access");
		if (order.Nearby && !WarehouseAreaAllowed(target, order) || !order.Accepts(target.Live))
			return Reject(zdo, order, "owner.rules");
		var copy = Logistics.LogisticsWorld.ReadInventory(target, out var capacity, warehouse: true);
		if (copy == null) return Reject(zdo, order, "owner.inventory");
		if (order.Kind == ActionKind.Put || order.Kind == ActionKind.Move || order.Offer != null)
		{
			// Temporarily exclude surplus rows from capacity calculations. Old
			// items in those rows still serialize in their original positions.
			var overflow = copy.GetAllItems().FindAll(item => item.m_gridPos.x >= capacity.x || item.m_gridPos.y >= capacity.y);
			foreach (var item in overflow) copy.m_inventory.Remove(item);
			copy.m_width = capacity.x;
			copy.m_height = capacity.y;
			if (!order.Apply(copy)) return Reject(zdo, order, "owner.insert");
			copy.m_inventory.AddRange(overflow);
		}
		else if (!order.Apply(copy)) return Reject(zdo, order, "owner.withdraw");
		var packet = new ZPackage();
		copy.Save(packet);
		if (!zdo.IsOwner()) return Reject(zdo, order, "owner.changed");
		ResourceTurn.Manual(zdo);
		zdo.Set(ZDOVars.s_items, packet.GetArray());
		zdo.Set(SaveKeys.ChestReceipts, receipts + token);
		Logistics.LogisticsWorld.UpdateLive(target, copy);
		Logistics.LogisticsWorld.NotifyInventory(target);
		ZDOMan.instance.ForceSendZDO(zdo.m_uid);
		return true;
	}

	private static void Forget(ZDO chest, string token)
	{
		var instance = ZNetScene.instance.FindInstance(chest.m_uid);
		var live = instance ? instance.GetComponentInChildren<Container>(true) : null;
		ChestResult.Forget(chest, live, token);
	}

	private static void Finish(string token, bool success)
	{
		var route = Pending[token];
		Pending.Remove(token);
		Reply(route.Requester, route.Chest, token, success);
	}

	private static void Reply(ZRpc rpc, ZDOID chest, string token, bool success, Failure reason = Failure.Changed)
	{
		if (success) Undelivered[token] = chest;
		if (rpc == null) { Deliver(chest, token, success, reason); return; }
		var packet = Packet(Message.Reply, chest, token);
		ChestResult.Write(packet, success, reason);
		Send(rpc, packet);
	}

	private static void Deliver(ZDOID chest, string token, bool success, Failure reason)
	{
		if (!Settings.Dedicated) Client.ChestTransfers.Resolve(chest, token, success, reason);
	}
}
