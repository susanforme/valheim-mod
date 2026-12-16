using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

public static class TraderActivityService
{
	public static bool TryTurnInPhysical(Player player, string traderId)
	{
		if (!MultiplayerAuthority.CanMutatePersistentState())
		{
			return MultiplayerNetwork.RequestContractTurnIn(player, traderId);
		}
		bool flag = TryTurnInPhysicalAuthoritative(player, traderId);
		int num = 0;
		while (flag && num < 3)
		{
			int num2 = FinishedCount(player, traderId);
			if (num2 == 0 || !TryTurnInPhysicalAuthoritative(player, traderId) || FinishedCount(player, traderId) >= num2)
			{
				break;
			}
			num++;
		}
		return flag;
	}

	public static void HandInFinished(Player player, string traderId)
	{
		if (FinishedCount(player, traderId) != 0)
		{
			if (!MultiplayerAuthority.CanMutatePersistentState())
			{
				MultiplayerNetwork.RequestContractTurnIn(player, traderId);
			}
			else
			{
				TryTurnInPhysical(player, traderId);
			}
		}
	}

	private static int FinishedCount(Player player, string traderId)
	{
		return Enumerable.Count(player.GetInventory().GetAllItems(), (ItemDrop.ItemData item) =>
		{
			if (ItemOwnership.IsContractOwner(item, player) && ContractMetadata.TryRead(item, out string contractId, out string issuer, out int progress) && issuer == traderId)
			{
				TraderActivityDefinition traderActivityDefinition = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == contractId && x.TraderId == issuer);
				if ((object)traderActivityDefinition != null)
				{
					return progress >= ContractMetadata.GetRequiredAmount(item, traderActivityDefinition.RequiredAmount);
				}
			}
			return false;
		});
	}

	internal static bool TryTurnInPhysicalAuthoritative(Player player, string traderId)
	{
		MultiplayerAuthority.RequireServer("contract turn-in");
		string text = TraderRegistry.Traders.FirstOrDefault((TraderDefinition x) => x.Id == traderId)?.Name ?? traderId;
		ItemDrop.ItemData[] array = player.GetInventory().GetAllItems().ToArray();
		foreach (ItemDrop.ItemData item in array)
		{
			if (!ItemOwnership.IsContractOwner(item, player) || !ContractMetadata.TryRead(item, out string contractId, out string traderId2, out int progress) || traderId2 != traderId)
			{
				continue;
			}
			TraderActivityDefinition traderActivityDefinition = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == contractId && x.TraderId == traderId);
			if (traderActivityDefinition == null)
			{
				Plugin.Log.LogWarning("Rejected physical contract with invalid metadata: " + contractId + ", issuer=" + traderId2);
				player.Message(MessageHud.MessageType.Center, text + ": This paper isn't mine. I won't pay for it.");
				return true;
			}
			int requiredAmount = ContractMetadata.GetRequiredAmount(item, traderActivityDefinition.RequiredAmount);
			if (progress < requiredAmount)
			{
				continue;
			}
			string authorityToken = ContractMetadata.GetAuthorityToken(item);
			if (!string.IsNullOrEmpty(authorityToken) && !MultiplayerIssuedLedger.IsValid(player, authorityToken, "contract", traderId, contractId))
			{
				continue;
			}
			if (!string.IsNullOrEmpty(authorityToken) && !MultiplayerIssuedLedger.TryGetCompletedContract(player, authorityToken, traderId, contractId, out var _))
			{
				Plugin.Log.LogWarning("Rejected completed contract not completed in server ledger: " + contractId);
				player.Message(MessageHud.MessageType.Center, text + ": The job isn't done yet. Kills only count while my paper is in your pack and you're close to the fight.");
				return true;
			}
			Skills.SkillType rewardSkill2 = ContractMetadata.GetRewardSkill(item, contractId, traderActivityDefinition.RewardSkill);
			if (player.GetInventory().GetEmptySlots() < 1)
			{
				player.Message(MessageHud.MessageType.Center, text + ": Free a spot in your pack before you hand that in - your reward needs somewhere to go.");
				return true;
			}
			if (traderActivityDefinition.RewardValue > 0 && !ValuableReward.Fits(player, traderActivityDefinition.RewardValue))
			{
				player.Message(MessageHud.MessageType.Center, text + ": Your pack's too full for the payment. Make room - the job will keep.");
				return true;
			}
			TraderOfferDefinition traderOfferDefinition = null;
			GameObject prefab = null;
			bool active = PovXp.Active;
			string text2;
			float before;
			float after;
			if (active)
			{
				text2 = string.Empty;
			}
			else if (ContractSkillReward.TryGrant(player, rewardSkill2, (int)traderActivityDefinition.RewardSkillLevels, out before, out after))
			{
				text2 = $"{rewardSkill2} +{after - before:0.#} ({after:0.#})";
			}
			else
			{
				if (!(before >= 100f) || !((traderOfferDefinition = ContractSkillReward.PickMaxedGift(player, traderId, out prefab)) != null))
				{
					player.Message(MessageHud.MessageType.Center, (before >= 100f) ? (text + ": " + RefusalReason.SkillMaxed(rewardSkill2)) : (text + ": " + RefusalReason.SkillUnavailable(rewardSkill2)));
					return true;
				}
				text2 = string.Empty;
			}
			player.GetInventory().RemoveItem(item);
			if (active)
			{
				text2 = Tr.F("+{0:0} XP", PovXp.Pay(PovXp.ContractPercent(traderId), travelling: false, traderActivityDefinition.Title));
			}
			if (traderOfferDefinition != null && prefab != null)
			{
				text2 = $"{rewardSkill2} max, {ContractSkillReward.GiveMaxedGift(player, traderOfferDefinition, prefab)}";
			}
			string text3 = ((traderActivityDefinition.RewardValue > 0) ? (", " + ValuableReward.Grant(player, traderActivityDefinition.RewardValue)) : string.Empty);
			if (!string.IsNullOrEmpty(authorityToken))
			{
				MultiplayerIssuedLedger.Consume(player, authorityToken, "contract", traderId, contractId);
			}
			int num2 = TraderReputation.Get(player, traderId);
			int num3 = TraderReputation.Add(player, traderId, 2);
			TraderReactions.ContractCompleted(player, traderId, Tr.F("{0}, reputation +{1}{2}", text2, num3 - num2, text3), contractId);
			return true;
		}
		return false;
	}

	public static int CountPhysicalContracts(Player player, string traderId)
	{
		return Enumerable.Count(player.GetInventory().GetAllItems(), (ItemDrop.ItemData item) => ItemOwnership.IsContractOwner(item, player) && string.IsNullOrEmpty(ContractMetadata.GetAuthorityToken(item)) && ContractMetadata.TryRead(item, out string _, out string traderId2, out int _) && traderId2 == traderId);
	}

	public static void RegisterKillOnPhysicalContracts(Player player, string prefabName)
	{
		HashSet<string> hashSet = new HashSet<string>();
		foreach (ItemDrop.ItemData allItem in player.GetInventory().GetAllItems())
		{
			if (!ItemOwnership.IsContractOwner(allItem, player) || !string.IsNullOrEmpty(ContractMetadata.GetAuthorityToken(allItem)) || !ContractMetadata.TryRead(allItem, out string contractId, out string _, out int progress))
			{
				continue;
			}
			TraderActivityDefinition traderActivityDefinition = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == contractId);
			if (traderActivityDefinition == null || traderActivityDefinition.TraderId != GetIssuer(allItem) || hashSet.Contains(contractId))
			{
				continue;
			}
			int requiredAmount = ContractMetadata.GetRequiredAmount(allItem, traderActivityDefinition.RequiredAmount);
			if (progress >= requiredAmount)
			{
				continue;
			}
			string text;
			if (ContractTargets.IsComposite(traderActivityDefinition.TargetPrefab))
			{
				IReadOnlyList<ContractTargets.Part> readOnlyList = ContractTargets.Parts(traderActivityDefinition.TargetPrefab);
				int[] array = ContractTargets.ReadPartProgress(ContractMetadata.GetContext(allItem), readOnlyList.Count);
				int num = -1;
				for (int num2 = 0; num2 < readOnlyList.Count; num2++)
				{
					if (num >= 0)
					{
						break;
					}
					if (array[num2] < readOnlyList[num2].Count && ContractTargets.PartMatches(readOnlyList[num2], prefabName))
					{
						num = num2;
					}
				}
				if (num < 0)
				{
					continue;
				}
				array[num]++;
				progress = Mathf.Min(requiredAmount, array.Sum());
				ContractMetadata.SetContext(allItem, ContractTargets.WritePartProgress(ContractMetadata.GetContext(allItem), array));
				text = ContractTargets.DescribeProgress(traderActivityDefinition.TargetPrefab, ContractMetadata.GetContext(allItem));
			}
			else
			{
				if (!ContractTargets.Matches(traderActivityDefinition.TargetPrefab, prefabName))
				{
					continue;
				}
				progress = Mathf.Min(progress + 1, requiredAmount);
				text = $"{progress}/{requiredAmount}";
			}
			ContractMetadata.SetProgress(allItem, progress);
			hashSet.Add(contractId);
			player.Message(MessageHud.MessageType.TopLeft, traderActivityDefinition.Title + ": " + text);
		}
	}

	public static string GetStatus(Player player, string traderId)
	{
		string[] array = (from x in player.GetInventory().GetAllItems().Select((ItemDrop.ItemData item) =>
			{
				if (!ItemOwnership.IsContractOwner(item, player))
				{
					return (string)null;
				}
				if (!ContractMetadata.TryRead(item, out string contractId, out string issuer, out int progress) || issuer != traderId)
				{
					return (string)null;
				}
				TraderActivityDefinition traderActivityDefinition = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == contractId && x.TraderId == issuer);
				if (traderActivityDefinition == null)
				{
					return (string)null;
				}
				int requiredAmount = ContractMetadata.GetRequiredAmount(item, traderActivityDefinition.RequiredAmount);
				string text = ContractTargets.DescribeProgress(traderActivityDefinition.TargetPrefab, ContractMetadata.GetContext(item));
				return traderActivityDefinition.Title + ": " + ((text.Length > 0) ? text : $"{progress}/{requiredAmount}");
			})
			where x != null
			select x).ToArray();
		if (array.Length != 0)
		{
			return string.Join(" | ", array);
		}
		return Tr.T("No active task.");
	}

	public static int GetWorldDayPublic()
	{
		return GetWorldDay();
	}

	private static int GetWorldDay()
	{
		if (ZNet.instance == null)
		{
			return 0;
		}
		return Mathf.FloorToInt((float)(ZNet.instance.GetTimeSeconds() / 1800.0));
	}

	private static string GetIssuer(ItemDrop.ItemData item)
	{
		ContractMetadata.TryRead(item, out string _, out string traderId, out int _);
		return traderId;
	}

	private static bool PrefabMatches(string actual, string expected)
	{
		if (!(actual == expected))
		{
			return actual.StartsWith(expected + "(Clone)");
		}
		return true;
	}
}
