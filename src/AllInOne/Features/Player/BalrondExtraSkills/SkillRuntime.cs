using System.Collections.Generic;
using BalrondExtraSkills.Compatibility;
using UnityEngine;

namespace BalrondExtraSkills;

internal static class SkillRuntime
{
	private struct LocalLevelCacheEntry
	{
		internal Player Player;

		internal float ExpiresAt;

		internal float Level;
	}

	private const float LocalLevelCacheSeconds = 0.15f;

	private static readonly Dictionary<Skills.SkillType, LocalLevelCacheEntry> LocalLevelCache = new Dictionary<Skills.SkillType, LocalLevelCacheEntry>();

	internal static float GetLevel(Player player, Skills.SkillType type, bool signed = true)
	{
		if (player == null || type == Skills.SkillType.None)
		{
			return 0f;
		}
		if (BalrondSkillSystem.IsCustomSkill(type) && !BalrondSkillSystem.IsSkillEnabled(type))
		{
			return 0f;
		}
		bool flag = IsLocal(player);
		if (flag && TryGetCachedLevel(player, type, out var level))
		{
			return signed ? Mathf.Clamp(level, -100f, 100f) : Mathf.Clamp(level, 0f, 100f);
		}
		Skills skills = player.GetSkills();
		if (skills == null)
		{
			return 0f;
		}
		if (!SkillsReworkedCompat.IsManaged(type) || !SkillsReworkedCompat.TryGetEffectiveSkillLevel(player, type, out level))
		{
			try
			{
				level = skills.GetSkillLevel(type);
			}
			catch
			{
				return 0f;
			}
		}
		level = SafeFinite(level);
		if (flag)
		{
			LocalLevelCache[type] = new LocalLevelCacheEntry
			{
				Player = player,
				ExpiresAt = Time.unscaledTime + 0.15f,
				Level = level
			};
		}
		if (!signed)
		{
			return Mathf.Clamp(level, 0f, 100f);
		}
		return Mathf.Clamp(level, -100f, 100f);
	}

	private static bool TryGetCachedLevel(Player player, Skills.SkillType type, out float level)
	{
		level = 0f;
		if (!LocalLevelCache.TryGetValue(type, out var value))
		{
			return false;
		}
		if (value.Player != player || Time.unscaledTime >= value.ExpiresAt)
		{
			LocalLevelCache.Remove(type);
			return false;
		}
		level = value.Level;
		return true;
	}

	internal static void InvalidateLevelCache(Skills.SkillType type)
	{
		LocalLevelCache.Remove(type);
	}

	internal static void InvalidateAllLevelCache()
	{
		LocalLevelCache.Clear();
	}

	internal static float SignedFactor(Player player, Skills.SkillType type)
	{
		return Mathf.Clamp(GetLevel(player, type) / 100f, -1f, 1f);
	}

	internal static float SignedFactor(float level)
	{
		return Mathf.Clamp(level / 100f, -1f, 1f);
	}

	internal static float PositiveFactor(Player player, Skills.SkillType type)
	{
		return Mathf.Clamp01(GetLevel(player, type, signed: false) / 100f);
	}

	internal static bool IsLocal(Player player)
	{
		return player != null && player == Player.m_localPlayer;
	}

	internal static float SafeFinite(float value, float fallback = 0f)
	{
		return (float.IsNaN(value) || float.IsInfinity(value)) ? fallback : value;
	}
}
