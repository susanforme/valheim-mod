using System;
using System.Linq;

namespace DreadRifts.Core;

public static class PortalWaves
{
	public const int PortalCount = 12;
	public const int GroupSize = 3;
	public const long WarningMs = 2000L;
	public const long MemberGapMs = 800L;
	public const long GroupDurationMs = 4800L;
	public static bool Pending(EnemyRecord actor)
	{
		if (!actor.Dead && actor.PortalIndex >= 0 && !actor.PortalReleased)
		{
			return actor.PhaseIndex == 0;
		}
		return false;
	}

	public static long Gap(EnemyRecord actor)
	{
		if (actor.PortalGapMs <= 0)
		{
			return 800L;
		}
		return actor.PortalGapMs;
	}

	public static long Duration(EnemyRecord actor)
	{
		return 2000 + 2 * Gap(actor) + 1200;
	}

	public static long ReleaseAt(EnemyRecord actor)
	{
		return actor.PortalOpensAtMs + 2000 + actor.PortalSlot * Gap(actor);
	}

	public static void Plan(RunState run, int wave)
	{
		Expedition.Require(run.Phase == RunPhase.Combat && wave == run.CurrentWave + 1, "⟦dr_error_039⟧");
		Expedition.Require(run.NextPortal >= 0 && run.NextPortal < 12, "⟦dr_error_040⟧");
		Expedition.Require(run.Enemies.All((EnemyRecord x) => x.Dead), "⟦dr_error_041⟧");
		if (run.NextPortal == 11)
		{
			run.NextPortal = 0;
		}
		SpawnPlan[] array = Encounters.Wave(run, wave);
		long num = run.PortalClockMs;
		int num2 = 0;
		int num3 = ((!Encounters.UsesGrowingRounds(run)) ? 800 : Math.Max(350, 800 - 60 * (run.Level - 1)));
		long num4 = 2000L + (long)(2 * num3) + 1200;
		SpawnPlan[] array2 = array;
		foreach (SpawnPlan spawnPlan in array2)
		{
			if (spawnPlan.Boss && num2 != 0)
			{
				num += num4;
				AdvancePortal(run);
				num2 = 0;
			}
			run.Enemies.Add(new EnemyRecord
			{
				Id = spawnPlan.Id,
				Prefab = spawnPlan.Prefab,
				Boss = spawnPlan.Boss,
				Wave = wave,
				SpawnLevel = spawnPlan.Level,
				SpawnDifficulty = run.Difficulty,
				PortalIndex = run.NextPortal,
				PortalSlot = num2,
				PortalOpensAtMs = num,
				PortalGapMs = num3
			});
			num2++;
			if (spawnPlan.Boss || num2 == 3)
			{
				num += num4;
				AdvancePortal(run);
				num2 = 0;
			}
		}
		if (num2 > 0)
		{
			AdvancePortal(run);
		}
		run.CurrentWave = wave;
	}

	private static void AdvancePortal(RunState run)
	{
		run.NextPortal = (run.NextPortal + 1) % 11;
	}

	public static void Advance(RunState run, long elapsedMs)
	{
		if (run.Phase == RunPhase.Combat && run.HasCheckpoint && run.Members.Any((Member m) => m.Connected && m.Present))
		{
			long val = run.PortalClockMs + Math.Max(0L, Math.Min(250L, elapsedMs));
			long val2 = run.Enemies.Where(Pending).Select(ReleaseAt).DefaultIfEmpty(long.MaxValue)
				.Min();
			run.PortalClockMs = Math.Max(run.PortalClockMs, Math.Min(val, val2));
		}
	}

	public static EnemyRecord Due(RunState run)
	{
		if (run.Phase == RunPhase.Combat)
		{
			return run.Enemies.Where((EnemyRecord a) => Pending(a) && ReleaseAt(a) <= run.PortalClockMs).OrderBy(ReleaseAt).ThenBy((EnemyRecord a) => a.Id, StringComparer.Ordinal)
				.FirstOrDefault();
		}
		return null;
	}

	public static void RequeueMissing(RunState run, EnemyRecord actor)
	{
		Expedition.Require(actor.PortalIndex >= 0 && actor.PhaseIndex == 0 && actor.PortalReleased && !actor.Dead, "⟦dr_error_042⟧");
		long val = (from a in run.Enemies.Where(Pending)
			select a.PortalOpensAtMs + Duration(a)).DefaultIfEmpty(run.PortalClockMs).Max();
		actor.NetworkId = "";
		actor.PortalReleased = false;
		actor.PortalSlot = 0;
		actor.PortalOpensAtMs = Math.Max(run.PortalClockMs, val);
	}

	public static long PredictClock(RunState run, long serverNowMs)
	{
		if (run.Phase != RunPhase.Combat)
		{
			return run.PortalClockMs;
		}
		long num = Math.Max(0L, Math.Min(1000L, serverNowMs - run.PortalClockAtMs));
		long val = run.Enemies.Where(Pending).Select(ReleaseAt).DefaultIfEmpty(long.MaxValue)
			.Min();
		return Math.Max(run.PortalClockMs, Math.Min(run.PortalClockMs + num, val));
	}

	public static EnemyRecord ActiveGroup(RunState run, long clockMs)
	{
		if (run.Phase == RunPhase.Combat)
		{
			return (from a in run.Enemies
				where a.Wave == run.CurrentWave && a.PortalIndex >= 0 && clockMs >= a.PortalOpensAtMs && clockMs < a.PortalOpensAtMs + Duration(a)
				orderby a.PortalOpensAtMs descending
				select a).FirstOrDefault();
		}
		return null;
	}
}
