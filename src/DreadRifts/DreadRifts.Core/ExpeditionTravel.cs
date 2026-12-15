using System;
using System.Collections.Generic;
using System.Linq;

namespace DreadRifts.Core;

public static class ExpeditionTravel
{
	public static void Migrate(RunState run)
	{
		if (run.ProgressVersion != 0)
		{
			return;
		}
		bool flag = run.Phase == RunPhase.Intermission || run.Phase == RunPhase.Complete || (run.Phase == RunPhase.Paused && run.PhaseBeforePause == RunPhase.Intermission);
		run.HighestClearedProgress = Math.Max((run.HighestCompletedStage + 1) * 10, Expedition.Progress(run.Stage, run.Level) - ((!flag) ? 1 : 0));
		if (run.WarehouseLocked)
		{
			run.HighestClearedProgress = Math.Max(run.HighestClearedProgress, Expedition.Progress(run.LockStage, run.LockLevel) - 1);
		}
		if (run.WarehouseLocked && !run.RecoveryProgressRecorded)
		{
			run.RecoveryProgress = Expedition.Progress(run.Stage, run.Level) - 1;
			run.RecoveryProgressRecorded = true;
		}
		if (!run.RewardDifficultyRecorded)
		{
			run.RewardDifficulty = run.Difficulty;
			run.RewardDifficultyRecorded = true;
		}
		foreach (PersonalReward item in run.Rewards.Where((PersonalReward x) => !x.DifficultyRecorded))
		{
			item.Difficulty = run.Difficulty;
			item.DifficultyRecorded = true;
		}
		run.Attempt = Math.Max(run.Attempt, run.Rewards.Select((PersonalReward x) => x.Attempt).DefaultIfEmpty(1).Max());
		run.ProgressVersion = 1;
	}

	public static void RecordClear(RunState run)
	{
		int num = Expedition.Progress(run.Stage, run.Level);
		run.HighestClearedProgress = Math.Max(run.HighestClearedProgress, num);
		if (run.WarehouseLocked && run.RecoveryProgressRecorded && num == run.RecoveryProgress + 1)
		{
			run.RecoveryProgress = num;
		}
	}

	public static bool CanSelect(RunState run, int stage, int level)
	{
		if (run != null && stage >= 0 && stage < StageCatalog.Stages.Length && level >= 1 && level <= 10)
		{
			return Expedition.Progress(stage, level) <= run.HighestClearedProgress + 1;
		}
		return false;
	}

	public static void Select(RunState run, int stage, int level)
	{
		Expedition.Require(!Expedition.IsCombat(run), "⟦dr_travel_combat⟧");
		Expedition.Require(CanSelect(run, stage, level), "⟦dr_travel_locked⟧");
		Expedition.Require(run.LootSettled, "⟦dr_text_093⟧");
		run.Stage = stage;
		run.Level = level;
		checked
		{
			run.Attempt++;
			run.Phase = RunPhase.Ready;
			run.PhaseBeforePause = RunPhase.Ready;
			run.HasCheckpoint = false;
			run.ArenaStatus = "";
			run.Enemies.Clear();
			run.BattleRoster.Clear();
			run.CurrentWave = (run.TotalWaves = 0);
			run.NextWaveAtMs = (run.PortalClockMs = (run.PortalClockAtMs = (run.CircleEndsAtMs = 0L)));
			run.CircleMessage = "";
			foreach (Member member in run.Members)
			{
				member.Ready = false;
			}
		}
	}

	public static void CaptureSpawns(RunState run)
	{
		foreach (IGrouping<int, EnemyRecord> item in from x in run.Enemies
			where x.SpawnLevel == 0
			group x by x.Wave)
		{
			Dictionary<string, SpawnPlan> dictionary = ((item.Key >= 1 && run.BattleRoster.Count > 0) ? Encounters.Wave(run, item.Key).ToDictionary((SpawnPlan x) => x.Id) : null);
			foreach (EnemyRecord item2 in item)
			{
				item2.SpawnLevel = ((dictionary == null || !dictionary.TryGetValue(item2.Id, out var value)) ? 1 : value.Level);
				item2.SpawnDifficulty = run.Difficulty;
			}
		}
	}

	public static void ChangeDifficulty(RunState run, Difficulty difficulty)
	{
		Expedition.Require(Enum.IsDefined(typeof(Difficulty), difficulty), "⟦dr_text_065⟧");
		CaptureSpawns(run);
		if (Expedition.IsCombat(run))
		{
			if (!run.RewardDifficultyRecorded)
			{
				run.RewardDifficulty = run.Difficulty;
			}
			run.RewardDifficulty = (Difficulty)Math.Min((int)run.RewardDifficulty, (int)difficulty);
			run.RewardDifficultyRecorded = true;
		}
		run.Difficulty = difficulty;
		run.CircleEndsAtMs = 0L;
		foreach (Member member in run.Members)
		{
			member.Ready = false;
		}
	}
}
