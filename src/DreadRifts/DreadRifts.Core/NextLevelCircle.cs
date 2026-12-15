
namespace DreadRifts.Core;

public static class NextLevelCircle
{
	public const float Radius = 3f;
	public const float ServerPositionTolerance = 0.75f;
	public static bool HasNext(RunState run)
	{
		if (run != null)
		{
			if (run.Level >= 10)
			{
				return run.Stage + 1 < StageCatalog.Stages.Length;
			}
			return true;
		}
		return false;
	}

	public static bool Available(RunState run)
	{
		if (HasNext(run) && run.Phase == RunPhase.Intermission && run.HasCheckpoint)
		{
			ArenaSite arenaSite = ArenaSites.Current(run);
			if (arenaSite != null && arenaSite.Ready)
			{
				return ArenaSites.Current(run).Id == run.ArenaId;
			}
		}
		return false;
	}

	public static string Encounter(RunState run)
	{
		return run.Id + ":" + run.Stage + ":" + run.Level + ":" + run.Attempt;
	}

	public static bool Contains(RunState run, Position position)
	{
		return Contains(run, position, 3f);
	}

	private static bool Contains(RunState run, Position position, float radius)
	{
		Position position2 = ArenaSites.Current(run)?.Altar;
		if (position2 == null || position == null)
		{
			return false;
		}
		float num = position.X - position2.X;
		float num2 = position.Y - position2.Y;
		float num3 = position.Z - position2.Z;
		if (num * num + num3 * num3 <= radius * radius && num2 >= -0.5f)
		{
			return num2 <= 2f;
		}
		return false;
	}

	public static void RequireEntry(RunState run, Member member, Position position, string encounter, bool nextWorldBossDefeated)
	{
		Expedition.Require(Available(run) && Encounter(run) == encounter, "⟦dr_text_000⟧");
		Expedition.Require(member != null && member.Present && member.Connected && !member.Dead, "⟦dr_text_001⟧");
		Expedition.Require(Contains(run, position, 3.75f), "⟦dr_text_002⟧");
		Expedition.Require((run.Level < 10) | nextWorldBossDefeated, "⟦dr_text_003⟧");
	}
}
