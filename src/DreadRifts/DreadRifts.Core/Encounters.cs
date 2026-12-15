using System;
using System.Collections.Generic;

namespace DreadRifts.Core;

public static class Encounters
{
	public static bool UsesGrowingRounds(RunState run)
	{
		if (run.CombatRules >= 2)
		{
			if (run.Stage != 0)
			{
				return run.Stage == 1;
			}
			return true;
		}
		return false;
	}

	private static uint Next(ref uint state)
	{
		state ^= state << 13;
		state ^= state >> 17;
		state ^= state << 5;
		return state;
	}

	public static SpawnPlan[] Wave(RunState run, int wave)
	{
		Expedition.Require(run.Stage >= 0 && run.Stage < StageCatalog.Stages.Length, "⟦dr_error_027⟧");
		Expedition.Require(wave >= 1 && wave <= StageCatalog.Waves(run.Level), "⟦dr_error_028⟧");
		Expedition.Require(run.BattleRoster.Count > 0, "⟦dr_error_029⟧");
		StageDefinition stageDefinition = StageCatalog.Stages[run.Stage];
		bool flag = UsesGrowingRounds(run);
		int num = StageCatalog.EnemyBudget(run.Level, run.BattleRoster.Count, run.Difficulty);
		if (!flag)
		{
			num = Math.Max(1, (int)Math.Ceiling((double)((run.Level == 10) ? 8 : (4 + run.Level)) * ((run.Difficulty == Difficulty.Easy) ? 0.8 : ((double)((run.Difficulty == Difficulty.Infernal) ? 6 : 3))) * (1.0 + 0.6 * (double)(run.BattleRoster.Count - 1))));
		}
		int num2 = StageCatalog.Waves(run.Level);
		int num3 = num / num2 + ((wave <= num % num2) ? 1 : 0);
		int num4 = num / num2 * (wave - 1) + Math.Min(wave - 1, num % num2);
		int[] array = StageCatalog.EnemyLevels(run.Level, num, run.Seed ^ (run.Stage * 73856093) ^ (run.Level * 19349663) ^ (run.Attempt * 83492791));
		uint state = (uint)(run.Seed ^ (run.Stage * 73856093) ^ (run.Level * 19349663) ^ (run.Attempt * 83492791) ^ (int)(wave * 2654435761u));
		if (state == 0)
		{
			state = 1831565813u;
		}
		List<SpawnPlan> list = new List<SpawnPlan>();
		string text = run.Id + ":" + run.Stage + ":" + run.Level + ":" + run.Attempt + ":" + wave + ":";
		if (run.Level == 10 && wave == 1)
		{
			list.Add(new SpawnPlan
			{
				Id = text + "boss",
				Prefab = stageDefinition.BossPrefab,
				Boss = true
			});
		}
		for (int i = 0; i < num3; i++)
		{
			int num5 = ((run.Level == 10) ? 35 : Math.Max(0, (run.Level - 2) * 6));
			bool flag2;
			if (flag)
			{
				flag2 = Next(ref state) % 100 < num5 || (run.Level >= 7 && run.Level <= 9 && i == 0);
			}
			else if (run.Level >= 7 && run.Level <= 9)
			{
				flag2 = i == 0 || Next(ref state) % 3 == 0;
			}
			else
			{
				flag2 = ((run.Level > 3) ? (Next(ref state) % 5 == 0) : (wave == num2 && i == 0));
			}
			string[] array2 = (flag2 ? stageDefinition.Elites : stageDefinition.Enemies);
			string text2 = array2[Next(ref state) % (uint)array2.Length];
			if (run.Stage == 3 && run.Difficulty == Difficulty.Infernal && text2 == "Skeleton")
			{
				text2 = ((Next(ref state) % 2 == 0) ? "Hatchling" : "Fenring_Cultist");
			}
			if (run.Stage == 4 && run.Difficulty == Difficulty.Infernal && i % 12 == 0)
			{
				text2 = "Lox";
			}
			else if (run.Stage == 4 && run.Difficulty == Difficulty.Viking && i == num3 - 1 && Next(ref state) % 100 < 20)
			{
				text2 = "Lox";
			}
			list.Add(new SpawnPlan
			{
				Id = text + i,
				Prefab = text2,
				Elite = flag2,
				Level = (flag ? array[num4 + i] : ((!flag2) ? 1 : ((run.Level >= 7 && run.Difficulty == Difficulty.Infernal) ? 3 : 2)))
			});
		}
		return list.ToArray();
	}

	public static float AltarHealth(RunState run)
	{
		return (900f + (float)run.Stage * 500f) * (1f + 0.5f * (float)(run.BattleRoster.Count - 1));
	}

	public static float AltarHealthForParty(RunState run)
	{
		return (900f + (float)run.Stage * 500f) * (1f + 0.5f * (float)(run.Members.FindAll((Member x) => x.Present && x.Connected).Count - 1));
	}

	public static int MaterialRewardCount(RunState run, int materialIndex)
	{
		Expedition.Require(materialIndex >= 0 && materialIndex < StageCatalog.Stages[run.Stage].Materials.Length, "⟦dr_error_030⟧");
		return Math.Max(1, (int)Math.Round((float)((materialIndex == 2) ? 3 : 6) * StageCatalog.RewardFactor(run.RewardDifficultyRecorded ? run.RewardDifficulty : run.Difficulty)));
	}
}
