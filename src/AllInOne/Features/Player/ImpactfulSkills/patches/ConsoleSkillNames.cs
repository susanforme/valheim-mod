using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using Jotunn.Configs;

namespace ImpactfulSkills.patches;

internal static class ConsoleSkillNames
{
	[HarmonyPatch(typeof(Skills))]
	private static class ResolveConsoleSkillName
	{
		[HarmonyPatch("CheatRaiseSkill")]
		[HarmonyPrefix]
		[HarmonyPriority(800)]
		private static void RaiseSkill(ref string name)
		{
			SkillConfig skillConfig = Find(name);
			if (skillConfig != null)
			{
				name = skillConfig.Identifier;
			}
		}

		[HarmonyPatch("CheatResetSkill")]
		[HarmonyPrefix]
		[HarmonyPriority(800)]
		private static void ResetSkill(ref string name)
		{
			SkillConfig skillConfig = Find(name);
			if (skillConfig != null)
			{
				name = skillConfig.Identifier;
			}
		}
	}

	[HarmonyPatch(typeof(Terminal.ConsoleCommand), "GetTabOptions")]
	private static class OfferUnderscoredSkillNames
	{
		private static void Postfix(Terminal.ConsoleCommand __instance, List<string> __result)
		{
			if (__result == null || (__instance.Command != "raiseskill" && __instance.Command != "resetskill"))
			{
				return;
			}
			for (int i = 0; i < __result.Count; i++)
			{
				string text = __result[i];
				if (text != null && text.IndexOf(' ') >= 0 && Find(text) != null)
				{
					__result[i] = text.Replace(' ', '_');
				}
			}
		}
	}

	private const string TokenPrefix = "$skill_";

	private static readonly List<SkillConfig> skills = new List<SkillConfig>();

	internal static void Register(SkillConfig skill)
	{
		skills.Add(skill);
	}

	internal static SkillConfig Find(string name)
	{
		if (string.IsNullOrEmpty(name) || Localization.instance == null)
		{
			return null;
		}
		string text = Squash(name);
		if (text.Length == 0)
		{
			return null;
		}
		foreach (SkillConfig skill in skills)
		{
			if (SameName(text, Localization.instance.Localize(skill.Name)) || SameName(text, TokenName(skill)))
			{
				return skill;
			}
		}
		return null;
	}

	private static bool SameName(string squashed, string candidate)
	{
		return string.Equals(squashed, Squash(candidate), StringComparison.OrdinalIgnoreCase);
	}

	private static string TokenName(SkillConfig skill)
	{
		if (!skill.Name.StartsWith("$skill_", StringComparison.OrdinalIgnoreCase))
		{
			return skill.Name;
		}
		return skill.Name.Substring("$skill_".Length);
	}

	internal static string NameToken(Skills.SkillType skillType)
	{
		foreach (SkillConfig skill in skills)
		{
			if (skill.UID == skillType)
			{
				return skill.Name;
			}
		}
		return "$skill_" + skillType.ToString().ToLower();
	}

	private static string Squash(string name)
	{
		StringBuilder stringBuilder = new StringBuilder(name.Length);
		foreach (char c in name)
		{
			if (c != ' ' && c != '_')
			{
				stringBuilder.Append(c);
			}
		}
		return stringBuilder.ToString();
	}
}
