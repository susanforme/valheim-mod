using System;
using System.Collections.Generic;
using System.Linq;

namespace DreadRifts.Core;

public static class Warehouse
{
	public static Transfer PrepareDeposit(RunState run, long playerId, string transactionId, ItemPayload item, long nowMs, string targetId = "")
	{
		Expedition.RequireWarehouseAccess(run, playerId, withdraw: false);
		item.Validate();
		Transfer transfer = Existing(run, playerId, transactionId, TransferKind.Deposit);
		if (transfer != null)
		{
			Expedition.Require(transfer.Item.Fingerprint == item.Fingerprint && transfer.Item.Data == item.Data, "⟦dr_error_044⟧");
			return transfer;
		}
		Transfer transfer2 = new Transfer
		{
			Id = transactionId,
			PlayerId = playerId,
			CreatedAtMs = nowMs,
			Kind = TransferKind.Deposit,
			Item = item.Copy(),
			DepositTargetId = targetId,
			EntryId = Guid.NewGuid().ToString("N")
		};
		run.Transfers.Add(transfer2);
		return transfer2;
	}

	public static Transfer PrepareWithdrawal(RunState run, long playerId, string transactionId, string entryId, long nowMs, string rewardId = "", ItemPayload portion = null, ItemPayload remainder = null)
	{
		Expedition.RequireWarehouseAccess(run, playerId, rewardId.Length == 0);
		TransferKind kind = ((rewardId.Length == 0) ? TransferKind.Withdrawal : TransferKind.PersonalReward);
		Transfer transfer = Existing(run, playerId, transactionId, kind);
		if (transfer != null)
		{
			Expedition.Require(transfer.EntryId == entryId && transfer.RewardId == rewardId, "⟦dr_error_045⟧");
			return transfer;
		}
		BankEntry bankEntry = Entries(run, playerId, rewardId).FirstOrDefault((BankEntry x) => x.Id == entryId);
		Expedition.Require(bankEntry != null, "⟦dr_error_046⟧");
		Expedition.Require(bankEntry.ReservedBy.Length == 0, "⟦dr_error_047⟧");
		if (portion != null)
		{
			portion.Validate();
			remainder?.Validate();
			Expedition.Require(remainder != null && portion.Prefab == bankEntry.Item.Prefab && remainder.Prefab == bankEntry.Item.Prefab && (long)portion.Quantity + (long)remainder.Quantity == bankEntry.Item.Quantity, "⟦dr_error_048⟧");
		}
		Transfer transfer2 = new Transfer
		{
			Id = transactionId,
			PlayerId = playerId,
			CreatedAtMs = nowMs,
			Kind = kind,
			EntryId = entryId,
			RewardId = rewardId,
			Item = (portion ?? bankEntry.Item).Copy(),
			Remainder = remainder?.Copy()
		};
		bankEntry.ReservedBy = transfer2.Id;
		run.Transfers.Add(transfer2);
		return transfer2;
	}

	public static Transfer Commit(RunState run, long playerId, string transactionId)
	{
		Transfer transfer = Owned(run, playerId, transactionId);
		if (transfer.Phase == TransferPhase.Committed)
		{
			return transfer;
		}
		Expedition.Require(transfer.Phase == TransferPhase.Prepared, "⟦dr_error_049⟧");
		if (transfer.Kind == TransferKind.Ballista)
		{
			ArenaUpgrades.Commit(run, transfer);
		}
		else if (transfer.Kind != TransferKind.FortressPlace && transfer.Kind != TransferKind.FortressPack)
		{
			if (transfer.Kind == TransferKind.Shop)
			{
				ArenaShop.Credit(run, playerId, transfer.Id, transfer.ShopProduct, transfer.PurchasedItem);
			}
			else if (transfer.Kind == TransferKind.Deposit)
			{
				Expedition.Require(!run.Warehouse.Any((BankEntry x) => x.Id == transfer.EntryId), "⟦dr_error_050⟧");
				run.Warehouse.Add(new BankEntry
				{
					Id = transfer.EntryId,
					DepositedBy = playerId,
					Item = transfer.Item.Copy()
				});
			}
			else
			{
				List<BankEntry> list = Entries(run, playerId, transfer.RewardId);
				BankEntry bankEntry = list.FirstOrDefault((BankEntry x) => x.Id == transfer.EntryId);
				Expedition.Require(bankEntry != null && bankEntry.ReservedBy == transfer.Id, "⟦dr_error_051⟧");
				if (transfer.Remainder == null)
				{
					list.Remove(bankEntry);
				}
				else
				{
					bankEntry.Item = transfer.Remainder.Copy();
					bankEntry.ReservedBy = "";
				}
			}
		}
		transfer.Phase = TransferPhase.Committed;
		return transfer;
	}

	public static void CancelUnapplied(RunState run, long playerId, string transactionId)
	{
		Transfer transfer = Owned(run, playerId, transactionId);
		Expedition.Require(transfer.Phase != TransferPhase.Committed, "⟦dr_error_052⟧");
		if (transfer.Phase == TransferPhase.Cancelled)
		{
			return;
		}
		if (transfer.Kind != TransferKind.Deposit && transfer.Kind != TransferKind.Ballista && transfer.Kind != TransferKind.Shop && transfer.Kind != TransferKind.FortressPlace && transfer.Kind != TransferKind.FortressPack)
		{
			BankEntry bankEntry = Entries(run, playerId, transfer.RewardId).FirstOrDefault((BankEntry x) => x.Id == transfer.EntryId);
			Expedition.Require(bankEntry != null && bankEntry.ReservedBy == transfer.Id, "⟦dr_error_051⟧");
			bankEntry.ReservedBy = "";
		}
		transfer.Phase = TransferPhase.Cancelled;
	}

	public static void GrantReward(RunState run, long playerId, IEnumerable<ItemPayload> items)
	{
		Expedition.Require(run.Level == 10 && (run.Phase == RunPhase.Intermission || run.Phase == RunPhase.Complete), "⟦dr_error_053⟧");
		Expedition.Require(run.BattleRoster.Contains(playerId), "⟦dr_error_054⟧");
		string id = Expedition.RewardId(run, playerId);
		if (run.Rewards.Any((PersonalReward x) => x.Id == id))
		{
			return;
		}
		PersonalReward personalReward = new PersonalReward
		{
			Id = id,
			PlayerId = playerId,
			Stage = run.Stage,
			Attempt = run.Attempt,
			Difficulty = (run.RewardDifficultyRecorded ? run.RewardDifficulty : run.Difficulty),
			DifficultyRecorded = true
		};
		foreach (ItemPayload item in items)
		{
			item.Validate();
			personalReward.Items.Add(new BankEntry
			{
				Id = Guid.NewGuid().ToString("N"),
				DepositedBy = playerId,
				Item = item.Copy()
			});
		}
		run.Rewards.Add(personalReward);
	}

	private static List<BankEntry> Entries(RunState run, long playerId, string rewardId)
	{
		if (rewardId.Length == 0)
		{
			return run.Warehouse;
		}
		PersonalReward personalReward = run.Rewards.FirstOrDefault((PersonalReward x) => x.Id == rewardId && x.PlayerId == playerId);
		Expedition.Require(personalReward != null, "⟦dr_error_055⟧");
		return personalReward.Items;
	}

	private static Transfer Owned(RunState run, long playerId, string id)
	{
		Expedition.RequireMember(run, playerId);
		Transfer transfer = run.Transfers.FirstOrDefault((Transfer x) => x.Id == id);
		Expedition.Require(transfer != null && transfer.PlayerId == playerId, "⟦dr_error_056⟧");
		return transfer;
	}

	private static Transfer Existing(RunState run, long playerId, string id, TransferKind kind)
	{
		Expedition.Require(Guid.TryParseExact(id, "N", out var _), "⟦dr_error_057⟧");
		Transfer transfer = run.Transfers.FirstOrDefault((Transfer x) => x.Id == id);
		if (transfer != null)
		{
			Expedition.Require(transfer.PlayerId == playerId && transfer.Kind == kind, "⟦dr_error_058⟧");
		}
		return transfer;
	}
}
