using System.Collections.Generic;
using System.Linq;
using EpicLoot.MagicItemEffects.Helpers;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class Inspiration
{
	[HarmonyPatch(typeof(Skills), "RaiseSkill")]
	private static class RaiseSkill_Patch
	{
		[HarmonyPostfix]
		[UsedImplicitly]
		private static void Postfix(Skills __instance, Skills.SkillType skillType)
		{
			if (SkillXpGrant.InProgress || skillType == Skills.SkillType.None)
			{
				return;
			}
			Player player = __instance.m_player;
			if (player == null || player != Player.m_localPlayer)
			{
				return;
			}
			float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.Inspiration);
			if (!(totalActiveMagicEffectValue <= 0f) && !(Random.value >= GetProcChance() * 0.01f))
			{
				Skills.Skill skill = PickTargetSkill(__instance);
				if (skill != null)
				{
					player.Message(MessageHud.MessageType.TopLeft, "$mod_epicloot_msg_inspiration", 0, skill.m_info.m_icon);
					Grant(__instance, skill, totalActiveMagicEffectValue);
				}
			}
		}
	}

	public const float DefaultProcChance = 0.25f;

	public const float DefaultMinSkillLevel = 2f;

	public const float DefaultLevelWeightExponent = 2f;

	public const int DefaultMaxLevelUpsPerProc = 20;

	private const string ProcChanceKey = "ProcChance";

	private const string MinSkillLevelKey = "MinSkillLevel";

	private const string LevelWeightExponentKey = "LevelWeightExponent";

	private const string MaxLevelUpsPerProcKey = "MaxLevelUpsPerProc";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "ProcChance", 0.25f },
		{ "MinSkillLevel", 2f },
		{ "LevelWeightExponent", 2f },
		{ "MaxLevelUpsPerProc", 20f }
	};

	private const float MaxSkillLevel = 100f;

	private const float LevelEpsilon = 0.001f;

	private static float GetMinSkillLevel()
	{
		return EffectConfig.Get(MagicEffectType.Inspiration, "MinSkillLevel", 2f);
	}

	private static float GetLevelWeightExponent()
	{
		return Mathf.Max(0f, EffectConfig.Get(MagicEffectType.Inspiration, "LevelWeightExponent", 2f));
	}

	private static int GetMaxLevelUpsPerProc()
	{
		return EffectConfig.GetIntAtLeast(MagicEffectType.Inspiration, "MaxLevelUpsPerProc", 20, 1);
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.Inspiration, (float value) => new object[2]
		{
			value,
			GetProcChance()
		});
	}

	private static Skills.Skill PickTargetSkill(Skills skills)
	{
		List<Skills.Skill> list = (from s in skills.GetSkillList()
			where s?.m_info != null && s.m_info.m_skill != Skills.SkillType.None && s.m_level >= GetMinSkillLevel() && s.m_level < 100f
			select s).ToList();
		if (list.Count == 0)
		{
			return null;
		}
		return new WeightedRandomCollection<Skills.Skill>(list, (Skills.Skill s) => Mathf.Pow(Mathf.Max(0.01f, 100f - s.m_level), GetLevelWeightExponent())).Roll();
	}

	private static void Grant(Skills skills, Skills.Skill skill, float points)
	{
		float num = skill.m_info.m_increseStep * Game.m_skillGainRate;
		if (num <= 0f)
		{
			return;
		}
		Skills.SkillType skill2 = skill.m_info.m_skill;
		float num2 = points;
		SkillXpGrant.InProgress = true;
		try
		{
			int num3 = 0;
			int maxLevelUpsPerProc = GetMaxLevelUpsPerProc();
			while (num2 > 0f && skill.m_level < 100f && num3++ < maxLevelUpsPerProc)
			{
				float num4 = Mathf.Max(0f, NextLevelRequirement(skill.m_level) - skill.m_accumulator);
				if (num4 > num2)
				{
					break;
				}
				skills.RaiseSkill(skill2, (num4 + 0.001f) / num);
				num2 -= num4;
			}
			if (num2 > 0f && skill.m_level < 100f)
			{
				skills.RaiseSkill(skill2, num2 / num);
			}
		}
		finally
		{
			SkillXpGrant.InProgress = false;
		}
	}

	private static float NextLevelRequirement(float level)
	{
		return Mathf.Pow(Mathf.Floor(level + 1f), 1.5f) * 0.5f + 0.5f;
	}

	private static float GetProcChance()
	{
		return EffectConfig.GetClamped(MagicEffectType.Inspiration, "ProcChance", 0.25f, 0f, 100f);
	}
}
