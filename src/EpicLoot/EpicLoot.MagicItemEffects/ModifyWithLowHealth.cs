using System;
using System.Collections.Generic;
using EpicLoot.Config;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class ModifyWithLowHealth
{
	public static float LowHealthDefaultThreshold = 0.3f;

	private static readonly Dictionary<string, string> LowHealthNames = new Dictionary<string, string>();

	public static void Apply(Player player, string name, Action<string> action)
	{
		action(name);
		if (PlayerHasLowHealth(player))
		{
			action(EffectNameWithLowHealth(name));
		}
	}

	public static void ApplyOnlyForLowHealth(Player player, string name, Action<string> action)
	{
		if (PlayerHasLowHealth(player))
		{
			action(EffectNameWithLowHealth(name));
		}
	}

	public static string EffectNameWithLowHealth(string name)
	{
		if (!LowHealthNames.TryGetValue(name, out var value))
		{
			value = name + "LowHealth";
			LowHealthNames[name] = value;
		}
		return value;
	}

	public static float Sum(Player player, string name, float scale = 0.01f)
	{
		float num = player.GetTotalActiveMagicEffectValue(name, scale);
		if (PlayerHasLowHealth(player))
		{
			num += player.GetTotalActiveMagicEffectValue(EffectNameWithLowHealth(name), scale);
		}
		return num;
	}

	public static bool IsHealthCriticalEffect(string effectType)
	{
		if (effectType != null)
		{
			if (!effectType.EndsWith("LowHealth", StringComparison.Ordinal) && !(effectType == MagicEffectType.InstantMead))
			{
				return effectType == MagicEffectType.AutoMead;
			}
			return true;
		}
		return false;
	}

	public static bool MayRoll(string effectType)
	{
		if (ELConfig.HealthCriticalEffectsEnabled != null && !ELConfig.HealthCriticalEffectsEnabled.Value)
		{
			return !IsHealthCriticalEffect(effectType);
		}
		return true;
	}

	public static bool PlayerHasLowHealth(Player player)
	{
		if (player != null)
		{
			return player.GetHealth() / player.GetMaxHealth() <= Mathf.Min(GetLowHealthPercentage(player), 1f);
		}
		return false;
	}

	public static float GetLowHealthPercentage(Player player)
	{
		float num = LowHealthDefaultThreshold;
		if (player == null)
		{
			return num;
		}
		if (player.HasActiveMagicEffect(MagicEffectType.ModifyLowHealth, out var effectValue, 0.01f))
		{
			num += effectValue;
			Dictionary<string, float> dictionary = (MagicItemEffectDefinitions.AllDefinitions.TryGetValue(MagicEffectType.ModifyLowHealth, out var value) ? value.Config : null);
			if (dictionary != null && dictionary.ContainsKey("Max") && dictionary["Max"] < num)
			{
				num = dictionary["Max"];
			}
		}
		return num;
	}

	public static float GetLowHealthDisplayPercent(Player player)
	{
		return Mathf.Round(Mathf.Clamp01(GetLowHealthPercentage(player)) * 1000f) / 10f;
	}

	public static bool PlayerHasHealthCriticalEffects(Player player)
	{
		if (player != null)
		{
			return player.GetAllActiveMagicEffects().Exists((MagicItemEffect x) => x.EffectType != MagicEffectType.ModifyLowHealth && IsHealthCriticalEffect(x.EffectType));
		}
		return false;
	}

	public static bool PlayerWillBecomeHealthCritical(Player player, HitData hit)
	{
		if (PlayerHasLowHealth(player))
		{
			return true;
		}
		float num = Mathf.Min(GetLowHealthPercentage(player), 1f) * player.GetMaxHealth();
		float health = player.GetHealth();
		HitData.DamageTypes damage = hit.m_damage;
		float totalDamage = damage.GetTotalDamage();
		float num2 = (totalDamage - damage.m_fire - damage.m_poison - damage.m_spirit) * Game.m_localDamgeTakenRate + (hit.GetTotalDamage() - totalDamage);
		return health - num2 < num;
	}

	public static bool PlayerWillBecomeHealthCriticalFromTick(Player player, HitData hit)
	{
		if (PlayerHasLowHealth(player))
		{
			return true;
		}
		float num = Mathf.Min(GetLowHealthPercentage(player), 1f) * player.GetMaxHealth();
		float totalDamage = hit.m_damage.GetTotalDamage();
		float num2 = totalDamage * Game.m_localDamgeTakenRate + (hit.GetTotalDamage() - totalDamage);
		return player.GetHealth() - num2 < num;
	}
}
