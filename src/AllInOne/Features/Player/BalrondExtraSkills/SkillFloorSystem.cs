using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BalrondExtraSkills.Compatibility;
using HarmonyLib;

namespace BalrondExtraSkills;

internal static class SkillFloorSystem
{
	[HarmonyPatch(typeof(Skills), "RaiseSkill")]
	private static class Skills_RaiseSkill_Milestone_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Skills __instance, Skills.SkillType skillType)
		{
			Player localPlayer = Player.m_localPlayer;
			if (!(localPlayer == null) && !(localPlayer.GetSkills() != __instance) && !SkillsReworkedCompat.OwnsProgression(skillType))
			{
				Skills.Skill skill = __instance.GetSkill(skillType);
				if (skill != null)
				{
					RefreshMilestone(localPlayer, skillType, skill.m_level);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Load")]
	private static class PlayerLoadMilestonesPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Player __instance)
		{
			if (SkillRuntime.IsLocal(__instance))
			{
				RefreshAllMilestones(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Skills), "LowerAllSkills", new Type[] { typeof(float) })]
	private static class Skills_LowerAllSkills_Floors_Patch
	{
		[HarmonyPostfix]
		[HarmonyPriority(0)]
		private static void Postfix(Skills __instance)
		{
			ExtraSkillsConfig settings = BesRuntime.Settings;
			if (settings == null || !settings.UseSkillFloors)
			{
				return;
			}
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer == null || localPlayer.GetSkills() != __instance || __instance.m_skillData == null)
			{
				return;
			}
			foreach (KeyValuePair<Skills.SkillType, Skills.Skill> skillDatum in __instance.m_skillData)
			{
				Skills.SkillType key = skillDatum.Key;
				Skills.Skill value = skillDatum.Value;
				if (value != null && !SkillsReworkedCompat.OwnsProgression(key))
				{
					RefreshMilestone(localPlayer, key, value.m_level);
					int num = GetUnlockedFloor(localPlayer, key);
					if (settings.MasteredSkillProtection.Value && num >= 75)
					{
						num = 100;
					}
					if (value.m_level < (float)num)
					{
						value.m_level = num;
					}
				}
			}
		}
	}

	private const string Prefix = AllInOne.SaveKeys.SkillFloor;

	private static readonly FieldInfo PlayerCustomDataField = AccessTools.Field(typeof(Player), "m_customData");

	internal static int GetUnlockedFloor(Player player, Skills.SkillType type)
	{
		if (player == null)
		{
			return -100;
		}
		IDictionary customData = GetCustomData(player);
		if (customData == null)
		{
			return -100;
		}
		int num = (int)type;
		object obj = customData[AllInOne.SaveKeys.SkillFloor + num.ToString(CultureInfo.InvariantCulture)];
		int result;
		return (obj != null && int.TryParse(obj.ToString(), out result)) ? result : (-100);
	}

	internal static void RefreshMilestone(Player player, Skills.SkillType type, float level)
	{
		ExtraSkillsConfig settings = BesRuntime.Settings;
		if (settings == null || !settings.UseSkillFloors || player == null)
		{
			return;
		}
		int num = -100;
		if (level >= 100f)
		{
			num = 75;
		}
		else if (level >= 75f)
		{
			num = 50;
		}
		else if (level >= 50f)
		{
			num = 25;
		}
		else
		{
			if (!(level >= 25f))
			{
				return;
			}
			num = 0;
		}
		int unlockedFloor = GetUnlockedFloor(player, type);
		if (num > unlockedFloor)
		{
			IDictionary customData = GetCustomData(player);
			if (customData != null)
			{
				int num2 = (int)type;
				customData[AllInOne.SaveKeys.SkillFloor + num2.ToString(CultureInfo.InvariantCulture)] = num.ToString(CultureInfo.InvariantCulture);
			}
		}
	}

	internal static void RefreshAllMilestones(Player player)
	{
		ExtraSkillsConfig settings = BesRuntime.Settings;
		if (settings == null || !settings.UseSkillFloors || player == null)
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
			if (skillDatum.Value != null && !SkillsReworkedCompat.OwnsProgression(skillDatum.Key))
			{
				RefreshMilestone(player, skillDatum.Key, skillDatum.Value.m_level);
			}
		}
	}

	private static IDictionary GetCustomData(Player player)
	{
		try
		{
			return (PlayerCustomDataField != null) ? (PlayerCustomDataField.GetValue(player) as IDictionary) : null;
		}
		catch
		{
			return null;
		}
	}
}
