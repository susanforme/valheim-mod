using System;
using System.Collections.Generic;
using System.Linq;

namespace DreadRifts.Core;

public static class RoundLoot
{
	public static bool Record(RunState run, string id, string encounter, Position origin, ItemPayload payload)
	{
		Expedition.Require(Guid.TryParseExact(id, "N", out var _), "⟦dr_error_022⟧");
		payload.Validate();
		ArenaLootEntry arenaLootEntry = run.ArenaLoot.FirstOrDefault((ArenaLootEntry x) => x.Id == id);
		if (arenaLootEntry != null)
		{
			Expedition.Require(arenaLootEntry.Encounter == encounter && arenaLootEntry.Item.Data == payload.Data && arenaLootEntry.Item.Fingerprint == payload.Fingerprint && arenaLootEntry.Item.Quantity == payload.Quantity && arenaLootEntry.Item.Prefab == payload.Prefab, "⟦dr_error_023⟧");
			return false;
		}
		Expedition.Require(encounter == NextLevelCircle.Encounter(run) || run.ClearedLootRounds.Contains(encounter) || run.LootSources.Any((string x) => x.StartsWith(encounter + "|", StringComparison.Ordinal)), "⟦dr_error_024⟧");
		run.ArenaLoot.Add(new ArenaLootEntry
		{
			Id = id,
			Encounter = encounter,
			Origin = origin.Copy(),
			Item = payload.Copy()
		});
		return true;
	}

	public static int StoreAfterVictory(RunState run)
	{
		Expedition.Require(run.Phase == RunPhase.Intermission || run.Phase == RunPhase.Complete || (run.Phase == RunPhase.Paused && run.PhaseBeforePause == RunPhase.Intermission), "⟦dr_error_025⟧");
		return StorePending(run);
	}

	public static int StorePending(RunState run)
	{
		return StorePending(run, run.ArenaLoot);
	}

	public static int StorePending(RunState run, IEnumerable<ArenaLootEntry> pending)
	{
		int num = 0;
		foreach (ArenaLootEntry item in pending.Where((ArenaLootEntry x) => !x.Stored))
		{
			string bankId = "arena-loot:" + item.Id;
			Expedition.Require(!run.Warehouse.Any((BankEntry x) => x.Id == bankId), "⟦dr_error_026⟧");
			run.Warehouse.Add(new BankEntry
			{
				Id = bankId,
				Item = item.Item.Copy()
			});
			item.Stored = true;
			num = checked(num + item.Item.Quantity);
		}
		return num;
	}
}
