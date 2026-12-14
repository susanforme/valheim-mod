using System;
using System.Collections.Generic;
using AllInOne.PortalList;
using QuickStackStore;
using UnityEngine;

namespace AllInOne.MultiUser;

// Direct peer connections authenticate both legs of the exchange. A client cannot
// address another player with a forged permit or fabricate a successful withdrawal.
internal static class ChestAuthority
{
	private enum Message : byte { Request, Apply, Reject, Reply, Query, Probe, Acknowledge, Forget }
	private sealed class Route
	{
		internal ZRpc Requester, Owner;
		internal ZDOID Chest;
		internal int Revision;
		internal float ProbeAt;
	}

	private static readonly Dictionary<ZRpc, int> Connections = new();
	private static readonly Dictionary<string, Route> Pending = new();
	private static readonly Dictionary<string, ZDOID> Undelivered = new();
	private static readonly List<string> Work = new();
	private static float nextPoll;
	private static int serial, lastPermit;

	internal static void Clear()
	{
		Connections.Clear();
		Pending.Clear();
		Undelivered.Clear();
		Work.Clear();
		nextPoll = lastPermit = serial = 0;
	}

	internal static void Tick()
	{
		var net = ZNet.instance;
		if (Time.unscaledTime >= nextPoll)
		{
			nextPoll = Time.unscaledTime + .25f;
			foreach (var peer in net.GetPeers())
			{
				var rpc = peer.m_rpc;
				if (rpc == null || !peer.IsReady() || !net.IsServer() && !peer.m_server || Connections.ContainsKey(rpc)) continue;
				Connections.Add(rpc, 0);
				rpc.Register<ZPackage>(NetworkProtocol.ChestTransfer, Receive);
			}
			foreach (var rpc in new List<ZRpc>(Connections.Keys))
				if (!rpc.IsConnected()) Connections.Remove(rpc);
		}
		if (!net.IsServer() || Pending.Count == 0) return;
		Work.Clear();
		Work.AddRange(Pending.Keys);
		foreach (var token in Work)
		{
			var route = Pending[token];
			var zdo = ZDOMan.instance.GetZDO(route.Chest);
			if (Committed(zdo, token)) Finish(token, true);
			else if (zdo == null || !zdo.IsValid() || route.Revision != zdo.OwnerRevision)
				Finish(token, false);
			else if (Time.unscaledTime >= route.ProbeAt && route.Owner.IsConnected())
			{
				// Ask on the same ordered connection. Never retry the mutation or
				// refund merely because the owner's replicated ZDO is running late.
				route.ProbeAt = Time.unscaledTime + 3f;
				Send(route.Owner, Packet(Message.Probe, route.Chest, token));
			}
		}
	}

	private static bool Committed(ZDO chest, string token) => chest != null && chest.IsValid() &&
		chest.GetString(SaveKeys.ChestReceipts).Contains(token);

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

	internal static bool Submit(ZDO chest, string token, ChestOrder order)
	{
		var packet = Packet(Message.Request, chest.m_uid, token);
		packet.Write(++serial);
		packet.Write((int)chest.OwnerRevision);
		order.Write(packet);
		return ToServer(packet);
	}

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
						if (Committed(zdo, token) && zdo.IsOwner()) Forget(zdo, token);
						break;
					case Message.Reply:
						Deliver(id, token, packet.ReadBool());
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
			var peer = rpc != null ? net.GetPeer(rpc) : null;
			if (rpc != null && (peer == null || !peer.IsReady())) return;
			long sender = rpc == null ? ZNet.GetUID() : peer.m_uid;
			if (!PortalPermissions.PlayerFor(sender, out var user, out var point, out _) ||
				!token.StartsWith(user.ToString("X16"), StringComparison.Ordinal)) return;
			if (message == Message.Acknowledge)
			{
				if (Undelivered.TryGetValue(token, out var delivered) && delivered == id) Undelivered.Remove(token);
				if (!Committed(zdo, token)) return;
				if (zdo.IsOwner()) Forget(zdo, token);
				else Send(net.GetPeer(zdo.GetOwner())?.m_rpc, Packet(Message.Forget, id, token));
				return;
			}
			if (message != Message.Request && message != Message.Query) return;
			if (Pending.TryGetValue(token, out var waiting))
			{
				if (waiting.Chest == id) waiting.Requester = rpc;
				return;
			}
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
			if ((!ChestModule.Enabled && !order.Warehouse) || zdo == null || !zdo.IsValid() || zdo.OwnerRevision != expected ||
				Logistics.LogisticsModule.Reserved(zdo) ||
				!Allowed(zdo, order, user, point))
			{
				Reply(rpc, id, token, false);
				return;
			}
			if (zdo.IsOwner())
			{
				Reply(rpc, id, token, Commit(zdo, token, user, order));
				return;
			}
			var owner = net.GetPeer(zdo.GetOwner())?.m_rpc;
			if (owner == null || !Connections.ContainsKey(owner) || !owner.IsConnected() || owner == rpc && !order.Warehouse)
			{
				Reply(rpc, id, token, false);
				return;
			}
			var approval = Packet(Message.Apply, id, token);
			approval.Write(++serial);
			approval.Write(expected);
			approval.Write(user);
			order.Write(approval);
			Pending.Add(token, new Route
			{
				Requester = rpc, Owner = owner, Chest = id, Revision = expected, ProbeAt = Time.unscaledTime + 3f
			});
			Send(owner, approval);
		}
		catch (Exception e) { AllInOnePlugin.Log.LogWarning(Loc.T("ChestAuthority.Shared_chest_request_failed") + e.Message); }
	}

	private static ChestOrder ReadOrder(ZPackage packet)
	{
		var order = ChestOrder.Read(packet);
		if (packet.GetPos() != packet.Size()) throw new FormatException();
		return order;
	}

	private static bool Allowed(ZDO zdo, ChestOrder order, long player, Vector3 point)
	{
		var prefab = ZNetScene.instance.GetPrefab(zdo.GetPrefab());
		var box = prefab ? prefab.GetComponentInChildren<Container>(true) : null;
		if (!box || zdo.GetBool(SaveKeys.ChestIgnore) || prefab.GetComponent<Player>() ||
			box.m_privacy != Container.PrivacySetting.Public &&
				(box.m_privacy != Container.PrivacySetting.Private || zdo.GetLong(ZDOVars.s_creator) != player)) return false;
		if (order.Warehouse)
		{
			var target = Logistics.LogisticsWorld.FindBox(zdo);
			return Logistics.LogisticsModule.Enabled && target != null && target.AllowsTransfer && target.CanAccess(player) &&
				order.ValidWarehouse() &&
				Logistics.LogisticsModule.Within(point, target.Position, Logistics.LogisticsModule.Range);
		}
		float range = 6f + Mathf.Max(0, box.m_hoverOffset);
		if (order.Nearby)
		{
			if (order.Kind == ActionKind.Put && order.Slot == ChestOrder.Any && order.Offer?.m_shared.m_maxStackSize > 1 &&
				Logistics.GroundStorage.Allows(zdo, order.Offer))
				range = QSSConfig.QuickStackConfig.QuickStackToNearbyRange.Value;
			else if (order.Kind == ActionKind.Take && order.Offer == null && order.PlayerSlot != ChestOrder.Any &&
				order.Expected?.m_shared.m_maxStackSize > 1 && order.Expected.m_customData.Count == 0 &&
				(!QSSConfig.RestockConfig.RestockOnlyAmmoAndConsumables.Value ||
					order.Expected.m_shared.m_itemType is ItemDrop.ItemData.ItemType.Ammo or ItemDrop.ItemData.ItemType.Consumable))
				range = QSSConfig.RestockConfig.RestockFromNearbyRange.Value;
			else return false;
			if (box.GetComponent<Piece>() ? zdo.GetLong(ZDOVars.s_creator) == 0 &&
				!QSSConfig.QuickStackRestockConfig.AllowAreaStackingToPhysicalNonPlayerBuiltContainers.Value :
				box.m_name != "piece_chest_drawer" && !QSSConfig.QuickStackRestockConfig.AllowAreaStackingToNonPhysicalContainers.Value)
				return false;
		}
		var position = zdo.GetPosition() + zdo.GetRotation() * (box.transform.position - prefab.transform.position);
		return range > 0 && Vector3.Distance(point, position) <= range &&
			(!box.m_checkGuardStone || PortalPermissions.CanChange(position, player));
	}

	private static bool Commit(ZDO zdo, string token, long player, ChestOrder order)
	{
		if ((!ChestModule.Enabled && !order.Warehouse) || !zdo.IsValid() || !zdo.IsOwner() ||
			Logistics.LogisticsModule.Reserved(zdo)) return false;
		if (order.Warehouse) return CommitWarehouse(zdo, token, player, order);
		var instance = ZNetScene.instance.FindInstance(zdo.m_uid);
		var box = instance ? instance.GetComponentInChildren<Container>() : null;
		if (!ChestModule.Shareable(box) || box.m_nview.GetZDO() != zdo || box.m_loading || !box.CheckAccess(player) ||
			box.m_checkGuardStone && !WardAccess.Allows(box.transform.position, player)) return false;
		string receipts = zdo.GetString(SaveKeys.ChestReceipts);
		if (receipts.Contains(token)) return true;
		if (receipts.Length >= 48 * 512) return false;
		if (!box.m_inUse) box.Load();
		ChestSizes.Apply(box);
		var inventory = box.GetInventory();
		if (order.Nearby && order.Kind == ActionKind.Put &&
			(!Logistics.GroundStorage.Allows(zdo, order.Offer) || !CanStackNearby(inventory, order.Offer))) return false;
		var copy = ChestOrder.Copy(inventory);
		if (!DrawerRules.Accepts(box, order.Offer) || !order.Apply(copy) || !zdo.IsOwner()) return false;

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

	private static bool CommitWarehouse(ZDO zdo, string token, long player, ChestOrder order)
	{
		string receipts = zdo.GetString(SaveKeys.ChestReceipts);
		if (receipts.Contains(token)) return true;
		var target = Logistics.LogisticsWorld.FindBox(zdo);
		if (!order.ValidWarehouse() || receipts.Length >= 48 * 512 || !Logistics.LogisticsModule.Enabled || target == null ||
			!target.AllowsTransfer || !target.CanAccess(player) ||
			!DrawerRules.Accepts(target.Live, order.Offer)) return false;
		var copy = Logistics.LogisticsWorld.ReadInventory(target, out var capacity, warehouse: true);
		if (copy == null) return false;
		if (order.Kind == ActionKind.Put || order.Kind == ActionKind.Move || order.Offer != null)
		{
			// Temporarily exclude surplus rows from capacity calculations. Old
			// items in those rows still serialize in their original positions.
			var overflow = copy.GetAllItems().FindAll(item => item.m_gridPos.x >= capacity.x || item.m_gridPos.y >= capacity.y);
			foreach (var item in overflow) copy.m_inventory.Remove(item);
			copy.m_width = capacity.x;
			copy.m_height = capacity.y;
			if (!order.Apply(copy)) return false;
			copy.m_inventory.AddRange(overflow);
		}
		else if (!order.Apply(copy)) return false;
		var packet = new ZPackage();
		copy.Save(packet);
		if (!zdo.IsOwner()) return false;
		zdo.Set(ZDOVars.s_items, packet.GetArray());
		zdo.Set(SaveKeys.ChestReceipts, receipts + token);
		Logistics.LogisticsWorld.UpdateLive(target, copy);
		Logistics.LogisticsWorld.NotifyInventory(target);
		ZDOMan.instance.ForceSendZDO(zdo.m_uid);
		return true;
	}

	private static bool CanStackNearby(Inventory inventory, ItemDrop.ItemData offer)
	{
		if (offer == null) return false;
		if (CompatibilitySupport.TryGetRestrictedContainer(inventory.m_name, out var allowed))
			return allowed == offer.m_dropPrefab.name;
		bool trophies = QSSConfig.QuickStackConfig.QuickStackTrophiesIntoSameContainer.Value &&
			offer.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy;
		foreach (var item in inventory.GetAllItems())
			if (item.m_shared.m_name == offer.m_shared.m_name || trophies &&
				item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy) return true;
		return false;
	}

	private static void Forget(ZDO chest, string token)
	{
		chest.Set(SaveKeys.ChestReceipts, chest.GetString(SaveKeys.ChestReceipts).Replace(token, ""));
	}

	private static void Finish(string token, bool success)
	{
		var route = Pending[token];
		Pending.Remove(token);
		Reply(route.Requester, route.Chest, token, success);
	}

	private static void Reply(ZRpc rpc, ZDOID chest, string token, bool success)
	{
		if (success) Undelivered[token] = chest;
		if (rpc == null) { Deliver(chest, token, success); return; }
		var packet = Packet(Message.Reply, chest, token);
		packet.Write(success);
		Send(rpc, packet);
	}

	private static void Deliver(ZDOID chest, string token, bool success)
	{
		if (!Settings.Dedicated && Client.ChestTransfers.Resolve(chest, token, success) && success)
			ToServer(Packet(Message.Acknowledge, chest, token));
	}
}
