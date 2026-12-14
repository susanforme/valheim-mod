using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

internal static class SkillXpRouter
{
	private static float Multiplier(float value, float cap) =>
		float.IsNaN(value) || float.IsInfinity(value) ? 0f : Mathf.Clamp(value, 0f, cap);

	// Native gains and our explicit awards enter this single interception point.
	// SharedKnowledge adds its bonus afterwards. World and Skill.Raise modifiers
	// remain at their original layers, so neither needs to be folded in here.
	[HarmonyPatch(typeof(Skills), "RaiseSkill")]
	private static class RouteExperience
	{
		[HarmonyPrefix, HarmonyPriority(500)]
		private static bool Prefix(Skills.SkillType skillType, ref float factor)
		{
			if (float.IsNaN(factor) || float.IsInfinity(factor)) return false;
			var custom = SkillRegistry.IsCustomSkill(skillType);
			if (custom && SkillRegistry.IsCollisionDisabled(skillType)) return true;
			if (!Settings.Ready) return !custom && skillType != Forging.ForgingSkill;
			if (custom && !SkillRegistry.IsSkillEnabled(skillType)) return false;
			if (factor <= 0f) return true;

			factor *= Multiplier(ExperienceRates.Rate(skillType), 50f);
			var config = SkillServices.Settings;
			if (config != null && (custom || !SkillsReworkedCompat.OwnsProgression(skillType)))
			{
				factor *= Multiplier(config.GlobalXpMultiplier.Value, 10f);
				factor *= Multiplier(config.GetXpMultiplier(skillType), 10f);
			}
			return factor > 0f && !float.IsInfinity(factor);
		}

		[HarmonyPostfix]
		private static void Postfix(Skills.SkillType skillType)
		{
			SkillRuntime.InvalidateLevelCache(skillType);
			TotalLevelService.Invalidate();
			ResourceCapacityBonus.Invalidate();
		}
	}

	internal static void Raise(Player player, Skills.SkillType type, float amount, string source = null)
	{
		if (!Settings.Ready || !SkillRuntime.IsLocal(player) || !(amount > 0f) || float.IsInfinity(amount) ||
			type == Skills.SkillType.None || SkillRegistry.IsCustomSkill(type) && !SkillRegistry.IsSkillEnabled(type)) return;
		var skills = player.GetSkills();
		if (skills == null) return;
		skills.RaiseSkill(type, amount);
		if (SkillServices.Settings?.LogSkillXpEvents.Value == true)
			SkillServices.Log?.LogInfo($"[XP] {type} base={amount:0.###} source={source}");
	}
}
