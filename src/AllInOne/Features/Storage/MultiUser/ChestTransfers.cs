using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using QuickStackStore;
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
	}

	private static readonly Dictionary<string, Transfer> Pending = new();
	private static Player owner;
	private static string prefix;
	private static float noticeAt, queryAt, reserveUntil;
	internal static bool Busy => Pending.Count > 0;
	internal static bool ReservingSlot => Busy && Time.unscaledTime < reserveUntil;

	internal static void Clear()
	{
		Pending.Clear();
		owner = null;
		prefix = null;
		reserveUntil = queryAt = noticeAt = 0;
	}

	private static void Notice(string text)
	{
		if (!owner || Time.unscaledTime < noticeAt) return;
		owner.Message(MessageHud.MessageType.Center, text);
		noticeAt = Time.unscaledTime + 1;
	}

	internal static void Tick()
	{
		var local = Player.m_localPlayer;
		if (!local || local.IsDead()) return;
		if (owner != local)
		{
			Clear();
			owner = local;
			prefix = SaveKeys.ChestPending + ZNet.instance.GetWorldUID() + ".";
			foreach (var entry in local.m_customData)
			{
				if (!entry.Key.StartsWith(prefix, StringComparison.Ordinal)) continue;
				try
				{
					var packet = new ZPackage(entry.Value);
					if (!NetworkProtocol.TryReadHeader(packet)) throw new FormatException();
					Pending.Add(entry.Key.Substring(prefix.Length), new Transfer
					{
						Id = packet.ReadZDOID(), Bag = local.GetInventory(), Order = ChestOrder.Read(packet)
					});
				}
				catch (Exception error)
				{
					AllInOnePlugin.Log.LogWarning(Loc.T("ChestTransfers.Cannot_read_pending_chest_transfers") + error.Message);
					Notice(Loc.T("ChestTransfers.Cannot_read_chest_transfers_Check_item_mods"));
				}
			}
		}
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
		bool swap = false, bool warehouse = false)
	{
		if ((!warehouse && !ChestModule.Enabled || warehouse && !Logistics.LogisticsModule.Enabled) ||
			!ChestModule.Shareable(box) || !warehouse && box.m_nview.IsOwner() || !box.m_nview.HasOwner() ||
			item == null || item.m_shared.m_questItem || amount <= 0 || amount > item.m_stack || Pending.Count >= 256) return false;
		var local = Player.m_localPlayer;
		if (!local || !AreaStackRestockHelper.CanAccess(box, local)) return false;
		if (owner != local) Tick();
		if (owner != local || !owner) return false;
		var chest = box.GetInventory();
		var zdo = box.m_nview.GetZDO();
		if (kind != ActionKind.Put && !chest.ContainsItem(item)) return false;
		if (kind == ActionKind.Eat && (Pending.Values.Any(t => t.Order.Kind == ActionKind.Eat) ||
			!local.CanConsumeItem(item, true))) return false;
		if (kind == ActionKind.Put && (!DrawerRules.Accepts(box, item) || bag == null || !bag.ContainsItem(item))) return false;
		var slot = kind == ActionKind.Put ? to : item.m_gridPos;
		if (Pending.Values.Any(t => t.Id == zdo.m_uid && slot != Any &&
			(t.Order.Slot == slot || t.Order.Kind == ActionKind.Move && t.Order.Destination == slot))) return false;
		var order = new ChestOrder
		{
			Kind = kind, Amount = amount, Slot = slot, Destination = to,
			PlayerSlot = kind == ActionKind.Put ? item.m_gridPos : to,
			Expected = At(chest, slot)?.Clone(),
			Nearby = !warehouse && AreaStackRestockHelper.VisitingNearby, Warehouse = warehouse
		};
		Item outgoing = null;
		if (kind is ActionKind.Put or ActionKind.Take or ActionKind.Move)
		{
			var target = kind == ActionKind.Take ? bag : chest;
			var projected = Preview(target) ?? target;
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
		if (!order.Apply(Copy(chest))) return false;
		string token = local.GetPlayerID().ToString("X16") + Guid.NewGuid().ToString("N");
		var save = NetworkProtocol.CreatePacket();
		save.Write(zdo.m_uid);
		try { order.Write(save); }
		catch (System.IO.InvalidDataException)
		{
			Notice(Loc.T("ChestTransfers.Unrecognized_item_Transfer_canceled"));
			return false;
		}
		if (save.Size() > 59000) { Notice(Loc.T("ChestTransfers.Item_data_too_large_to_transfer")); return false; }
		if (outgoing != null)
		{
			local.RemoveEquipAction(outgoing);
			local.UnequipItem(outgoing, false);
			if (!bag.RemoveItem(outgoing, order.Offer.m_stack)) return false;
		}
		// Persist escrow alongside the player's inventory. Replies consume a ticket
		// exactly once, even if the UI closes, the player dies or the owner changes.
		local.m_customData.Add(prefix + token, save.GetBase64());
		Pending.Add(token, new Transfer
		{
			Id = zdo.m_uid, Bag = bag, Chest = chest, Order = order, QueryAt = Time.unscaledTime + 4
		});
		if (bag != null) reserveUntil = Time.unscaledTime + 4;
		if (ChestAuthority.Submit(zdo, token, order)) return warehouse || order.Amount == amount;
		Resolve(zdo.m_uid, token, false);
		Notice(Loc.T("ChestTransfers.Chest_connection_not_ready_Try_again_shortly"));
		return false;
	}

	internal static bool Resolve(ZDOID id, string token, bool success)
	{
		if (!owner || owner != Player.m_localPlayer || owner.IsDead() ||
			!Pending.TryGetValue(token, out var pending) || pending.Id != id) return false;
		Pending.Remove(token);
		owner.m_customData.Remove(prefix + token);
		var order = pending.Order;
		var item = success ? order.ReturnItem : order.Offer;
		if (item != null)
		{
			var buffer = new Inventory("AllInOne", null, 1, 1);
			buffer.m_inventory.Add(item);
			if (success && order.Kind == ActionKind.Drop && owner.DropItem(buffer, item, item.m_stack)) return true;
			if (success && order.Kind == ActionKind.Eat && owner.ConsumeItem(buffer, item, true)) return true;
			var target = pending.Bag ?? owner.GetInventory();
			var slot = order.PlayerSlot;
			bool placed = slot != Any && Capacity(target, item, slot) >= item.m_stack &&
				target.AddItem(item, item.m_stack, slot.x, slot.y);
			if (!placed && item.m_stack > 0 && !target.AddItem(item))
			{
				// The bag can fill while awaiting confirmation. Drop only the remainder.
				owner.DropItem(buffer, item, item.m_stack);
			}
		}
		if (!success) Notice(Loc.T("ChestTransfers.Contents_or_permissions_changed_Action_canceled"));
		if (InventoryGui.instance) InventoryGui.instance.UpdateCraftingPanel();
		return true;
	}
}
