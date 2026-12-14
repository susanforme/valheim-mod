using System;
using BalrondExtraSkills.Compatibility;
using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

internal static class SkillXpRouter
{
	[HarmonyPatch(typeof(Skills), "RaiseSkill")]
	private static class Skills_RaiseSkill_GlobalMultiplier_Patch
	{
		[HarmonyPrefix]
		private static bool Prefix(Skills.SkillType skillType, ref float factor)
		{
			if (factor <= 0f)
			{
				return true;
			}
			if (BalrondSkillSystem.IsCustomSkill(skillType))
			{
				if (BalrondSkillSystem.IsCollisionDisabled(skillType))
				{
					return true;
				}
				if (!BalrondSkillSystem.IsSkillEnabled(skillType))
				{
					return false;
				}
				return true;
			}
			if (s_internalRaise)
			{
				return true;
			}
			ExtraSkillsConfig settings = BesRuntime.Settings;
			if (settings == null)
			{
				return true;
			}
			if (SkillsReworkedCompat.OwnsProgression(skillType))
			{
				return true;
			}
			factor *= Mathf.Max(0f, settings.GlobalXpMultiplier.Value) * Mathf.Max(0f, settings.GetXpMultiplier(skillType));
			return true;
		}

		[HarmonyPostfix]
		private static void Postfix(Skills.SkillType skillType)
		{
			SkillRuntime.InvalidateLevelCache(skillType);
			TotalLevelService.Invalidate();
			ResourceCapacityBonus.Invalidate();
		}
	}

	[ThreadStatic]
	private static bool s_internalRaise;

	internal static void Raise(Player player, Skills.SkillType type, float amount, string source = null)
	{
		if (!SkillRuntime.IsLocal(player) || amount <= 0f || type == Skills.SkillType.None || (BalrondSkillSystem.IsCustomSkill(type) && !BalrondSkillSystem.IsSkillEnabled(type)))
		{
			return;
		}
		ExtraSkillsConfig settings = BesRuntime.Settings;
		float num = ((settings != null) ? Mathf.Max(0f, settings.GlobalXpMultiplier.Value) : 1f);
		float num2 = ((settings != null) ? Mathf.Max(0f, settings.GetXpMultiplier(type)) : 1f);
		amount *= num * num2;
		if (amount <= 0f || float.IsNaN(amount) || float.IsInfinity(amount))
		{
			return;
		}
		Skills skills = player.GetSkills();
		if (!(skills == null))
		{
			s_internalRaise = true;
			try
			{
				skills.RaiseSkill(type, amount);
			}
			finally
			{
				s_internalRaise = false;
			}
			if (settings != null && settings.LogSkillXpEvents.Value && BesRuntime.Log != null)
			{
				bool flag = SkillsReworkedCompat.IsManaged(type);
				BesRuntime.Log.LogInfo((flag ? "[BES XP->SR RaiseSkill] " : "[BES XP] ") + type.ToString() + " +" + amount.ToString("0.###") + " source=" + (source ?? "unknown"));
			}
		}
	}
}
