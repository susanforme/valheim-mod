using System;
using System.Collections;
using System.Collections.Generic;
using AllInOne.InventoryFeatures.Recipes;
using AllInOne.Logistics;
using UnityEngine;

namespace AllInOne;

internal static partial class CraftFromContainers
{
	private static bool waitingForSeeds;
	internal static bool PlantingBusy => waitingForSeeds || planting != null && planting.Current;

	internal static void CancelPlanting(Player player, Piece piece)
	{
		if (planting != null && planting.Actor == player && planting.Piece == piece) Close(ref planting);
	}

	internal static IEnumerator AuthorizePlanting(Player player, Piece piece, int count)
	{
		CancelPlanting(player, piece);
		if (!UsesContainers(player) || !piece || count <= 0 || Busy || !session) yield break;
		count = Math.Min(count, MaxPlants);
		if (FundedByPlayer(player, piece, count)) yield break;
		var world = session;
		var until = Time.unscaledTime + 6f;
		waitingForSeeds = true;
		try
		{
			while (!BaseStock.Ready || PlantStockPending())
			{
				if (Time.unscaledTime >= until) yield break;
				yield return null;
				if (!world || world != session || world != ZNet.instance || world.HaveStopped ||
					!UsesContainers(player) || !piece || player.IsDead() || player.IsTeleporting()) yield break;
			}
		}
		finally
		{
			if (ReferenceEquals(world, session)) waitingForSeeds = false;
		}
		if (Busy) yield break;
		var order = RequestPlants(player, piece, count);
		if (order == null) yield break;
		planting = order;
		if (!SendIntent(order, false)) { Close(ref planting); yield break; }
		while (planting == order && order.Current && !order.Answered) yield return null;
	}

	private static bool FundedByPlayer(Player player, Piece piece, int count)
	{
		using var context = CraftingContext.Enter();
		var costs = PlantCosts(piece.m_resources);
		if (costs.Invalid) return false;
		foreach (var cost in costs.Items)
			if (player.GetInventory().CountItems(cost.Key) < (long)cost.Value.Amount * count) return false;
		return true;
	}

	private static Order RequestPlants(Player player, Piece piece, int count)
	{
		using var context = CraftingContext.Enter();
		var costs = PlantCosts(piece.m_resources);
		if (costs.Invalid || costs.Items.Count == 0) return null;
		var sources = Sources(player, true, MaterialUse.Plant);
		foreach (var cost in costs.Items)
		{
			long total = 0;
			foreach (var source in sources)
			{
				total += source.Count(cost.Key, -1);
				if (total >= (long)cost.Value.Amount * count) break;
			}
			count = (int)Math.Min(count, Math.Min(int.MaxValue, total) / cost.Value.Amount);
		}
		if (count <= 0) return null;
		var plan = new MaterialPlan<Source>();
		foreach (var cost in costs.Items) plan.Require(cost.Key, count * cost.Value.Amount, 1);
		if (!plan.Quote(sources, -1)) return null;
		var credit = Quote(player, plan);
		return credit == null || credit.Rows.Count == 0 ? null : new Order(player, credit, piece, null, PlantLevel, count);
	}

	private static int ReservedPlants(Piece.Requirement[] requirements, string name)
	{
		var order = planting ?? placing;
		return order?.Piece && order.Piece.m_resources == requirements && order.Credit.Granted
			? order.Credit.Items.CountItems(name) : 0;
	}

	private static bool SpendPlants(Order order, Player player, Piece piece, MaterialPlan<Source> plan)
	{
		if (order == null || order.Actor != player || order.Piece != piece || !order.Current ||
			!order.Credit.Granted || !UsesContainers(player)) return false;
		return plan.Prepare(new List<Source> { new(player, player.GetInventory(), null),
			new(player, order.Credit.Items, null, MaterialUse.Plant, order.Credit) }, -1) && plan.Commit();
	}
}
