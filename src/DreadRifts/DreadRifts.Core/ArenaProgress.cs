using System;
using System.Linq;

namespace DreadRifts.Core;

public static class ArenaProgress
{
	public static readonly string[] Names = new string[4] { "⟦dr_perk_fury⟧", "⟦dr_perk_ward⟧", "⟦dr_perk_recovery⟧", "⟦dr_perk_endurance⟧" };
	public static readonly string[] Descriptions = new string[4] { "⟦dr_perk_fury_desc⟧", "⟦dr_perk_ward_desc⟧", "⟦dr_perk_recovery_desc⟧", "⟦dr_perk_endurance_desc⟧" };
	public static int Stacks(RunState run, long player, int perk)
	{
		if (run != null)
		{
			return Math.Min(5, Enumerable.Count(run.PerkChoices, (PerkChoice x) => x.PlayerId == player && x.Selected == perk));
		}
		return 0;
	}

	public static void Begin(RunState run)
	{
		run.Report = new BattleReport
		{
			Encounter = NextLevelCircle.Encounter(run),
			Stage = run.Stage,
			Level = run.Level,
			Scores = (from m in run.Members
				where run.BattleRoster.Contains(m.PlayerId)
				select new BattleScore
				{
					PlayerId = m.PlayerId,
					Name = m.Name
				}).ToList()
		};
	}

	public static BattleScore Score(RunState run, long player)
	{
		return run.Report?.Scores.FirstOrDefault((BattleScore x) => x.PlayerId == player);
	}

	public static void Finish(RunState run, bool victory)
	{
		if (run.Report == null || run.Report.Finished)
		{
			return;
		}
		run.Report.Finished = true;
		run.Report.Victory = victory;
		if (!victory)
		{
			run.PerkChoices.Clear();
			return;
		}
		foreach (long player in run.BattleRoster)
		{
			if (run.PerkChoices.Any((PerkChoice perkChoice) => perkChoice.PlayerId == player && perkChoice.Encounter == run.Report.Encounter))
			{
				continue;
			}
			int num = 17;
			string text = run.Report.Encounter + ":" + player;
			foreach (char c in text)
			{
				num = num * 31 + c;
			}
			Random random = new Random(num);
			if (!Enumerable.Range(0, Names.Length).All((int i) => Stacks(run, player, i) >= 5))
			{
				run.PerkChoices.Add(new PerkChoice
				{
					Encounter = run.Report.Encounter,
					PlayerId = player,
					Options = (from _ in Enumerable.Range(0, Names.Length)
						where Stacks(run, player, _) < 5
						orderby random.Next()
						select _).Take(3).ToArray()
				});
			}
		}
	}

	public static void Choose(RunState run, long player, string encounter, int perk)
	{
		Expedition.Require(ArenaUpgrades.ServicesOpen(run), "⟦dr_services_closed⟧");
		Member member = Expedition.RequireMember(run, player);
		Expedition.Require(member.Present && member.Connected && !member.Dead, "⟦dr_text_054⟧");
		PerkChoice perkChoice = run.PerkChoices.FirstOrDefault((PerkChoice c) => c.PlayerId == player && c.Encounter == encounter);
		Expedition.Require(perkChoice != null && perkChoice.Options.Contains(perk) && (perkChoice.Selected == -1 || perkChoice.Selected == perk), "⟦dr_choice_invalid⟧");
		Expedition.Require(perkChoice.Selected == perk || Stacks(run, player, perk) < 5, "⟦dr_perk_maxed⟧");
		perkChoice.Selected = perk;
	}
}
