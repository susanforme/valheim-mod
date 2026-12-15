using System.Linq;

namespace DreadRifts.Core;

public static class ActorLifecycle
{
	public static string ExpectedPrefab(RunState run, EnemyRecord actor)
	{
		if (!actor.Boss)
		{
			return actor.Prefab;
		}
		return StageCatalog.Stages[run.Stage].BossPhases[actor.PhaseIndex];
	}

	public static bool Bind(RunState run, string actorId, int phaseIndex, string prefab, string networkId)
	{
		Expedition.Require(Expedition.IsCombat(run), "⟦dr_error_059⟧");
		EnemyRecord enemyRecord = run.Enemies.FirstOrDefault((EnemyRecord x) => x.Id == actorId);
		Expedition.Require(enemyRecord != null && !enemyRecord.Dead, "⟦dr_error_060⟧");
		Expedition.Require(enemyRecord.PhaseIndex == phaseIndex && ExpectedPrefab(run, enemyRecord) == prefab, "⟦dr_error_061⟧");
		Expedition.Require(!string.IsNullOrWhiteSpace(networkId), "⟦dr_error_062⟧");
		if (enemyRecord.NetworkId.Length != 0)
		{
			Expedition.Require(enemyRecord.NetworkId == networkId, "⟦dr_error_063⟧");
			return false;
		}
		enemyRecord.NetworkId = networkId;
		if (enemyRecord.PortalIndex >= 0)
		{
			enemyRecord.PortalReleased = true;
		}
		enemyRecord.AwaitingNextPhase = false;
		return true;
	}

	public static ActorDeathResult Died(RunState run, string actorId, int phaseIndex, string networkId)
	{
		if (!Expedition.IsCombat(run))
		{
			return ActorDeathResult.Ignored;
		}
		EnemyRecord enemyRecord = run.Enemies.FirstOrDefault((EnemyRecord x) => x.Id == actorId);
		if (enemyRecord == null || enemyRecord.Dead || enemyRecord.AwaitingNextPhase || enemyRecord.PhaseIndex != phaseIndex || enemyRecord.NetworkId.Length == 0 || enemyRecord.NetworkId != networkId)
		{
			return ActorDeathResult.Ignored;
		}
		if (enemyRecord.Boss && phaseIndex + 1 < StageCatalog.Stages[run.Stage].BossPhases.Length)
		{
			enemyRecord.PhaseIndex++;
			enemyRecord.AwaitingNextPhase = true;
			enemyRecord.NetworkId = "";
			return ActorDeathResult.AwaitingNextPhase;
		}
		if (!Expedition.RecordEnemyDeath(run, enemyRecord.Id))
		{
			return ActorDeathResult.Ignored;
		}
		return ActorDeathResult.Defeated;
	}
}
