using System.Collections.Generic;
using HarmonyLib;

namespace ImpactfulSkills.patches;

internal static class DisabledSkills
{
	[HarmonyPatch(typeof(SkillsDialog), "Setup")]
	private static class HideDisabledSkillsInPanel
	{
		private static void Prefix()
		{
			buildingSkillsPanel = true;
		}

		private static void Finalizer()
		{
			buildingSkillsPanel = false;
		}
	}

	[HarmonyPatch(typeof(Skills), "GetSkillList")]
	private static class LeaveHiddenSkillsOffTheList
	{
		private static void Postfix(List<Skills.Skill> __result)
		{
			if (buildingSkillsPanel)
			{
				__result?.RemoveAll((Skills.Skill skill) => skill?.m_info != null && IsHidden(skill.m_info.m_skill));
			}
		}
	}

	[HarmonyPatch(typeof(Skills), "GetTotalSkill")]
	private static class LeaveHiddenSkillsOutOfTheTotal
	{
		private static void Postfix(Skills __instance, ref float __result)
		{
			if (!buildingSkillsPanel)
			{
				return;
			}
			foreach (KeyValuePair<Skills.SkillType, Skills.Skill> skillDatum in __instance.m_skillData)
			{
				if (IsHidden(skillDatum.Key))
				{
					__result -= skillDatum.Value.m_level;
				}
			}
		}
	}

	[HarmonyPatch(typeof(Skills), "RaiseSkill")]
	private static class HiddenSkillsGainNoXP
	{
		[HarmonyPriority(800)]
		private static bool Prefix(Skills.SkillType skillType)
		{
			return !IsHidden(skillType);
		}
	}

	private class FrozenSkill
	{
		public Skills.Skill Skill;

		public float Level;

		public float Accumulator;
	}

	[HarmonyPatch(typeof(Skills), "LowerAllSkills")]
	private static class HiddenSkillsKeepTheirLevelOnDeath
	{
		private static void Prefix(Skills __instance, out List<FrozenSkill> __state)
		{
			__state = new List<FrozenSkill>();
			foreach (KeyValuePair<Skills.SkillType, Skills.Skill> skillDatum in __instance.m_skillData)
			{
				if (IsHidden(skillDatum.Key))
				{
					__state.Add(new FrozenSkill
					{
						Skill = skillDatum.Value,
						Level = skillDatum.Value.m_level,
						Accumulator = skillDatum.Value.m_accumulator
					});
				}
			}
		}

		private static void Postfix(List<FrozenSkill> __state)
		{
			foreach (FrozenSkill item in __state)
			{
				item.Skill.m_level = item.Level;
				item.Skill.m_accumulator = item.Accumulator;
			}
		}
	}

	private static bool buildingSkillsPanel;

	internal static bool IsHidden(Skills.SkillType skill)
	{
		if (skill == Skills.SkillType.None)
		{
			return false;
		}
		if (skill == AnimalWhisper.AnimalHandling)
		{
			return !ValConfig.EnableAnimalWhisper.Value;
		}
		if (skill == Voyaging.VoyagingSkill)
		{
			return !ValConfig.EnableVoyager.Value;
		}
		if (skill == Hauling.HaulingSkill)
		{
			return !ValConfig.EnableHauling.Value;
		}
		if (skill == Forging.ForgingSkill)
		{
			return !ValConfig.EnableForging.Value;
		}
		return false;
	}
}
