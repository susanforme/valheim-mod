using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BalrondExtraSkills.Compatibility;
using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

internal static class SkillCatchUpSystem
{
	[HarmonyPatch(typeof(Player), "Load")]
	private static class Player_Load_CatchUp_Patch
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(Player __instance)
		{
			RecordAll(__instance);
		}
	}

	[HarmonyPatch(typeof(Skills), "LowerAllSkills", new Type[] { typeof(float) })]
	private static class Skills_LowerAllSkills_Peak_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(800)]
		private static void Prefix(Skills __instance)
		{
			Player localPlayer = Player.m_localPlayer;
			s_deathPenaltyDepth++;
			if (SkillRuntime.IsLocal(localPlayer) && localPlayer.GetSkills() == __instance)
			{
				RecordAll(localPlayer);
			}
		}

		[HarmonyPostfix]
		private static void Postfix()
		{
			if (s_deathPenaltyDepth > 0)
			{
				s_deathPenaltyDepth--;
			}
		}

		[HarmonyFinalizer]
		private static Exception Finalizer(Exception __exception)
		{
			s_deathPenaltyDepth = 0;
			return __exception;
		}
	}

	[HarmonyPatch(typeof(Skills), "RaiseSkill")]
	private static class Skills_RaiseSkill_CatchUp_Patch
	{
		[HarmonyPrefix]
		[HarmonyPriority(0)]
		private static void Prefix(Skills __instance, Skills.SkillType skillType, ref float factor)
		{
			ExtraSkillsConfig settings = BesRuntime.Settings;
			if (settings == null || !settings.UseCatchUpXp || factor <= 0f || !Eligible(skillType))
			{
				return;
			}
			Player localPlayer = Player.m_localPlayer;
			if (!SkillRuntime.IsLocal(localPlayer) || localPlayer.GetSkills() != __instance)
			{
				return;
			}
			Skills.Skill skill;
			try
			{
				skill = __instance.GetSkill(skillType);
			}
			catch
			{
				return;
			}
			float num = CurrentProgress(skill);
			if (float.IsNaN(num))
			{
				return;
			}
			IDictionary dictionary = CustomData(localPlayer);
			if (dictionary != null)
			{
				if (!TryReadPeak(dictionary, skillType, out var peak))
				{
					RecordPeak(localPlayer, skillType, skill);
					return;
				}
				float num2 = BonusMultiplier(num, peak, settings.CatchUpBonusPerLostLevel.Value, settings.CatchUpMaximumBonus.Value);
				factor *= num2;
			}
		}

		[HarmonyPostfix]
		private static void Postfix(Skills __instance, Skills.SkillType skillType)
		{
			ExtraSkillsConfig settings = BesRuntime.Settings;
			if (settings == null || !settings.UseCatchUpXp || !Eligible(skillType))
			{
				return;
			}
			Player localPlayer = Player.m_localPlayer;
			if (SkillRuntime.IsLocal(localPlayer) && !(localPlayer.GetSkills() != __instance))
			{
				Skills.Skill skill;
				try
				{
					skill = __instance.GetSkill(skillType);
				}
				catch
				{
					return;
				}
				RecordPeak(localPlayer, skillType, skill);
			}
		}
	}

	[HarmonyPatch(typeof(Skills), "ResetSkill", new Type[] { typeof(Skills.SkillType) })]
	private static class Skills_ResetSkill_CatchUp_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Skills __instance, Skills.SkillType skillType)
		{
			if (s_deathPenaltyDepth <= 0)
			{
				Player localPlayer = Player.m_localPlayer;
				if (SkillRuntime.IsLocal(localPlayer) && !(localPlayer.GetSkills() != __instance))
				{
					CustomData(localPlayer)?.Remove(Key(skillType));
				}
			}
		}
	}

	private const string PeakPrefix = AllInOne.SaveKeys.SkillPeak;

	private static readonly FieldInfo CustomDataField = AccessTools.Field(typeof(Player), "m_customData");

	[ThreadStatic]
	private static int s_deathPenaltyDepth;

	internal static float BonusMultiplier(float current, float historicalPeak, float perLostLevel, float maximumBonus)
	{
		if (float.IsNaN(current) || float.IsInfinity(current) || current < 0f || float.IsNaN(historicalPeak) || float.IsInfinity(historicalPeak) || float.IsNaN(perLostLevel) || float.IsInfinity(perLostLevel) || float.IsNaN(maximumBonus) || float.IsInfinity(maximumBonus) || perLostLevel <= 0f || maximumBonus <= 0f)
		{
			return 1f;
		}
		if (Mathf.FloorToInt(current) >= Mathf.FloorToInt(historicalPeak))
		{
			return 1f;
		}
		return 1f + Mathf.Clamp((historicalPeak - current) * perLostLevel, 0f, maximumBonus);
	}

	private static IDictionary CustomData(Player player)
	{
		try
		{
			return (CustomDataField != null) ? (CustomDataField.GetValue(player) as IDictionary) : null;
		}
		catch
		{
			return null;
		}
	}

	private static string Key(Skills.SkillType type)
	{
		int num = (int)type;
		return AllInOne.SaveKeys.SkillPeak + num.ToString(CultureInfo.InvariantCulture);
	}

	private static bool TryReadPeak(IDictionary data, Skills.SkillType type, out float peak)
	{
		peak = 0f;
		if (data == null)
		{
			return false;
		}
		object obj = data[Key(type)];
		if (obj == null)
		{
			return false;
		}
		if (!float.TryParse(obj.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out peak))
		{
			return false;
		}
		return !float.IsNaN(peak) && !float.IsInfinity(peak) && peak >= 0f && peak <= 100f;
	}

	private static bool Eligible(Skills.SkillType type)
	{
		if (type == Skills.SkillType.None || type == Skills.SkillType.All)
		{
			return false;
		}
		if (SkillsReworkedCompat.OwnsProgression(type) || SkillsReworkedCompat.IsVirtualSkill(type))
		{
			return false;
		}
		if (BalrondSkillSystem.IsCustomSkill(type) && (!BalrondSkillSystem.IsSkillEnabled(type) || BalrondSkillSystem.IsCollisionDisabled(type)))
		{
			return false;
		}
		return true;
	}

	private static float CurrentProgress(Skills.Skill skill)
	{
		if (skill == null)
		{
			return float.NaN;
		}
		float level = skill.m_level;
		if (float.IsNaN(level) || float.IsInfinity(level) || level < 0f)
		{
			return float.NaN;
		}
		if (level >= 100f)
		{
			return 100f;
		}
		float levelPercentage;
		try
		{
			levelPercentage = skill.GetLevelPercentage();
		}
		catch
		{
			return float.NaN;
		}
		if (float.IsNaN(levelPercentage) || float.IsInfinity(levelPercentage))
		{
			return float.NaN;
		}
		return Mathf.Clamp(level + Mathf.Clamp01(levelPercentage), 0f, 100f);
	}

	private static void RecordPeak(Player player, Skills.SkillType type, Skills.Skill skill)
	{
		if (!Eligible(type))
		{
			return;
		}
		float num = CurrentProgress(skill);
		if (!float.IsNaN(num))
		{
			IDictionary dictionary = CustomData(player);
			if (dictionary != null && (!TryReadPeak(dictionary, type, out var peak) || num > peak))
			{
				dictionary[Key(type)] = num.ToString("R", CultureInfo.InvariantCulture);
			}
		}
	}

	internal static void RecordAll(Player player)
	{
		ExtraSkillsConfig settings = BesRuntime.Settings;
		if (settings == null || !settings.UseCatchUpXp || !SkillRuntime.IsLocal(player))
		{
			return;
		}
		Skills skills = player.GetSkills();
		if (skills == null || skills.m_skillData == null)
		{
			return;
		}
		foreach (KeyValuePair<Skills.SkillType, Skills.Skill> skillDatum in skills.m_skillData)
		{
			if (skillDatum.Value != null)
			{
				RecordPeak(player, skillDatum.Key, skillDatum.Value);
			}
		}
	}
}
