using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using AllInOne.Storage;
using AllInOne.Logistics;
using UnityEngine;
using Item = ItemDrop.ItemData;
using static AllInOne.MultiUser.ChestOrder;

namespace AllInOne.MultiUser.Client;

internal static class ChestTransfers
{
	private sealed class Transfer
	{
		internal ZDOID Id;
		internal Inventory Bag, Chest;
		internal ChestOrder Order;
		internal float QueryAt;
		internal WarehouseBatch Batch;
		internal Action<Item> OnDelivered;
		internal string RestoreKept;
	}

	// A single click may offer several stacks to the same chest. Project
	// each once, including unsettled offers, instead of replaying the entire
	// ticket history for each successive stack.
	internal sealed class WarehouseBatch
	{
		private readonly Dictionary<Inventory, Inventory> projected = new();
		private readonly HashSet<Vector2i> moved = new();
		private NetworkProtocol.ChestFailure? failure;
		internal Action Restocked;

		internal Inventory Project(Inventory chest)
		{
			if (!projected.TryGetValue(chest, out var copy)) projected.Add(chest, copy = Copy(chest));
			return copy;
		}

		internal void Confirm(Vector2i slot, bool success, NetworkProtocol.ChestFailure reason)
		{
			if (success) moved.Add(slot);
			else failure ??= reason;
		}

		internal void Finish()
		{
			projected.Clear();
			if (Busy) Logistics.NearbyStorageWindow.Notify(Loc.T("logistics.window.pending"));
			else if (failure.HasValue) Logistics.NearbyStorageWindow.Notify(moved.Count > 0
				? Loc.T("logistics.window.partialTransfer", moved.Count) : FailureText(failure.Value));
			else if (Restocked != null) Restocked();
			else StorageTransfers.ReportQuickStackResult(owner, moved.Count);
		}
	}

	private static readonly Dictionary<string, Transfer> Pending = new();
	private const float RetrySeconds = 4f;
	private static readonly ReceiptQueue Settled = new(RetrySeconds);
	private static Player owner;
	private static string prefix, settledPrefix;
	private static float noticeAt, queryAt, reserveUntil;
	internal static bool Busy => Pending.Count > 0;
	internal static bool ReservingSlot => Busy && Time.unscaledTime < reserveUntil;

	internal static void Clear()
	{
		Pending.Clear();
		Settled.Clear();
		owner = null;
		prefix = settledPrefix = null;
		reserveUntil = queryAt = noticeAt = 0;
	}

	private static void Notice(string text)
	{
		if (!owner || Time.unscaledTime < noticeAt) return;
		Logistics.NearbyStorageWindow.Notify(text);
		noticeAt = Time.unscaledTime + 1;
	}

	internal static void Tick()
	{
		var local = Player.m_localPlayer;
		if (!local || local.IsDead()) return;
		if (owner != local)
		{
			long player = local.GetPlayerID();
			if (player == 0) return;
			Clear();
			owner = local;
			string world = ZNet.instance.GetWorldUID() + ".";
			prefix = SaveKeys.ChestPending + world;
			settledPrefix = SaveKeys.ChestSettled + world;
			foreach (var entry in local.m_customData)
			{
				bool delivered = entry.Key.StartsWith(settledPrefix, StringComparison.Ordinal);
				if (!delivered && !entry.Key.StartsWith(prefix, StringComparison.Ordinal)) continue;
				try
				{
					var packet = new ZPackage(entry.Value);
					if (!NetworkProtocol.TryReadHeader(packet)) throw new FormatException();
					var id = packet.ReadZDOID();
					string token = entry.Key.Substring(delivered ? settledPrefix.Length : prefix.Length);
					if (id.IsNone() || !ChestResult.ValidTicket(token, player)) throw new FormatException();
					if (delivered)
					{
						if (packet.GetPos() != packet.Size()) throw new FormatException();
						// Wait until enumeration ends before a local confirmation can edit custom data.
						Settled.Add(id, token, null, Time.unscaledTime - RetrySeconds);
						continue;
					}
					var order = ChestOrder.Read(packet);
					if (packet.GetPos() != packet.Size()) throw new FormatException();
					Pending.Add(token, new Transfer
					{
						Id = id, Bag = local.GetInventory(), Order = order
					});
				}
				catch (Exception error)
				{
					AllInOnePlugin.Log.LogWarning("Cannot read pending chest transfers " + error.Message);
					Notice(Loc.T("ChestTransfers.Cannot_read_chest_transfers_Check_item_mods"));
				}
			}
		}
		Settled.Tick(Time.unscaledTime, RetryAcknowledgement);
		if (!Busy || Time.unscaledTime < queryAt) return;
		queryAt = Time.unscaledTime + .5f;
		// Querying only reads a receipt. Reconnection never resubmits an operation.
		foreach (var pair in Pending.ToArray())
		{
			if (Time.unscaledTime < pair.Value.QueryAt) continue;
			pair.Value.QueryAt = Time.unscaledTime + 4;
			Notice(Loc.T("ChestTransfers.Checking_chest_transfers_with_the_server"));
			ChestAuthority.Query(pair.Value.Id, pair.Key);
		}
	}

	internal static Inventory PlayerBag(Item item)
	{
		var player = Player.m_localPlayer;
		var bag = player ? player.GetInventory() : null;
		if (bag == null || item == null) return null;
		if (bag.GetType().Name == "ExtendedInventory" &&
			AccessTools.Field(bag.GetType(), "_inventories")?.GetValue(bag) is IEnumerable<Inventory> bags)
			return bags.FirstOrDefault(part => part.ContainsItem(item));
		return bag.ContainsItem(item) ? bag : null;
	}

	internal static Inventory Preview(Inventory inventory)
	{
		if (!Busy || inventory == null) return null;
		Inventory preview = null;
		foreach (var pending in Pending.Values)
		{
			// Keep the real cells visible until the one receipt for this chest arrives.
			// Replaying a large drag on every grid repaint would clone both inventories.
			if (pending.Order.Parts != null) continue;
			if (pending.Chest == inventory)
			{
				preview ??= Copy(inventory);
				pending.Order.Apply(preview);
			}
			else if (pending.Bag == inventory && pending.Order.Kind is ActionKind.Put or ActionKind.Take &&
				pending.Order.ReturnItem is Item incoming)
			{
				preview ??= Copy(inventory);
				Insert(preview, incoming, pending.Order.PlayerSlot);
			}
		}
		return preview;
	}

	internal static bool Start(Container box, Inventory bag, ActionKind kind, Item item, int amount, Vector2i to,
		bool swap = false, bool warehouse = false, WarehouseBatch batch = null, Action<Item> onDelivered = null)
	{
		return Start(StockBox.Open(box), bag, kind, item, amount, to, swap, warehouse, batch, onDelivered);
	}

	internal static bool Start(StockBox box, Inventory bag, ActionKind kind, Item item, int amount, Vector2i to,
		bool swap = false, bool warehouse = false, WarehouseBatch batch = null, Action<Item> onDelivered = null)
	{
		if (!box || (warehouse ? !LogisticsModule.Enabled || box.Direct :
			!box.Direct || !ChestModule.Enabled || !ChestModule.Shareable(box.Live) ||
			box.Live.m_nview.IsOwner() || !box.Live.m_nview.HasOwner()) ||
			item == null || item.m_shared.m_questItem || amount <= 0 || amount > item.m_stack || Pending.Count >= 256) return false;
		var local = Player.m_localPlayer;
		if (!local || !StorageTransfers.CanAccess(box, local)) return false;
		if (owner != local) Tick();
		if (owner != local || !owner) return false;
		var chest = box.GetInventory();
		var id = box.Id;
		if (kind != ActionKind.Put && !chest.ContainsItem(item)) return false;
		if (kind == ActionKind.Eat && (Pending.Values.Any(t => t.Order.Kind == ActionKind.Eat) ||
			!local.CanConsumeItem(item, true))) return false;
		if (kind == ActionKind.Put && (!DrawerRules.Accepts(box.Live, item) || bag == null || !bag.ContainsItem(item))) return false;
		var slot = kind == ActionKind.Put ? to : item.m_gridPos;
		if (Pending.Values.Any(t => t.Id == id && (t.Order.Parts != null || slot != Any &&
			(t.Order.Slot == slot || t.Order.Kind == ActionKind.Move && t.Order.Destination == slot)))) return false;
		var order = new ChestOrder
		{
			Kind = kind, Amount = amount, Slot = slot, Destination = to,
			PlayerSlot = kind == ActionKind.Put ? item.m_gridPos : to,
			Expected = At(chest, slot)?.Clone(),
			Nearby = batch != null || !warehouse && StorageTransfers.VisitingNearby, Warehouse = warehouse
		};
		var deposit = kind == ActionKind.Put ? batch : null;
		Item outgoing = null;
		if (kind is ActionKind.Put or ActionKind.Take or ActionKind.Move)
		{
			var target = kind == ActionKind.Take ? bag : chest;
			var projected = deposit?.Project(target) ?? Preview(target) ?? target;
			var other = At(projected, to);
			if (other != null && !Stackable(item, other))
			{
				if (!swap || amount != item.m_stack || !Equal(other, At(target, to))) return false;
				if (kind == ActionKind.Take) outgoing = At(bag, to);
			}
			else order.Amount = Math.Min(amount, Capacity(projected, item, to));
			if (order.Amount <= 0) return false;
			if (kind == ActionKind.Put) outgoing = item;
			if (kind == ActionKind.Move) order.Other = other?.Clone();
		}
		if (outgoing != null)
		{
			if (outgoing.m_shared.m_questItem || !bag.ContainsItem(outgoing)) return false;
			order.Offer = Portion(outgoing, kind == ActionKind.Put ? order.Amount : outgoing.m_stack);
		}
		if (warehouse && order.Offer != null && Logistics.LogisticsModule.ProtectedSlot(local, bag, order.PlayerSlot, outgoing)) return false;
		if (!order.Apply(deposit?.Project(chest) ?? Copy(chest))) return false;
		return Submit(local, box, chest, bag, order, outgoing, batch, onDelivered) && (warehouse || order.Amount == amount);
	}

	internal static bool StartSelection(StockBox box, Inventory bag, ChestOrder[] parts, bool warehouse)
	{
		var local = Player.m_localPlayer;
		if (parts.Length == 0 || !local || owner != local || !box || !warehouse && (!ChestModule.Shareable(box.Live) || !box.Live.m_nview.HasOwner()) ||
			!StorageTransfers.CanAccess(box, local) || !Logistics.LogisticsModule.StorageType(box.Prefab) ||
			(warehouse ? !Logistics.LogisticsModule.Enabled || !Logistics.LogisticsModule.Access(box, local) :
				InventoryGui.instance.m_currentContainer != box.Live || !ChestModule.Enabled && !box.Live.IsOwner())) return false;
		var order = new ChestOrder { Kind = parts[0].Kind, Warehouse = warehouse, Parts = parts };
		var chest = box.GetInventory();
		if (!order.ValidSelection() || !order.Accepts(box.Live) || !order.Apply(Copy(chest))) return false;
		return Submit(local, box, chest, bag, order, null, null);
	}

	private static bool Submit(Player local, StockBox box, Inventory chest, Inventory bag, ChestOrder order, Item outgoing,
		WarehouseBatch batch, Action<Item> onDelivered = null)
	{
		string token = local.GetPlayerID().ToString("X16") + Guid.NewGuid().ToString("N");
		var save = NetworkProtocol.CreatePacket();
		save.Write(box.Id);
		try { order.Write(save); }
		catch (System.IO.InvalidDataException)
		{
			Notice(Loc.T("ChestTransfers.Unrecognized_item_Transfer_canceled"));
			return false;
		}
		if (save.Size() > 59000) { Notice(Loc.T("ChestTransfers.Item_data_too_large_to_transfer")); return false; }
		string kept = KeptItems.Protects(bag, outgoing) ? outgoing.m_shared.m_name : null;
		if (outgoing != null)
		{
			local.RemoveEquipAction(outgoing);
			local.UnequipItem(outgoing, false);
			if (!bag.RemoveItem(outgoing, order.Offer.m_stack)) return false;
		}
		if (order.Parts != null && order.Kind == ActionKind.Put)
		{
			// Validate *all* debits before touching the first slot. No callbacks
			// between removals, and no refund is needed for an invalid plan.
			var debits = new Item[order.Parts.Length];
			for (int i = 0; i < debits.Length; i++)
			{
				var part = order.Parts[i];
				var item = debits[i] = At(bag, part.PlayerSlot);
				if (item == null || item.m_stack < part.Amount || item.m_shared.m_questItem ||
					KeptItems.Protects(bag, item) || Logistics.LogisticsModule.ProtectedSlot(local, bag, part.PlayerSlot, item) ||
					!Equal(Portion(item, part.Amount), part.Offer)) return false;
			}
			for (int i = 0; i < debits.Length; i++)
			{
				var item = debits[i];
				local.RemoveEquipAction(item);
				if (item.m_stack == order.Parts[i].Amount) bag.m_inventory.Remove(item);
				else item.m_stack -= order.Parts[i].Amount;
			}
		}
		// Persist escrow alongside the player's inventory. Replies consume a ticket
		// exactly once, even if the UI closes, the player dies or the owner changes.
		local.m_customData.Add(prefix + token, save.GetBase64());
		Pending.Add(token, new Transfer
		{
			Id = box.Id, Bag = bag, Chest = chest, Order = order, Batch = batch, OnDelivered = onDelivered,
			RestoreKept = kept != null && !KeptItems.Contains(kept) ? kept : null,
			QueryAt = Time.unscaledTime + 4
		});
		if (bag != null) reserveUntil = Time.unscaledTime + 4;
		if (order.Parts != null && order.Kind == ActionKind.Put) bag.Changed();
		if (ChestAuthority.Submit(box.Id, box.OwnerRevision, token, order)) return true;
		Resolve(box.Id, token, false, NetworkProtocol.ChestFailure.Connection);
		return false;
	}

	// Material reservations share the existing per-world recovery journal.
	// Until the game actually consumes a granted stack, a reconnect can
	// recover its remainder by querying the receipt, never repeating the debit.
	internal static bool Journal(Player player, ZDOID id, string token, ChestOrder order)
	{
		if (owner != player) Tick();
		if (owner != player || !player || prefix == null) return false;
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(id);
		order.Write(packet);
		player.m_customData[prefix + token] = packet.GetBase64();
		return true;
	}

	internal static void Settle(Player player, ZDOID id, string token, ChestOrder order, bool? granted)
	{
		if (!player || player != owner || prefix == null || !player.m_customData.ContainsKey(prefix + token)) return;
		if (!granted.HasValue || granted.Value && order.Amount > 0 && player.IsDead())
		{
			Pending[token] = new Transfer { Id = id, Bag = player.GetInventory(), Order = order };
			return;
		}
		player.m_customData.Remove(prefix + token);
		if (!granted.Value) return;
		if (order.Amount > 0) Deliver(new Transfer { Bag = player.GetInventory(), Order = order }, order, true);
		Acknowledge(id, token);
	}

	// Persist only an ID after delivery. On reconnect this marker may clear a
	// receipt, never recreate an order or give the player another item.
	private static void Acknowledge(ZDOID id, string token)
	{
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(id);
		owner.m_customData[settledPrefix + token] = packet.GetBase64();
		Settled.Add(id, token, null, Time.unscaledTime);
		ChestAuthority.Acknowledge(id, token);
	}

	private static void RetryAcknowledgement(ZDOID id, string token, ZRpc _) => ChestAuthority.Acknowledge(id, token);

	internal static void Confirmed(ZDOID id, string token)
	{
		if (owner && Settled.Complete(id, token)) owner.m_customData.Remove(settledPrefix + token);
	}

	private static string FailureText(NetworkProtocol.ChestFailure reason) => reason switch
	{
		NetworkProtocol.ChestFailure.Access => Loc.T("logistics.window.denied"),
		NetworkProtocol.ChestFailure.Busy => Loc.T("logistics.window.busy"),
		NetworkProtocol.ChestFailure.Range => Loc.T("logistics.window.rangeChanged"),
		NetworkProtocol.ChestFailure.Connection => Loc.T("ChestTransfers.Chest_connection_not_ready_Try_again_shortly"),
		_ => Loc.T("ChestTransfers.Contents_or_permissions_changed_Action_canceled")
	};

	internal static void Resolve(ZDOID id, string token, bool success,
		NetworkProtocol.ChestFailure reason = NetworkProtocol.ChestFailure.Changed)
	{
		if (!owner || owner != Player.m_localPlayer || owner.IsDead() ||
			!Pending.TryGetValue(token, out var pending) || pending.Id != id) return;
		Pending.Remove(token);
		owner.m_customData.Remove(prefix + token);
		var order = pending.Order;
		if (order.Parts != null)
		{
			using var batch = InventoryFeatures.PlayerInventoryOperations.Batch(pending.Bag);
			foreach (var part in order.Parts) Deliver(pending, part, success);
		}
		else Deliver(pending, order, success);
		if (success) Acknowledge(id, token);
		if (!success && pending.RestoreKept != null) KeptItems.Restore(pending.Bag, pending.RestoreKept);
		pending.Batch?.Confirm(order.PlayerSlot, success, reason);
		if (!Busy && !StorageTransfers.WaitingForOwner) pending.Batch?.Finish();
		if (!success && pending.Batch == null) Notice(FailureText(reason));
		if (!Busy && InventoryGui.instance && !StorageTransfers.WaitingForOwner) InventoryGui.instance.UpdateCraftingPanel();
	}

	private static void Deliver(Transfer pending, ChestOrder order, bool success)
	{
		var item = success ? order.ReturnItem : order.Offer;
		if (item != null)
		{
			Inventory Buffer()
			{
				var buffer = new Inventory("AllInOne", null, 1, 1);
				buffer.m_inventory.Add(item);
				return buffer;
			}
			if (success && order.Kind == ActionKind.Drop && owner.DropItem(Buffer(), item, item.m_stack)) return;
			if (success && order.Kind == ActionKind.Eat && owner.ConsumeItem(Buffer(), item, true)) return;
			var target = pending.Bag ?? owner.GetInventory();
			var slot = order.PlayerSlot;
			bool placed = slot != Any && Capacity(target, item, slot) >= item.m_stack &&
				target.AddItem(item, item.m_stack, slot.x, slot.y);
			if (placed && success && order.Kind == ActionKind.Take && pending.Order.Parts == null)
				pending.OnDelivered?.Invoke(At(target, slot));
			if (!placed && item.m_stack > 0 && !target.AddItem(item))
			{
				// The bag can fill while awaiting confirmation. Drop only the remainder.
				owner.DropItem(Buffer(), item, item.m_stack);
			}
		}
	}
}
