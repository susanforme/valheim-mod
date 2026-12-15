using System;
using System.Linq;

namespace DreadRifts.Core;

public static class ArenaUpgrades
{
	public const int Slots = 6;
	public const int Price = 100;
	public static bool ServicesOpen(RunState run)
	{
		if (run != null && run.HasCheckpoint)
		{
			if (run.Phase != RunPhase.Ready && run.Phase != RunPhase.Intermission && run.Phase != RunPhase.Complete)
			{
				return run.Phase == RunPhase.Failed;
			}
			return true;
		}
		return false;
	}

	public static bool Installed(RunState run, int slot)
	{
		if (slot >= 0 && slot < 6)
		{
			return (run.BallistaMask & (1 << slot)) != 0;
		}
		return false;
	}

	public static int ReservedMask(RunState run)
	{
		return run.Transfers.Where((Transfer t) => t.Kind == TransferKind.Ballista && t.Phase == TransferPhase.Prepared).Aggregate(0, (int mask, Transfer t) => mask | (1 << t.BallistaSlot));
	}

	public static Transfer Prepare(RunState run, long player, string id, int slot, long now)
	{
		Expedition.RequireMember(run, player);
		Expedition.Require(Guid.TryParseExact(id, "N", out var _) && slot >= 0 && slot < 6, "⟦dr_upgrade_invalid⟧");
		Transfer transfer = run.Transfers.FirstOrDefault((Transfer t) => t.Id == id);
		if (transfer != null)
		{
			Expedition.Require(transfer.PlayerId == player && transfer.Kind == TransferKind.Ballista && transfer.BallistaSlot == slot, "⟦dr_upgrade_invalid⟧");
			return transfer;
		}
		Expedition.Require(ServicesOpen(run), "⟦dr_services_closed⟧");
		Expedition.Require(!Installed(run, slot) && (ReservedMask(run) & (1 << slot)) == 0, "⟦dr_upgrade_taken⟧");
		Expedition.Require(!run.Transfers.Any((Transfer t) => t.PlayerId == player && t.Phase == TransferPhase.Prepared), "⟦dr_text_197⟧");
		Transfer transfer2 = new Transfer
		{
			Id = id,
			PlayerId = player,
			Kind = TransferKind.Ballista,
			BallistaSlot = slot,
			CreatedAtMs = now,
			Item = new ItemPayload
			{
				Prefab = "Coins",
				Quantity = 100
			}
		};
		run.Transfers.Add(transfer2);
		return transfer2;
	}

	internal static void Commit(RunState run, Transfer transfer)
	{
		Expedition.Require(!Installed(run, transfer.BallistaSlot), "⟦dr_upgrade_taken⟧");
		run.BallistaMask |= 1 << transfer.BallistaSlot;
	}
}
