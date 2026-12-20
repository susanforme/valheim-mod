using System;
using System.Collections.Generic;
using AllInOne.Logistics;
using AllInOne.MultiUser;
using AllInOne.MultiUser.Client;
using UnityEngine;
using Item = ItemDrop.ItemData;

namespace AllInOne;

internal static partial class CraftFromContainers
{
	private sealed class Withdrawal
	{
		internal ZDOID Id;
		internal StockBox Snapshot;
		internal int Owner, Quality;
		internal string Token;
		internal ChestOrder Order;
		internal Item Item => Order.Expected;
	}

	// A grant can arrive before its inventory delta. Only the boxes used by
	// that grant need to change before another grid batch can quote them.
	private static readonly List<StockBox> plantDebits = new();
	private static float nextPlantRequest;

	private static void RecordPlantDebit(MaterialCredit credit)
	{
		plantDebits.Clear();
		foreach (var row in credit.Rows)
			if (row.Snapshot != null) plantDebits.Add(row.Snapshot);
		nextPlantRequest = Time.unscaledTime + RequestInterval;
	}

	private static bool PlantStockPending()
	{
		if (Time.unscaledTime < nextPlantRequest) return true;
		for (int i = plantDebits.Count - 1; i >= 0; i--)
		{
			if (BaseStock.Current(plantDebits[i])) return true;
			plantDebits.RemoveAt(i);
		}
		return false;
	}

	// Keep the exact slot receipts until vanilla has actually spent the
	// ingredients. A canceled placement or reconnect gets the unused portion.
	private sealed class MaterialCredit(Player actor)
	{
		internal readonly Inventory Items = new("AllInOne", null, MaxDebits, 1);
		internal readonly List<Withdrawal> Rows = new();
		internal bool Granted => accepted == true && !closed;
		private bool? accepted;
		private bool closed;

		internal bool Add(StockBox box, string name, int quality, int amount)
		{
			if (!box || !box.Materials || amount <= 0) return false;
			foreach (var item in box.Items.GetAllItems())
			{
				if (item.m_shared.m_name != name || item.m_equipped || item.m_shared.m_questItem ||
					item.m_worldLevel < Game.m_worldLevel || quality > 0 && quality != item.m_quality) continue;
				int take = Math.Min(amount, item.m_stack);
				if (!AddStack(box, item, quality, take)) return false;
				amount -= take;
				if (amount == 0) return true;
			}
			return false;
		}

		internal bool AddStack(StockBox box, Item item, int quality, int amount)
		{
			if (Rows.Count >= MaxDebits || item.m_equipped || item.m_shared.m_questItem) return false;
			Rows.Add(new Withdrawal
			{
				Id = box.Id, Snapshot = box, Owner = box.OwnerRevision, Quality = quality,
				Token = actor.GetPlayerID().ToString("X16") + Guid.NewGuid().ToString("N"),
				Order = new ChestOrder { Kind = ActionKind.Take, Amount = amount, Expected = item.Clone(),
					Slot = item.m_gridPos, PlayerSlot = ChestOrder.Any, Destination = ChestOrder.Any }
			});
			return true;
		}

		internal bool Write(ZPackage packet)
		{
			if (Rows.Count == 0 || ChestTransfers.Busy) return false;
			packet.Write(Rows.Count);
			foreach (var row in Rows)
			{
				packet.Write(row.Id);
				packet.Write(row.Owner);
				packet.Write(row.Quality);
				packet.Write(row.Token);
				packet.Write(row.Order.Amount);
				ChestOrder.WriteItem(packet, row.Item);
				if (packet.Size() > MaxPacket) return false;
			}
			foreach (var row in Rows)
				if (!ChestTransfers.Journal(actor, row.Id, row.Token, row.Order)) return false;
			return true;
		}

		internal void Reply(bool success)
		{
			if (closed || accepted.HasValue) return;
			accepted = success;
			if (!success) return;
			foreach (var row in Rows)
			{
				var item = row.Order.ReturnItem;
				item.m_gridPos = new Vector2i(Items.m_inventory.Count, 0);
				Items.m_inventory.Add(item);
			}
		}

		internal void Spend(string name, int quality, int amount)
		{
			for (int i = 0; i < Rows.Count && amount > 0; ++i)
			{
				var row = Rows[i];
				if (row.Item.m_shared.m_name != name || quality > 0 && row.Item.m_quality != quality) continue;
				int debit = Math.Min(amount, row.Order.Amount);
				if (debit == 0) continue;
				amount -= debit;
				row.Order.Amount -= debit;
				Items.m_inventory[i].m_stack -= debit;
				if (row.Order.Amount > 0) ChestTransfers.Journal(actor, row.Id, row.Token, row.Order);
				else ChestTransfers.Settle(actor, row.Id, row.Token, row.Order, true);
			}
		}

		internal void Close()
		{
			if (closed) return;
			closed = true;
			foreach (var row in Rows)
				if (row.Order.Amount > 0) ChestTransfers.Settle(actor, row.Id, row.Token, row.Order, accepted);
		}
	}
}
