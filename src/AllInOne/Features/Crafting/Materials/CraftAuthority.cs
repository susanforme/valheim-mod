using System;
using System.Collections.Generic;
using AllInOne.Logistics;
using AllInOne.MultiUser;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static partial class CraftFromContainers
{
	private sealed class Order(Player player, MaterialCredit credit, Piece piece, Recipe recipe, int level, int multiple)
	{
		internal readonly int Id = ++nextSerial;
		internal readonly Player Actor = player;
		internal readonly MaterialCredit Credit = credit;
		internal readonly Piece Piece = piece;
		internal readonly Recipe Recipe = recipe;
		internal readonly int Level = level, Multiple = multiple;
		internal readonly GameObject Ghost = piece && level == 0 ? player.m_placementGhost : null;
		internal readonly Vector3 Position = player.m_placementGhost ? player.m_placementGhost.transform.position : default;
		internal readonly Quaternion Rotation = player.m_placementGhost ? player.m_placementGhost.transform.rotation : default;
		internal readonly float Until = Time.unscaledTime + 6f;
		internal bool Answered;
		internal bool WaitingForHoe;
		internal Action<MaterialCredit> Delivered;
		internal bool SameGhost => Actor && Ghost && Piece && Actor.m_placementGhost == Ghost && Actor.GetSelectedPiece() == Piece &&
			(Piece.name == TerrainTools.LandscapeTools.RaisePiece
				? (Ghost.transform.position - Position).sqrMagnitude <= .25f * .25f
				: Ghost.transform.position == Position && Ghost.transform.rotation == Rotation);
		internal bool Current => Actor && Actor == Player.m_localPlayer && !Actor.IsDead() && !Actor.IsTeleporting() &&
			Time.unscaledTime < Until && session && session == ZNet.instance && !session.HaveStopped && Enabled;
	}

	private static ZNet session;
	private static int nextSerial;
	private static Order crafting, placing, planting, pulling;
	private static bool holdTimer;
	private static bool Busy => waitingForSeeds || crafting != null || placing != null || planting != null || pulling != null;

	private static void Close(ref Order order)
	{
		var previous = order;
		order = null;
		previous?.Credit.Close();
	}

	internal static void PollAuthority()
	{
		var net = ZNet.instance;
		if (!ReferenceEquals(session, net)) ResetAuthority();
		if (!net || net.HaveStopped || !Enabled)
		{
			if (!ReferenceEquals(session, null)) ResetAuthority();
			return;
		}
		session = net;
		Channel.Activate();
		if (Settings.Dedicated) return;
		// Do not retain old chest inventories after a player stops planting.
		if (plantDebits.Count != 0 && !waitingForSeeds && Time.unscaledTime > nextPlantRequest + 6f)
			plantDebits.Clear();
		if (crafting != null && (!crafting.Current || !InventoryGui.instance ||
			InventoryGui.instance.m_craftRecipe != crafting.Recipe)) Close(ref crafting);
		if (placing != null && (!placing.Current || !placing.SameGhost ||
			placing.WaitingForHoe && !TerrainTools.HoeAuthority.HoldsPlacement(placing.Piece))) Close(ref placing);
		if (planting != null && !planting.Current) Close(ref planting);
		if (pulling != null && !pulling.Current) Close(ref pulling);
	}

	private static void ResetAuthority()
	{
		Close(ref crafting);
		Close(ref placing);
		Close(ref planting);
		Close(ref pulling);
		session = null;
		Channel.Clear();
		Host.Next = Host.LastSerial = 0;
		plantDebits.Clear();
		nextPlantRequest = 0;
		waitingForSeeds = false;
		pending = placement = null;
		pendingRequirements = placementRequirements = null;
		holdTimer = false;
	}

	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.UpdateRecipe))]
	private static class WaitForPermit
	{
		[HarmonyPrefix, HarmonyPriority(Priority.First + 100)]
		private static void AllInOne_BeginRecipe(InventoryGui __instance, out float __state)
		{
			__state = __instance.m_craftTimer;
			holdTimer = false;
			if (__state < 0) Close(ref crafting);
		}

		[HarmonyPostfix, HarmonyPriority(Priority.First + 100)]
		private static void AllInOne_EndRecipe(InventoryGui __instance, float __state)
		{
			if (holdTimer) __instance.m_craftTimer = __state;
			holdTimer = false;
		}
	}

	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnCraftPressed))]
	private static class NewCraft
	{
		[HarmonyPrefix]
		private static void AllInOne_NewCraft() => Close(ref crafting);
	}

	private static MaterialCredit Quote(Player actor, MaterialPlan<Source> plan)
	{
		var credit = new MaterialCredit(actor);
		foreach (var debit in plan.Debits)
			if (debit.Source.Box != null && !credit.Add(debit.Source.Box, debit.Name, debit.Quality, debit.Amount)) return null;
		return credit;
	}

	private static bool Authorize(Player player, MaterialPlan<Source> plan, Recipe recipe, Piece piece, int level, int multiplier)
	{
		ref var current = ref (piece ? ref placing : ref crafting);
		if (current != null)
		{
			if (!current.Answered) return false;
			if (current.Current && current.Credit.Granted && current.Piece == piece && current.Recipe == recipe &&
				current.Level == level && current.Multiple == multiplier && (!piece || current.SameGhost)) return true;
			Close(ref current);
			return false;
		}
		var credit = Quote(player, plan);
		if (credit == null) return false;
		if (credit.Rows.Count == 0) return true;
		if (Busy || piece && !player.m_placementGhost) return false;
		current = new Order(player, credit, piece, recipe, level, multiplier);
		if (!SendIntent(current, false)) Close(ref current);
		return false;
	}

	private static bool SendIntent(Order order, bool pullOnly)
	{
		if (!order.Current || !UsesContainers(order.Actor)) return false;
		var rpc = session.IsServer() ? null : session.GetServerPeer()?.m_rpc;
		if (!session.IsServer() && (rpc == null || !Channel.ContainsKey(rpc) || !rpc.IsConnected())) return false;
		var packet = NetworkProtocol.CreatePacket();
		packet.Write(order.Id);
		packet.Write(order.Piece ? Utils.GetPrefabName(order.Piece.gameObject).GetStableHashCode() : order.Recipe.name.GetStableHashCode());
		packet.Write(order.Level);
		packet.Write(order.Multiple);
		packet.Write(pullOnly);
		try
		{
			if (!order.Credit.Write(packet)) { order.Credit.Reply(false); return false; }
			if (rpc == null) { packet.SetPos(0); OnIntent(null, packet); }
			else rpc.Invoke(NetworkProtocol.CraftIntent, packet);
			return true;
		}
		catch (Exception error)
		{
			AllInOnePlugin.Log.LogWarning("Material request failed: " + error.Message);
			return false;
		}
	}

	private static void OnReply(ZRpc rpc, ZPackage packet)
	{
		if (!session || (session.IsServer() ? rpc != null : rpc == null || session.GetServerPeer()?.m_rpc != rpc) ||
			packet == null || packet.Size() != 9 || !NetworkProtocol.TryReadHeader(packet)) return;
		int id = packet.ReadInt();
		var order = crafting ?? placing ?? planting ?? pulling;
		if (order == null || order.Id != id || order.Answered) return;
		order.Answered = true;
		bool ok = packet.ReadBool();
		order.Credit.Reply(ok);
		if (ok && (order == planting || order == placing && PlacementUse(order.Piece) == MaterialUse.Plant))
			RecordPlantDebit(order.Credit);
		if (order == pulling)
		{
			try
			{
				if (ok && order.Current) order.Delivered?.Invoke(order.Credit);
				else if (!ok && order.Current) NearbyStorageWindow.Notify(Loc.T("logistics.window.changed"));
			}
			finally { Close(ref pulling); }
		}
		else if (order == placing)
		{
			if (ok && order.Current && order.SameGhost && UsesContainers(order.Actor))
				order.Actor.m_placePressedTime = Time.time;
			else
			{
				if (!ok && order.SameGhost) PlacementFailure(order.Actor, order.Piece);
				Close(ref placing);
			}
		}
	}

	private static void PullFromBase(Player player, Piece.Requirement[] resources, int level, int multiple, MaterialUse use)
	{
		if (Busy) return;
		var piece = use == MaterialUse.Craft ? null : player.GetSelectedPiece();
		var recipe = use == MaterialUse.Craft && InventoryGui.instance ? InventoryGui.instance.m_selectedRecipe.Recipe : null;
		if (piece ? piece.m_resources != resources : !recipe || recipe.m_resources != resources) return;
		var requested = new Dictionary<string, int>();
		foreach (var requirement in resources)
		{
			if (!SkillFeatures.IngredientQuality.IsSpentAt(requirement, player.GetCurrentCraftingStation())) continue;
			var name = requirement.m_resItem.m_itemData.m_shared.m_name;
			requested.TryGetValue(name, out int old);
			long count = old + (long)requirement.GetAmount(level) * multiple;
			if (count > 0 && count <= int.MaxValue) requested[name] = (int)count;
		}
		Withdraw(player, piece, recipe, level, multiple, requested, null);
	}

	internal static bool WithdrawPlan(Player player, Piece piece, Dictionary<string, int> costs,
		Func<string, int, bool> deposit)
	{
		return Withdraw(player, piece, null, 0, 1, costs, credit =>
		{
			foreach (var pair in costs)
			{
				int n = Math.Min(pair.Value, credit.Items.CountItems(pair.Key));
				if (n <= 0 || !deposit(pair.Key, n)) continue;
				credit.Spend(pair.Key, -1, n);
			}
		});
	}

	private static bool Withdraw(Player player, Piece piece, Recipe recipe, int level, int multiple,
		Dictionary<string, int> costs, Action<MaterialCredit> delivered)
	{
		if (Busy || !UsesContainers(player)) return false;
		var credit = new MaterialCredit(player);
		var boxes = MaterialBoxes(player.transform.position, true);
		var bag = delivered == null ? ChestOrder.Copy(player.GetInventory()) : null;
		foreach (var cost in costs)
		{
			int left = cost.Value;
			foreach (var box in boxes)
			{
				int n = GetPullAmount(box.Items, cost.Key, left, building: level == 0);
				if (n < 1) continue;
				foreach (var item in box.Items.GetAllItems())
				{
					if (item.m_shared.m_name != cost.Key || item.m_worldLevel < Game.m_worldLevel) continue;
					int amount = Math.Min(n, item.m_stack);
					if (bag != null) amount = Math.Min(amount, ChestOrder.Capacity(bag, item, ChestOrder.Any));
					if (amount <= 0 || bag != null && !ChestOrder.Insert(bag, ChestOrder.Portion(item, amount), ChestOrder.Any)) break;
					if (!credit.AddStack(box, item, item.m_quality, amount)) return false;
					left -= amount;
					n -= amount;
					if (n == 0) break;
				}
				if (left == 0) break;
			}
		}
		if (credit.Rows.Count == 0) return false;
		pulling = new Order(player, credit, piece, recipe, level, multiple) { Delivered = delivered ??
			(_ => player.Message(MessageHud.MessageType.Center, Loc.T("CraftFromContainers.Pulled_items_to_inventory"))) };
		if (SendIntent(pulling, true)) return true;
		Close(ref pulling);
		return false;
	}
}
