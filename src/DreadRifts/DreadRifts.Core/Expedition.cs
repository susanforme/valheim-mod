using System;
using System.Linq;

namespace DreadRifts.Core;

public static class Expedition
{
	public const int LevelsPerStage = 10;
	public const long RespawnDelayMs = 60000L;
	public static bool IsCombat(RunState run)
	{
		if (run.Phase != RunPhase.Combat)
		{
			if (run.Phase == RunPhase.Paused)
			{
				return run.PhaseBeforePause == RunPhase.Combat;
			}
			return false;
		}
		return true;
	}

	public static ObjectiveKind Objective(int level)
	{
		Require(level >= 1 && level <= 10, "⟦dr_error_064⟧");
		switch (level)
		{
		default:
			return ObjectiveKind.Clear;
		case 4:
		case 5:
		case 6:
			return ObjectiveKind.Defend;
		case 10:
			return ObjectiveKind.Boss;
		}
	}

	public static RunState Create(string gateId, Difficulty difficulty)
	{
		Require(Enum.IsDefined(typeof(Difficulty), difficulty), "⟦dr_error_065⟧");
		Guid guid = Guid.NewGuid();
		return new RunState
		{
			Id = guid.ToString("N"),
			GateId = gateId,
			Difficulty = difficulty,
			Seed = BitConverter.ToInt32(guid.ToByteArray(), 0),
			Phase = RunPhase.Ready,
			CombatRules = 2,
			ProgressVersion = 1
		};
	}

	public static Member Join(RunState run, long playerId, string name, Position returnPosition)
	{
		Require(playerId != 0, "⟦dr_error_066⟧");
		Member member = run.Members.FirstOrDefault((Member x) => x.PlayerId == playerId);
		if (member == null)
		{
			Require(!IsCombat(run), "⟦dr_error_067⟧");
			member = new Member
			{
				PlayerId = playerId,
				Name = name,
				ReturnPosition = returnPosition.Copy()
			};
			run.Members.Add(member);
		}
		member.Connected = true;
		member.Present = true;
		if (run.Phase == RunPhase.Paused)
		{
			run.Phase = run.PhaseBeforePause;
		}
		return member;
	}

	public static Member RequireMember(RunState run, long id)
	{
		Member member = run.Members.FirstOrDefault((Member x) => x.PlayerId == id);
		Require(member != null, "⟦dr_error_068⟧");
		return member;
	}

	public static void Disconnect(RunState run, long playerId)
	{
		Member member = RequireMember(run, playerId);
		member.Connected = false;
		member.Ready = false;
		if (!run.Members.Any((Member x) => x.Connected && x.Present) && run.Phase != RunPhase.Paused && run.Phase != RunPhase.Complete)
		{
			run.PhaseBeforePause = run.Phase;
			run.Phase = RunPhase.Paused;
		}
	}

	public static void Leave(RunState run, long playerId)
	{
		Require(!IsCombat(run), "⟦dr_error_069⟧");
		Member member = RequireMember(run, playerId);
		member.Present = false;
		member.Ready = false;
		if (!run.Members.Any((Member x) => x.Connected && x.Present) && run.Phase != RunPhase.Paused && run.Phase != RunPhase.Complete)
		{
			run.PhaseBeforePause = run.Phase;
			run.Phase = RunPhase.Paused;
		}
	}

	public static void SetCheckpoint(RunState run, string arenaId, Position checkpoint)
	{
		Require(!IsCombat(run), "⟦dr_error_070⟧");
		Require(Finite(checkpoint.X) && Finite(checkpoint.Y) && Finite(checkpoint.Z), "⟦dr_error_071⟧");
		run.ArenaId = arenaId;
		run.Checkpoint = checkpoint.Copy();
		run.HasCheckpoint = true;
		if (run.Phase == RunPhase.Ready || run.Phase == RunPhase.Failed)
		{
			TryUnlockWarehouse(run);
		}
	}

	public static void Begin(RunState run, bool worldBossDefeated, long nowMs, int totalWaves, float altarHealth)
	{
		Require(run.Phase == RunPhase.Ready || run.Phase == RunPhase.Failed, "⟦dr_error_072⟧");
		Require(worldBossDefeated, "⟦dr_error_073⟧");
		Require(run.HasCheckpoint, "⟦dr_error_074⟧");
		Member[] array = run.Members.Where((Member x) => x.Present && x.Connected).ToArray();
		Require(array.Length != 0 && array.All((Member x) => x.Ready && !x.Dead), "⟦dr_error_075⟧");
		Require(totalWaves > 0, "⟦dr_error_076⟧");
		run.BattleRoster = array.Select((Member x) => x.PlayerId).ToList();
		run.CombatRules = 2;
		run.RewardDifficulty = run.Difficulty;
		run.RewardDifficultyRecorded = true;
		run.Enemies.Clear();
		run.PortalClockMs = 0L;
		run.PortalClockAtMs = 0L;
		run.CurrentWave = 0;
		run.TotalWaves = totalWaves;
		run.AltarHealth = (run.AltarMaxHealth = altarHealth);
		run.NextWaveAtMs = nowMs;
		run.StartedAtMs = nowMs;
		run.Phase = RunPhase.Combat;
		ArenaProgress.Begin(run);
		Member[] array2 = array;
		for (int num = 0; num < array2.Length; num++)
		{
			array2[num].Ready = false;
		}
		TryUnlockWarehouse(run);
	}

	public static bool RecordDeath(RunState run, long playerId, long nowMs)
	{
		Member member = RequireMember(run, playerId);
		if (member.Dead)
		{
			return false;
		}
		Require(member.Present, "⟦dr_error_077⟧");
		member.Dead = true;
		member.DeathSerial = nowMs;
		BattleScore battleScore = ArenaProgress.Score(run, playerId);
		if (battleScore != null)
		{
			battleScore.Deaths++;
		}
		member.Ready = false;
		member.RespawnAtMs = checked(nowMs + 60000);
		if (run.Phase == RunPhase.Combat)
		{
			Member[] array = run.Members.Where((Member x) => run.BattleRoster.Contains(x.PlayerId) && x.Present).ToArray();
			if (array.Length != 0 && array.All((Member x) => x.Dead))
			{
				Fail(run);
			}
		}
		return true;
	}

	public static void ReleaseRespawnsAfterWave(RunState run)
	{
		Require(run.Phase == RunPhase.Combat && run.CurrentWave > 0 && run.Enemies.Count > 0 && run.Enemies.All((EnemyRecord x) => x.Dead), "⟦dr_error_078⟧");
		if (!run.Members.Any((Member x) => run.BattleRoster.Contains(x.PlayerId) && x.Present && x.Connected && !x.Dead))
		{
			return;
		}
		foreach (Member item in run.Members.Where((Member x) => x.Present && x.Dead && run.BattleRoster.Contains(x.PlayerId)))
		{
			item.RespawnAtMs = 0L;
		}
	}

	public static bool CanRespawn(RunState run, long playerId, long nowMs)
	{
		Member member = RequireMember(run, playerId);
		if (member.Dead && member.Connected && member.Present && nowMs >= member.RespawnAtMs)
		{
			return run.HasCheckpoint;
		}
		return false;
	}

	public static void ConfirmRespawn(RunState run, long playerId, long nowMs)
	{
		Require(CanRespawn(run, playerId, nowMs), "⟦dr_error_079⟧");
		Member member = RequireMember(run, playerId);
		member.Dead = false;
		member.RespawnAtMs = 0L;
	}

	public static void Fail(RunState run)
	{
		Require(run.Phase == RunPhase.Combat, "⟦dr_error_080⟧");
		ArenaProgress.Finish(run, victory: false);
		int num = Progress(run.Stage, run.Level);
		if (!run.WarehouseLocked || num > Progress(run.LockStage, run.LockLevel))
		{
			run.LockStage = run.Stage;
			run.LockLevel = run.Level;
		}
		run.WarehouseLocked = true;
		run.RecoveryProgress = run.Stage * 10;
		run.RecoveryProgressRecorded = true;
		run.Level = 1;
		run.Attempt++;
		run.CurrentWave = 0;
		run.Enemies.Clear();
		run.Phase = RunPhase.Failed;
		run.HasCheckpoint = false;
		foreach (Member member in run.Members)
		{
			member.Ready = false;
		}
	}

	public static bool RecordEnemyDeath(RunState run, string enemyId)
	{
		EnemyRecord enemyRecord = run.Enemies.FirstOrDefault((EnemyRecord x) => x.Id == enemyId);
		if (enemyRecord == null || enemyRecord.Dead || (run.Phase != RunPhase.Combat && (run.Phase != RunPhase.Paused || run.PhaseBeforePause != RunPhase.Combat)))
		{
			return false;
		}
		if (enemyRecord.AwaitingNextPhase || (enemyRecord.Boss && enemyRecord.PhaseIndex + 1 < StageCatalog.Stages[run.Stage].BossPhases.Length))
		{
			return false;
		}
		enemyRecord.Dead = true;
		BattleScore battleScore = ArenaProgress.Score(run, enemyRecord.LastAttacker);
		if (battleScore != null)
		{
			battleScore.Kills++;
		}
		string item = NextLevelCircle.Encounter(run) + "|" + enemyRecord.Id;
		if (!run.LootSources.Contains(item))
		{
			run.LootSources.Add(item);
		}
		return true;
	}

	public static void CompleteLevel(RunState run)
	{
		Require(run.Phase == RunPhase.Combat, "⟦dr_error_081⟧");
		Require(run.CurrentWave >= run.TotalWaves && run.Enemies.Count > 0 && run.Enemies.All((EnemyRecord x) => x.Dead), "⟦dr_error_082⟧");
		Require(Objective(run.Level) != ObjectiveKind.Defend || run.AltarHealth > 0f, "⟦dr_error_083⟧");
		run.Phase = RunPhase.Intermission;
		ArenaProgress.Finish(run, victory: true);
		ExpeditionTravel.RecordClear(run);
		if (run.Level == 10)
		{
			run.HighestCompletedStage = Math.Max(run.HighestCompletedStage, run.Stage);
		}
		foreach (Member member in run.Members)
		{
			member.Ready = false;
		}
	}

	public static bool Advance(RunState run, int stageCount, bool nextWorldBossDefeated)
	{
		Require(run.Phase == RunPhase.Intermission, "⟦dr_error_084⟧");
		if (run.Level == 10 && run.Stage + 1 == stageCount)
		{
			run.Phase = RunPhase.Complete;
			return false;
		}
		if (run.Level == 10)
		{
			Require(nextWorldBossDefeated, "⟦dr_error_085⟧");
			run.Stage++;
			run.Level = 1;
			checked
			{
				run.Attempt++;
			}
		}
		else
		{
			run.Level++;
		}
		run.Phase = RunPhase.Ready;
		run.HasCheckpoint = false;
		run.Enemies.Clear();
		run.CurrentWave = 0;
		return true;
	}

	public static void RequireWarehouseAccess(RunState run, long playerId, bool withdraw)
	{
		RequireMember(run, playerId);
		Require(run.Phase != RunPhase.Combat && (run.Phase != RunPhase.Paused || run.PhaseBeforePause != RunPhase.Combat), "⟦dr_error_086⟧");
		Require(!withdraw || !run.WarehouseLocked, WarehouseLockMessage(run));
	}

	public static string WarehouseLockMessage(RunState run)
	{
		return "⟦dr_text_004⟧" + run.LockLevel + "⟦dr_text_005⟧" + StageCatalog.Stages[Math.Max(0, Math.Min(run.LockStage, StageCatalog.Stages.Length - 1))].NameRu + "⟦dr_text_006⟧";
	}

	public static int Progress(int stage, int level)
	{
		return checked(stage * 10 + level);
	}

	public static string RewardId(RunState run, long playerId)
	{
		return run.Id + ":" + run.Stage + ":" + run.Attempt + ":" + playerId;
	}

	public static void Require(bool value, string message)
	{
		if (!value)
		{
			throw new InvalidOperationException(message);
		}
	}

	private static bool Finite(float value)
	{
		if (!float.IsNaN(value))
		{
			return !float.IsInfinity(value);
		}
		return false;
	}

	private static void TryUnlockWarehouse(RunState run)
	{
		if (run.WarehouseLocked && Progress(run.Stage, run.Level) >= Progress(run.LockStage, run.LockLevel) && (!run.RecoveryProgressRecorded || run.RecoveryProgress >= Progress(run.LockStage, run.LockLevel) - 1))
		{
			run.WarehouseLocked = false;
		}
	}
}
