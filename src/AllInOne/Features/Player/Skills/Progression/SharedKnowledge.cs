using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public static class SharedKnowledge
{
	private static readonly HashSet<Skills.SkillType> Excluded = new();
	private static Player cachedPlayer;
	private static float highest, highestFactor, refreshAt;
	private static bool initialized;

	internal static void Reset()
	{
		cachedPlayer = null;
		highest = highestFactor = refreshAt = 0;
		Excluded.Clear();
		initialized = false;
	}

	[HarmonyPatch(typeof(Skills), "RaiseSkill")]
	public static class PatchSkillIncreaseHigherGainsForLowerSkills
	{
		[HarmonyPriority(300)]
		private static void Prefix(Skills __instance, Skills.SkillType skillType, ref float factor)
		{
			var player = Player.m_localPlayer;
			if (!Settings.Ready || !(factor > 0f) || !PerkConfig.EnableKnowledgeSharing.Value ||
				player == null || __instance.m_player != player) return;
			if (!initialized) SetupUnallowedSharedXPSkills();
			if (Excluded.Contains(skillType)) return;

			if (player != cachedPlayer || Time.unscaledTime >= refreshAt)
			{
				cachedPlayer = player;
				refreshAt = Time.unscaledTime + 1f;
				highest = highestFactor = 0;
				foreach (var skill in player.GetSkills().GetSkillList())
				{
					if (skill == null || skill.m_level <= highest || DisabledSkills.IsHidden(skill.m_info.m_skill)) continue;
					highest = skill.m_level;
					highestFactor = player.GetSkillFactor(skill.m_info.m_skill);
				}
			}
			float current = player.GetSkillLevel(skillType);
			if (highest <= current || highest <= current + PerkConfig.SharedKnowledgeCap.Value) return;
			float updated = factor + PerkConfig.SharedKnowledgeSkillBonusRate.Value *
				Mathf.Lerp(0f, highest, highestFactor) / 100f;
			if (!float.IsNaN(updated) && !float.IsInfinity(updated)) factor = updated;
		}
	}

	public static void UnallowedSharedXPSkillTypesChanged(object sender, EventArgs e) => Reset();

	public static void SetupUnallowedSharedXPSkills()
	{
		Excluded.Clear();
		foreach (string name in PerkConfig.SharedKnowledgeIgnoreList.Value.Split(','))
			if (!string.IsNullOrWhiteSpace(name) && ExperienceRates.TryResolveSkill(name, out var skill))
				Excluded.Add(skill);
		initialized = true;
	}
}
