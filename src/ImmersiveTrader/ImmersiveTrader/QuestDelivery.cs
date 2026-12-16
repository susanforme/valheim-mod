using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

public static class QuestDelivery
{
	public static bool TryDeliverAny(Player player, TraderDefinition target, Vector3 targetPosition)
	{
		if (target.IsLegendary)
		{
			return LegendaryCargo.TryDeliver(player, targetPosition);
		}
		if (!MultiplayerAuthority.CanMutatePersistentState())
		{
			return MultiplayerNetwork.RequestCargoDelivery(player, target.Id, targetPosition);
		}
		return TryDeliverAnyAuthoritative(player, target, targetPosition);
	}

	internal static bool TryDeliverAnyAuthoritative(Player player, TraderDefinition target, Vector3 targetPosition)
	{
		MultiplayerAuthority.RequireServer("cargo delivery");
		if (target.IsLegendary)
		{
			return LegendaryCargo.TryDeliver(player, targetPosition);
		}
		InventoryTreasureService.CarriedTreasure carried = InventoryTreasureService.GetCarried(player).FirstOrDefault((InventoryTreasureService.CarriedTreasure carriedTreasure) => ItemOwnership.IsContractOwner(carriedTreasure.Item, player) && (string.IsNullOrEmpty(TreasureMetadata.GetAuthorityToken(carriedTreasure.Item)) || MultiplayerIssuedLedger.IsValid(player, TreasureMetadata.GetAuthorityToken(carriedTreasure.Item), "cargo", carriedTreasure.SourceTraderId, carriedTreasure.TreasureId)) && carriedTreasure.SourceTraderId != target.Id && RewardRegistry.Rewards.Any((RewardDefinition r) => r.TraderId == target.Id && r.TreasureId == carriedTreasure.TreasureId));
		if (carried == null)
		{
			return false;
		}
		string ownerTraderId = TreasureRegistry.GetOwnerTraderId(carried.TreasureId);
		string authorityToken = TreasureMetadata.GetAuthorityToken(carried.Item);
		if (!string.IsNullOrEmpty(authorityToken) && !MultiplayerIssuedLedger.IsValid(player, authorityToken, "cargo", carried.SourceTraderId, carried.TreasureId))
		{
			Plugin.Log.LogWarning("Rejected cargo with invalid server authority token: " + carried.TreasureId);
			player.Message(MessageHud.MessageType.Center, target.Name + ": I've no record of this crate. I won't take it.");
			return true;
		}
		if (string.IsNullOrEmpty(ownerTraderId) || ownerTraderId != carried.SourceTraderId)
		{
			Plugin.Log.LogWarning("Rejected cargo with invalid issuer metadata: " + carried.TreasureId + ", stamped=" + carried.SourceTraderId + ", expected=" + ownerTraderId);
			player.Message(MessageHud.MessageType.Center, target.Name + ": I've no record of this crate. I won't take it.");
			return true;
		}
		bool flag = target.IsLegendary || ProgressionGate.IsRewardTierUnlocked(player, target.BiomeTier);
		List<RewardDefinition> rewards = RewardRegistry.Rewards;
		RewardDefinition reward = rewards.FirstOrDefault((RewardDefinition rewardDefinition2) => rewardDefinition2.TraderId == target.Id && rewardDefinition2.TreasureId == carried.TreasureId);
		if (reward == null)
		{
			Plugin.Log.LogWarning("No cargo route: " + carried.TreasureId + " (" + carried.SourceTraderId + ") -> " + target.Id);
			player.Message(MessageHud.MessageType.Center, target.Name + ": That crate isn't meant for me.");
			return true;
		}
		if (!flag)
		{
			RewardDefinition rewardDefinition = (from traderDefinition2 in TraderRegistry.Traders
				where !traderDefinition2.IsLegendary && traderDefinition2.Id != carried.SourceTraderId && ProgressionGate.IsRewardTierUnlocked(player, traderDefinition2.BiomeTier)
				orderby traderDefinition2.BiomeTier descending, traderDefinition2.Id
				select RewardRegistry.Rewards.FirstOrDefault((RewardDefinition r) => r.TraderId == traderDefinition2.Id && r.TreasureId == carried.TreasureId)).FirstOrDefault((RewardDefinition rewardDefinition2) => rewardDefinition2 != null);
			if (rewardDefinition == null)
			{
				player.Message(MessageHud.MessageType.Center, target.Name + ": Nothing I could pay you with is any use to you yet. Come back when you've grown stronger.");
				return true;
			}
			reward = rewardDefinition;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(reward.ItemPrefab);
		if (itemPrefab == null)
		{
			player.Message(MessageHud.MessageType.Center, target.Name + ": I've nothing to pay you with for that crate.");
			return true;
		}
		TraderDefinition traderDefinition = TraderRegistry.Traders.FirstOrDefault((TraderDefinition traderDefinition2) => traderDefinition2.Id == reward.TraderId) ?? target;
		float num = 0f;
		if (!target.IsLegendary && TreasureMetadata.TryGetSourcePosition(carried.Item, out var x, out var z))
		{
			num = Vector2.Distance(new Vector2(x, z), new Vector2(targetPosition.x, targetPosition.z));
		}
		int num2 = (target.IsLegendary ? reward.BaseAmount : RewardScaling.GetRewardAmount(reward.BaseAmount, carried.SourceBiomeTier, traderDefinition.BiomeTier, num));
		if (player.GetInventory().GetEmptySlots() < 1 || !player.GetInventory().CanAddItem(itemPrefab, num2))
		{
			player.Message(MessageHud.MessageType.Center, target.Name + ": Free a spot in your pack for your payment first. Keep the crate until then.");
			return true;
		}
		TreasureMetadata.Snapshot snapshot = TreasureMetadata.Capture(carried.Item);
		player.GetInventory().RemoveItem(carried.Item);
		if (!GiveReward(player, itemPrefab, num2))
		{
			if (player.GetInventory().AddItem(carried.Item.m_dropPrefab, 1))
			{
				ItemDrop.ItemData itemData = player.GetInventory().GetAllItems().LastOrDefault((ItemDrop.ItemData itemData2) => itemData2.m_dropPrefab == carried.Item.m_dropPrefab && !TreasureMetadata.TryRead(itemData2, out string _, out int _));
				if (itemData != null)
				{
					TreasureMetadata.Restore(itemData, snapshot);
				}
			}
			player.Message(MessageHud.MessageType.Center, target.Name + ": Something went wrong. Here - take back what's yours and ask me again.");
			return true;
		}
		if (!string.IsNullOrEmpty(authorityToken))
		{
			MultiplayerIssuedLedger.Consume(player, authorityToken, "cargo", carried.SourceTraderId, carried.TreasureId);
		}
		TraderTally.Add(player, "cargo", carried.SourceTraderId);
		TraderTally.AddRoute(player, carried.TreasureId, target.Id);
		int num3 = TraderReputation.Get(player, carried.SourceTraderId);
		int num4 = TraderReputation.Add(player, carried.SourceTraderId, TraderReputation.CargoPoints(carried.SourceBiomeTier, traderDefinition.BiomeTier));
		float num5 = (PovXp.Active ? PovXp.Pay(PovXp.CargoPercent(TraderReputation.CargoPoints(carried.SourceBiomeTier, traderDefinition.BiomeTier), num), travelling: true, carried.TreasureId) : 0f);
		string text = ((num5 > 0f) ? (", " + Tr.F("+{0:0} XP", num5)) : string.Empty);
		if (target.IsLegendary)
		{
			player.Message(MessageHud.MessageType.Center, Tr.F("???: Those who trade in gold count coins. Those who trade in favors count roads. Received: {0} {1} Sender reputation: +{2} ({3}/{4}).", num2, reward.ItemPrefab, num4 - num3, num4, 64));
			return true;
		}
		string text2 = GameText.Localize(itemPrefab.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_name ?? reward.ItemPrefab);
		TraderReactions.CargoDelivered(player, target, carried.TreasureId, num, target.LiesAboutRewards ? TroldadDialogue.GetLie(reward.ItemPrefab, num2) : Tr.F("Payment: {0} {1}, sender reputation +{2}{3}", num2, text2, num4 - num3, text + (flag ? "" : ". Better local stock unlocks after the previous biome boss.")));
		return true;
	}

	private static bool GiveReward(Player player, GameObject prefab, int amount)
	{
		int num = amount;
		int a = Mathf.Max(1, prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_maxStackSize);
		while (num > 0)
		{
			int num2 = Mathf.Min(a, num);
			if (!player.GetInventory().AddItem(prefab, num2))
			{
				return false;
			}
			num -= num2;
		}
		return true;
	}
}
