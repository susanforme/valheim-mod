using BalrondExtraSkills.Compatibility;
using HarmonyLib;

namespace BalrondExtraSkills;

[HarmonyPatch(typeof(Console), "Awake")]
internal static class BesConsoleCommands
{
	private static bool s_registered;

	[HarmonyPostfix]
	private static void Postfix()
	{
		if (!s_registered)
		{
			s_registered = true;
			new Terminal.ConsoleCommand("bes.totallevel", BesLocalization.Text("$tag_bes_console_totallevel_description"), (Terminal.ConsoleEvent)TotalLevel, false, false, false, false, false, false, (Terminal.ConsoleOptionsFetcher)null, false, false, false);
			new Terminal.ConsoleCommand("bes.skillinfo", BesLocalization.Text("$tag_bes_console_skillinfo_description"), (Terminal.ConsoleEvent)SkillInfo, false, false, false, false, false, false, (Terminal.ConsoleOptionsFetcher)null, false, false, false);
			new Terminal.ConsoleCommand("bes.compat", BesLocalization.Text("$tag_bes_console_compat_description"), (Terminal.ConsoleEvent)Compat, false, false, false, false, false, false, (Terminal.ConsoleOptionsFetcher)null, false, false, false);
		}
	}

	private static void TotalLevel(Terminal.ConsoleEventArgs args)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			Print(args, BesLocalization.Text("$tag_bes_console_no_local_player"));
			return;
		}
		TotalLevelSnapshot totalLevelSnapshot = TotalLevelService.Get(localPlayer);
		Print(args, BesLocalization.Format("$tag_bes_console_totallevel_line", totalLevelSnapshot.SkillsReworkedPrimary ? BesLocalization.Text("$tag_bes_progression_skillsreworked") : BesLocalization.Text("$tag_bes_progression_native"), totalLevelSnapshot.ContinuousLevel.ToString("0.000"), totalLevelSnapshot.WholeLevel, (totalLevelSnapshot.Progress01 * 100f).ToString("0.0"), totalLevelSnapshot.SkillCount));
		if (totalLevelSnapshot.SkillsReworkedPrimary)
		{
			Print(args, BesLocalization.Format("$tag_bes_console_secondary_average", totalLevelSnapshot.SecondarySkillAverage.ToString("0.000")));
		}
	}

	private static void SkillInfo(Terminal.ConsoleEventArgs args)
	{
		if (args.Length < 2)
		{
			Print(args, BesLocalization.Text("$tag_bes_console_skillinfo_usage"));
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			Print(args, BesLocalization.Text("$tag_bes_console_no_local_player"));
			return;
		}
		if (!TryResolve(args[1], out var type))
		{
			Print(args, BesLocalization.Format("$tag_bes_console_unknown_skill", args[1]));
			return;
		}
		if (BalrondSkillSystem.IsCustomSkill(type) && !BalrondSkillSystem.IsSkillEnabled(type))
		{
			string text = type.ToString();
			if (BalrondSkillSystem.TryGetCustomSkill(type, out var skill) && skill != null)
			{
				text = skill.LocalizedName;
			}
			Print(args, BesLocalization.Format("$tag_bes_console_skill_disabled_with_id", text, (int)type));
			return;
		}
		Skills skills = localPlayer.GetSkills();
		Skills.Skill skill2 = ((skills != null) ? skills.GetSkill(type) : null);
		if (skill2 == null)
		{
			Print(args, BesLocalization.Format("$tag_bes_console_skill_unavailable", type));
			return;
		}
		float num = 0f;
		try
		{
			num = skill2.GetLevelPercentage();
		}
		catch
		{
		}
		int unlockedFloor = SkillFloorSystem.GetUnlockedFloor(localPlayer, type);
		bool flag = SkillsReworkedCompat.IsManaged(type);
		float level = SkillRuntime.GetLevel(localPlayer, type);
		string text2 = type.ToString();
		if (BalrondSkillSystem.TryGetCustomSkill(type, out var skill3) && skill3 != null)
		{
			text2 = skill3.LocalizedName;
		}
		Print(args, BesLocalization.Format("$tag_bes_console_skillinfo_line", text2, (int)type, skill2.m_level.ToString("0.###"), level.ToString("0.###"), (num * 100f).ToString("0.0"), unlockedFloor, flag, flag ? SkillsReworkedCompat.GetAttributeName(type) : BesLocalization.Text("$tag_bes_not_applicable"), SkillRuntime.SignedFactor(localPlayer, type).ToString("0.###")));
	}

	private static void Compat(Terminal.ConsoleEventArgs args)
	{
		Print(args, BesLocalization.Format("$tag_bes_console_compat_line", ModPresenceCompat.IsBaoActive, ModPresenceCompat.IsMonsterMayhemActive, SkillsReworkedCompat.IsActive, SkillsReworkedCompat.Version, ModPresenceCompat.IsDualMasteryActive, ModPresenceCompat.IsBetterArcheryActive, OdinHorseCompat.IsActive, OdinHorseCompat.Version, OdinHorseCompat.BindingStatus, ModPresenceCompat.IsWindstrideBowAnimationsActive, NegativeSkillsCompat.IsActive, 16050, SkillsReworkedCompat.BindingStatus, "0.4.6"));
	}

	private static bool TryResolve(string raw, out Skills.SkillType type)
	{
		return BalrondSkillSystem.TryResolveSkillIdentifier(raw, out type);
	}

	private static void Print(Terminal.ConsoleEventArgs args, string text)
	{
		if (args != null && args.Context != null)
		{
			args.Context.AddString(text);
		}
		else if (Console.instance != null)
		{
			Console.instance.Print(text);
		}
	}
}
