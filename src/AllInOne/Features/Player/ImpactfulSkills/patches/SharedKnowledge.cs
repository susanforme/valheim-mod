using System;
using System.Collections.Generic;
using HarmonyLib;
using ImpactfulSkills.modules;
using UnityEngine;

namespace ImpactfulSkills.patches;

public static class SharedKnowledge
{
	[HarmonyPatch(typeof(Skills), "RaiseSkill")]
	public static class PatchSkillIncreaseHigherGainsForLowerSkills
	{
		[HarmonyPriority(300)]
		private static void Prefix(Skills __instance, Skills.SkillType skillType, ref float factor)
		{
			time_since_start += Time.deltaTime;
			if (factor <= 0f || !ValConfig.EnableKnowledgeSharing.Value || !(Player.m_localPlayer != null) || !(__instance.m_player == Player.m_localPlayer) || skill_types_to_avoid_shared_xp.Contains(skillType))
			{
				return;
			}
			if (time_since_start > last_skill_level_check || highest_skill_level == 0f)
			{
				if (!setup_avoid_skills)
				{
					SetupUnallowedSharedXPSkills();
					setup_avoid_skills = true;
				}
				highest_skill_level = UpdateHighestSkillLevel(Player.m_localPlayer);
				last_skill_level_check = time_since_start + Time.deltaTime * 100f;
				Logger.LogDebug($"Setting highest skill level {highest_skill_level} factor {highest_skill_factor}");
			}
			float skillLevel = Player.m_localPlayer.GetSkillLevel(skillType);
			if (skillLevel < highest_skill_level)
			{
				float num = Mathf.Lerp(0f, highest_skill_level, highest_skill_factor) / 100f;
				float num2 = ValConfig.SharedKnowledgeSkillBonusRate.Value * num;
				if (highest_skill_level <= skillLevel + ValConfig.SharedKnowledgeCap.Value)
				{
					num2 = 0f;
				}
				Logger.LogDebug($"Bonus skill gain from Knowledge {num2} for {skillType.ToString()}");
				factor += num2;
			}
		}
	}

	private static float highest_skill_level = 0f;

	private static float highest_skill_factor = 0f;

	private static float time_since_start = 0f;

	private static float last_skill_level_check = 0f;

	private static bool setup_avoid_skills = false;

	private static List<Skills.SkillType> skill_types_to_avoid_shared_xp = new List<Skills.SkillType>();

	public static void UnallowedSharedXPSkillTypesChanged(object s, EventArgs e)
	{
		SetupUnallowedSharedXPSkills();
	}

	public static void SetupUnallowedSharedXPSkills()
	{
		List<Skills.SkillType> list = new List<Skills.SkillType>();
		bool flag = false;
		if (ValConfig.SharedKnowledgeIgnoreList.Value != "")
		{
			string[] array = ValConfig.SharedKnowledgeIgnoreList.Value.Split(new char[1] { ',' });
			foreach (string text in array)
			{
				if (text.Trim().Length == 0)
				{
					continue;
				}
				Logger.LogDebug("Checking " + text + " as skill enum");
				if (SkillRates.TryResolveSkill(text, out var skill))
				{
					if (!list.Contains(skill))
					{
						list.Add(skill);
					}
				}
				else
				{
					flag = true;
				}
			}
		}
		skill_types_to_avoid_shared_xp.Clear();
		skill_types_to_avoid_shared_xp.AddRange(list);
		if (flag)
		{
			Logger.LogWarning("Some of the skills you provided in the config are not valid skill types. Invalid skill types will be ignored. A comma seperated of valid skill names is recommended.");
			Logger.LogWarning("Valid skill types are: " + string.Join(", ", Skills.s_allSkills) + ", plus the name or identifier of any skill added by another mod.");
		}
		Logger.LogDebug("Unallowed shared xp skills: " + string.Join(", ", skill_types_to_avoid_shared_xp));
	}

	private static float UpdateHighestSkillLevel(Player player)
	{
		float num = 0f;
		foreach (Skills.Skill skill in player.GetSkills().GetSkillList())
		{
			if (skill != null && skill.m_level > num)
			{
				num = skill.m_level;
				highest_skill_factor = player.GetSkillFactor(skill.m_info.m_skill);
			}
		}
		return num;
	}
}
