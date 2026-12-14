using System.Collections.Generic;
using BalrondExtraSkills.Compatibility;
using UnityEngine;

namespace BalrondExtraSkills;

internal static class TotalLevelService
{
	private const float SnapshotCacheSeconds = 0.5f;

	private static readonly HashSet<Skills.SkillType> Seen = new HashSet<Skills.SkillType>();

	private static Player s_cachedPlayer;

	private static float s_cacheExpiresAt;

	private static TotalLevelSnapshot s_cachedSnapshot;

	internal static void Invalidate()
	{
		s_cachedPlayer = null;
		s_cacheExpiresAt = 0f;
	}

	internal static TotalLevelSnapshot Get(Player player)
	{
		if (player != null && s_cachedPlayer == player && Time.unscaledTime < s_cacheExpiresAt)
		{
			return s_cachedSnapshot;
		}
		TotalLevelSnapshot native = GetNative(player);
		if (player == null)
		{
			return native;
		}
		TotalLevelProviderMode totalLevelProviderMode = ((BesRuntime.Settings != null) ? BesRuntime.Settings.TotalLevelProvider.Value : TotalLevelProviderMode.Auto);
		if ((totalLevelProviderMode == TotalLevelProviderMode.SkillsReworked || (totalLevelProviderMode == TotalLevelProviderMode.Auto && SkillsReworkedCompat.IsActive)) && SkillsReworkedCompat.TryGetCharacterProgress(player, out var level, out var progress))
		{
			TotalLevelSnapshot totalLevelSnapshot = new TotalLevelSnapshot
			{
				ContinuousLevel = level + Mathf.Clamp01(progress),
				WholeLevel = Mathf.FloorToInt(level),
				Progress01 = Mathf.Clamp01(progress),
				SkillCount = native.SkillCount,
				SkillsReworkedPrimary = true,
				SecondarySkillAverage = native.ContinuousLevel
			};
			Cache(player, totalLevelSnapshot);
			return totalLevelSnapshot;
		}
		Cache(player, native);
		return native;
	}

	internal static TotalLevelSnapshot GetNative(Player player)
	{
		TotalLevelSnapshot result = default(TotalLevelSnapshot);
		if (player == null)
		{
			return result;
		}
		Skills skills = player.GetSkills();
		if (skills == null || skills.m_skills == null)
		{
			return result;
		}
		Seen.Clear();
		double num = 0.0;
		int num2 = 0;
		for (int i = 0; i < skills.m_skills.Count; i++)
		{
			Skills.SkillDef skillDef = skills.m_skills[i];
			if (skillDef == null)
			{
				continue;
			}
			Skills.SkillType skill = skillDef.m_skill;
			if (!IsEligible(skill) || !Seen.Add(skill))
			{
				continue;
			}
			Skills.Skill skill2;
			try
			{
				skill2 = skills.GetSkill(skill);
			}
			catch
			{
				continue;
			}
			if (skill2 == null)
			{
				continue;
			}
			float num3 = 0f;
			float num4;
			if (SkillsReworkedCompat.IsActive && SkillsReworkedCompat.IsManaged(skill) && SkillsReworkedCompat.TryGetEffectiveSkillLevel(player, skill, out var level))
			{
				num4 = Mathf.Clamp(level, 0f, 100f);
				num3 = 0f;
			}
			else
			{
				num4 = Mathf.Clamp(skill2.m_level, -100f, 100f);
				try
				{
					num3 = Mathf.Clamp01(skill2.GetLevelPercentage());
				}
				catch
				{
					num3 = 0f;
				}
			}
			float num5 = num4 + num3;
			if (num4 >= 100f)
			{
				num5 = 100f;
			}
			num += (double)num5;
			num2++;
		}
		float num6 = ((num2 > 0) ? ((float)(num / (double)num2)) : 0f);
		int num7 = Mathf.FloorToInt(num6);
		float num8 = num6 - (float)num7;
		if (num8 < 0f)
		{
			num8 += 1f;
		}
		result.ContinuousLevel = num6;
		result.WholeLevel = num7;
		result.Progress01 = Mathf.Clamp01(num8);
		result.SkillCount = num2;
		result.SkillsReworkedPrimary = false;
		result.SecondarySkillAverage = num6;
		return result;
	}

	private static void Cache(Player player, TotalLevelSnapshot snapshot)
	{
		s_cachedPlayer = player;
		s_cachedSnapshot = snapshot;
		s_cacheExpiresAt = Time.unscaledTime + 0.5f;
	}

	private static bool IsEligible(Skills.SkillType type)
	{
		if (type == Skills.SkillType.None || type == Skills.SkillType.All)
		{
			return false;
		}
		if (SkillsReworkedCompat.IsVirtualSkill(type))
		{
			return false;
		}
		if (BalrondSkillSystem.IsCustomSkill(type) && !BalrondSkillSystem.IsSkillEnabled(type))
		{
			return false;
		}
		ExtraSkillsConfig settings = BesRuntime.Settings;
		return settings == null || !settings.IsExcludedFromTotalLevel(type);
	}
}
