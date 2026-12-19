using System;
using System.Collections;
using System.Collections.Generic;
using AllInOne.InventoryFeatures.Recipes;
using UnityEngine;
using StockKey = (ZDOID Box, int Revision, string Name, int Quality);

namespace AllInOne;

internal static partial class CraftFromContainers
{
	private const int PlantLevel = -1, MaxPlants = 32;
	private static PlantOrder planting;
	internal static bool PlantingBusy => planting != null && planting.Current;

	private sealed class PlantOrder(Player player, Piece piece, ZRpc rpc)
	{
		internal readonly Player Actor = player;
		internal readonly Piece Piece = piece;
		internal readonly ZRpc Server = rpc;
		internal readonly ZNet World = session;
		internal readonly float Until = Time.unscaledTime + 6f;
		internal PlantBudget<StockKey> Budget;
		internal readonly List<(StockKey Key, int Amount)> Charges = new();
		internal readonly List<Container> Boxes = new();
		internal bool Current => planting == this && World && World == session && World == ZNet.instance &&
			!World.HaveStopped && Settings.Remote && Enabled && Server.IsConnected() && Channel.ContainsKey(Server) &&
			World.GetServerPeer()?.m_rpc == Server && Actor && Actor == Player.m_localPlayer && Actor.IsOwner() &&
			!Actor.IsDead() && !Actor.IsTeleporting() && Piece && Time.unscaledTime < Until;
	}

	internal static void CancelPlanting(Player player, Piece piece)
	{
		if (planting != null && planting.Actor == player && planting.Piece == piece) planting = null;
	}

	// No inventory or CraftingContext is held over a coroutine yield. Only the
	// server-approved quantities and object revisions survive into placement.
	internal static IEnumerator AuthorizePlanting(Player player, Piece piece, int count)
	{
		CancelPlanting(player, piece);
		if (!Settings.Remote || !UsesContainers(player) || !piece || count <= 0 || PlantingBusy) yield break;
		var rpc = session ? session.GetServerPeer()?.m_rpc : null;
		if (rpc == null) yield break;
		var order = planting = new PlantOrder(player, piece, rpc);
		while (order.Current && AllowByKey())
		{
			bool retry = RequestPlants(order, Math.Min(count, MaxPlants));
			if (!retry) break;
			float next = Time.unscaledTime + .15f;
			while (order.Current && Time.unscaledTime < next) yield return null;
		}
		while (order.Current && order.Budget != null && order.Budget.Waiting(Time.unscaledTime)) yield return null;
	}

	private static bool RequestPlants(PlantOrder order, int count)
	{
		using var context = CraftingContext.Enter();
		var costs = new MaterialCosts();
		foreach (var req in order.Piece.m_resources)
			if (req?.m_resItem && !req.m_upgraderResource)
				costs.Add(req.m_resItem.m_itemData.m_shared.m_name, req.GetAmount(0), 1);
		if (costs.Invalid || costs.Items.Count == 0) return false;
		bool needsBox = false;
		foreach (var cost in costs.Items)
			if (order.Actor.GetInventory().CountItems(cost.Key) < (long)cost.Value.Amount * count) needsBox = true;
		if (!needsBox) return false;
		var sources = Sources(order.Actor, true, MaterialUse.Plant);
		foreach (var cost in costs.Items)
		{
			long total = 0;
			foreach (var source in sources) total += source.Count(cost.Key, -1);
			count = (int)Math.Min(count, Math.Min(int.MaxValue, total) / cost.Value.Amount);
		}
		if (count <= 0) return false;
		var plan = new MaterialPlan<Source>();
		foreach (var cost in costs.Items) plan.Require(cost.Key, count * cost.Value.Amount, 1);
		if (!plan.Prepare(sources, -1)) return plan.AwaitingHandoff;
		int rows = 0;
		foreach (var debit in plan.Debits)
			if (debit.Source.Box) ++rows;
		if (rows == 0 || rows > MaxDebits) return false;
		int serial = ++nextSerial;
		order.Budget = new PlantBudget<StockKey>(serial, count, order.Until);
		foreach (var debit in plan.Debits)
		{
			if (!debit.Source.Box) continue;
			var record = debit.Source.Box.m_nview.GetZDO();
			if (!order.Budget.Add((record.m_uid, (int)record.OwnerRevision, debit.Name, debit.Quality), debit.Amount))
			{
				order.Budget = null;
				return false;
			}
			if (!order.Boxes.Contains(debit.Source.Box)) order.Boxes.Add(debit.Source.Box);
		}
		var request = Intent(plan, serial, Utils.GetPrefabName(order.Piece.gameObject).GetStableHashCode(), PlantLevel, count, rows);
		order.Server.Invoke(NetworkProtocol.CraftIntent, request);
		return false;
	}

	private static bool SpendPlants(PlantOrder order, Player player, Piece piece, MaterialPlan<Source> plan)
	{
		if (order?.Budget == null || order.Actor != player || order.Piece != piece || !order.Current ||
			!UsesContainers(player)) return false;
		// Search once per batch. Restock and ownership must still be verified per
		// cell, even if a different container has moved closer since the request.
		var sources = new List<Source>(order.Boxes.Count + 1) { new(player, player.GetInventory(), null) };
		foreach (var box in order.Boxes)
		{
			if (!Usable(box, new MaterialSearch(player.transform.position, MaterialUse.Plant), player.GetPlayerID()) || !box.IsOwner()) return false;
			sources.Add(new Source(player, box.GetInventory(), box, MaterialUse.Plant));
		}
		if (!plan.Prepare(sources, -1)) return false;
		order.Charges.Clear();
		foreach (var debit in plan.Debits)
		{
			if (!debit.Source.Box) continue;
			var record = debit.Source.Box.m_nview.GetZDO();
			order.Charges.Add(((record.m_uid, (int)record.OwnerRevision, debit.Name, debit.Quality), debit.Amount));
		}
		return order.Current && order.Budget.Use(order.Charges, Time.unscaledTime) && plan.Commit();
	}
}
