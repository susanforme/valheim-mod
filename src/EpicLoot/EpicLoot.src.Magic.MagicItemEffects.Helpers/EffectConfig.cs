using System.Collections.Generic;
using EpicLoot.MagicItemEffects;
using EpicLoot.ShardStones;
using UnityEngine;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public static class EffectConfig
{
	private static Dictionary<string, float> _global = new Dictionary<string, float>();

	public static float Get(string effectType, string key, float fallback)
	{
		Dictionary<string, float> effectConfig = MagicItemEffectDefinitions.GetEffectConfig(effectType);
		if (effectConfig == null || !effectConfig.TryGetValue(key, out var value))
		{
			return fallback;
		}
		return value;
	}

	public static int GetInt(string effectType, string key, int fallback)
	{
		return Mathf.RoundToInt(Get(effectType, key, fallback));
	}

	public static int GetIntAtLeast(string effectType, string key, int fallback, int min)
	{
		return Mathf.Max(min, GetInt(effectType, key, fallback));
	}

	public static float GetClamped(string effectType, string key, float fallback, float min, float max)
	{
		return Mathf.Clamp(Get(effectType, key, fallback), min, max);
	}

	public static float Global(string key, float fallback)
	{
		if (!_global.TryGetValue(key, out var value))
		{
			return fallback;
		}
		return value;
	}

	public static void ApplyGlobalConfig(ShardGlobalConfig config)
	{
		_global = config?.Values ?? new Dictionary<string, float>();
		PenaltyScaling.RefreshGlobalConfig();
		BloodBlockSelfDamage.RefreshGlobalConfig();
		ModifyAttackCosts.RefreshGlobalConfig();
	}
}
