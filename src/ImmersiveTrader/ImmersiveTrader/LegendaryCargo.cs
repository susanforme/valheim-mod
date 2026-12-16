using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

internal static class LegendaryCargo
{
	internal sealed record Payment(string Prefab, int Amount);

	internal const string TraderId = "legendary_mieteg";

	internal const int MietegReputation = 4;

	internal const int SourceReputation = 10;

	internal static List<Payment> BuildPlan(Func<TraderDefinition, bool> canAccess, string treasureId, string sourceTrader, int sourceTier, Vector3 origin, Vector3 mietegPosition)
	{
		float metres = Route(origin, mietegPosition);
		IReadOnlyList<LegendaryRewardPlan.Route> readOnlyList = LegendaryRewardPlan.Select(TraderRegistry.Traders, RewardRegistry.Rewards, treasureId, sourceTrader);
		if (readOnlyList.Count != 3 || readOnlyList.Any((LegendaryRewardPlan.Route x) => x.Trader.BiomeTier == sourceTier && x.Trader.Id == sourceTrader))
		{
			return new List<Payment>();
		}
		List<Payment> list = new List<Payment>();
		foreach (LegendaryRewardPlan.Route item in readOnlyList)
		{
			if (ObjectDB.instance?.GetItemPrefab(item.Reward.ItemPrefab) == null)
			{
				return new List<Payment>();
			}
			int amount = RewardScaling.GetRewardAmount(item.Reward.BaseAmount, sourceTier, item.Trader.BiomeTier, metres) * item.Multiplier;
			list.Add(new Payment(item.Reward.ItemPrefab, amount));
		}
		return (from g in list.GroupBy((Payment x) => x.Prefab, StringComparer.Ordinal)
			select new Payment(g.Key, g.Sum((Payment x) => x.Amount))).ToList();
	}

	internal static float Route(Vector3 origin, Vector3 mietegPosition)
	{
		return Vector2.Distance(new Vector2(origin.x, origin.z), new Vector2(mietegPosition.x, mietegPosition.z));
	}

	internal static bool TryParseOrigin(string raw, out Vector3 position)
	{
		position = Vector3.zero;
		string[] array = (raw ?? string.Empty).Split(',');
		if (array.Length != 2 || !float.TryParse(array[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || !float.TryParse(array[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2))
		{
			return false;
		}
		position = new Vector3(result, 0f, result2);
		return true;
	}

	internal static int SlotsNeeded(IReadOnlyList<Payment> plan)
	{
		int num = 0;
		foreach (Payment item in plan)
		{
			ItemDrop itemDrop = ObjectDB.instance?.GetItemPrefab(item.Prefab)?.GetComponent<ItemDrop>();
			if (itemDrop == null)
			{
				return int.MaxValue;
			}
			int num2 = Mathf.Max(1, itemDrop.m_itemData.m_shared.m_maxStackSize);
			num += (item.Amount + num2 - 1) / num2;
		}
		return num;
	}

	internal static bool Pay(Player player, ItemDrop.ItemData shipment, IReadOnlyList<Payment> plan, out string failure)
	{
		failure = string.Empty;
		Inventory inventory = player.GetInventory();
		int num = SlotsNeeded(plan);
		if (num == int.MaxValue)
		{
			failure = Tr.T("I cannot prepare your payment.");
			return false;
		}
		if (inventory.GetEmptySlots() < Mathf.Max(1, num))
		{
			failure = Tr.F("Make room first: my payment needs {0} free slots.", num);
			return false;
		}
		inventory.RemoveItem(shipment);
		foreach (Payment item in plan)
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(item.Prefab);
			int a = Mathf.Max(1, itemPrefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_maxStackSize);
			int num2 = item.Amount;
			while (num2 > 0)
			{
				int num3 = Mathf.Min(a, num2);
				if (!inventory.AddItem(itemPrefab, num3))
				{
					Plugin.Log.LogError($"Mieteg payment: could not add {num2} {item.Prefab}; dropping it at the player's feet.");
					UnityEngine.Object.Instantiate(itemPrefab, player.transform.position + Vector3.up, Quaternion.identity).GetComponent<ItemDrop>().SetStack(num2);
					break;
				}
				num2 -= num3;
			}
		}
		return true;
	}

	internal static string Describe(IReadOnlyList<Payment> plan)
	{
		return string.Join(", ", plan.Select((Payment p) => $"{p.Amount} {Name(p.Prefab)}"));
		static string Name(string prefab)
		{
			return GameText.Localize(ObjectDB.instance?.GetItemPrefab(prefab)?.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_name ?? prefab);
		}
	}

	internal static bool TryDeliver(Player player, Vector3 mietegPosition)
	{
		InventoryTreasureService.CarriedTreasure carriedTreasure = InventoryTreasureService.GetCarried(player).FirstOrDefault((InventoryTreasureService.CarriedTreasure x) => ItemOwnership.IsContractOwner(x.Item, player) && (!MultiplayerAuthority.CanMutatePersistentState() || string.IsNullOrEmpty(TreasureMetadata.GetAuthorityToken(x.Item)) || MultiplayerIssuedLedger.IsValid(player, TreasureMetadata.GetAuthorityToken(x.Item), "cargo", x.SourceTraderId, x.TreasureId)));
		if (carriedTreasure == null)
		{
			return false;
		}
		if (!MultiplayerAuthority.CanMutatePersistentState())
		{
			return MultiplayerNetwork.RequestMietegDelivery(player, carriedTreasure);
		}
		DeliverAuthoritative(player, carriedTreasure);
		return true;
	}

	private static void DeliverAuthoritative(Player player, InventoryTreasureService.CarriedTreasure carried)
	{
		MultiplayerAuthority.RequireServer("legendary cargo delivery");
		if (!LegendaryMietegSchedule.IsActiveNear(player.transform.position, 25f))
		{
			player.Message(MessageHud.MessageType.Center, Tr.T("???: Not here. Not now."));
			return;
		}
		string authorityToken = TreasureMetadata.GetAuthorityToken(carried.Item);
		if (TreasureRegistry.GetOwnerTraderId(carried.TreasureId) != carried.SourceTraderId || (!string.IsNullOrEmpty(authorityToken) && !MultiplayerIssuedLedger.IsValid(player, authorityToken, "cargo", carried.SourceTraderId, carried.TreasureId)))
		{
			player.Message(MessageHud.MessageType.Center, Tr.T("???: These papers are false."));
			return;
		}
		Vector3 position = Vector3.zero;
		if ((string.IsNullOrEmpty(authorityToken) || !MultiplayerIssuedLedger.TryGetContext(player, authorityToken, "cargo", carried.SourceTraderId, carried.TreasureId, out string context) || !TryParseOrigin(context, out position)) && TreasureMetadata.TryGetSourcePosition(carried.Item, out var x, out var z))
		{
			position = new Vector3(x, 0f, z);
		}
		int sourceTier = TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == carried.SourceTraderId)?.BiomeTier ?? carried.SourceBiomeTier;
		LegendaryMietegSchedule.TryGetActive(out LegendaryMietegSchedule.State state);
		List<Payment> list = BuildPlan((TraderDefinition t) => ProgressionGate.CanAccessTrader(player, t), carried.TreasureId, carried.SourceTraderId, sourceTier, position, state.Position);
		if (list.Count == 0)
		{
			player.Message(MessageHud.MessageType.Center, Tr.T("???: Nothing I hold is meant for you yet. Return when you are stronger."));
			return;
		}
		if (!Pay(player, carried.Item, list, out string failure))
		{
			player.Message(MessageHud.MessageType.Center, "???: " + failure);
			return;
		}
		if (!string.IsNullOrEmpty(authorityToken))
		{
			MultiplayerIssuedLedger.Consume(player, authorityToken, "cargo", carried.SourceTraderId, carried.TreasureId);
		}
		TraderTally.Add(player, "cargo", carried.SourceTraderId);
		TraderTally.Add(player, "cargo", "legendary_mieteg");
		TraderReputation.Add(player, carried.SourceTraderId, 10);
		int mietegReputation = TraderReputation.Add(player, "legendary_mieteg", 4);
		float xp = (PovXp.Active ? PovXp.Pay(PovXp.CargoPercent(10, Route(position, state.Position)), travelling: true, carried.TreasureId) : 0f);
		ShowPaid(player, list, mietegReputation, xp);
	}

	internal static void ShowPaid(Player player, IReadOnlyList<Payment> plan, int mietegReputation, float xp = 0f)
	{
		string text = Tr.F("???: Those who trade in gold count coins. Those who trade in favors count roads. Received: {0}", Describe(plan));
		if (xp > 0f)
		{
			text = text + ", " + Tr.F("+{0:0} XP", xp);
		}
		player.Message(MessageHud.MessageType.Center, text);
		player.Message(MessageHud.MessageType.TopLeft, Tr.F("Mieteg reputation: {0}/{1}", mietegReputation, 64));
		Plugin.Log.LogInfo("Mieteg payment: " + Describe(plan));
	}
}
