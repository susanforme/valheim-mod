using System;
using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class ModifyResistance
{
	public static void ModifyIncoming(Character __instance, HitData hit)
	{
		if (!(__instance != Player.m_localPlayer))
		{
			float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.AddElementalResistancePercentage, 0.01f);
			float totalActiveMagicEffectValue2 = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.AddPhysicalResistancePercentage, 0.01f);
			hit.m_damage.m_fire *= GetCappedResistanceValue(Player.m_localPlayer, MagicEffectType.AddFireResistancePercentage, totalActiveMagicEffectValue);
			hit.m_damage.m_frost *= GetCappedResistanceValue(Player.m_localPlayer, MagicEffectType.AddFrostResistancePercentage, totalActiveMagicEffectValue);
			hit.m_damage.m_lightning *= GetCappedResistanceValue(Player.m_localPlayer, MagicEffectType.AddLightningResistancePercentage, totalActiveMagicEffectValue);
			hit.m_damage.m_poison *= GetCappedResistanceValue(Player.m_localPlayer, MagicEffectType.AddPoisonResistancePercentage, totalActiveMagicEffectValue);
			hit.m_damage.m_spirit *= GetCappedResistanceValue(Player.m_localPlayer, MagicEffectType.AddSpiritResistancePercentage, totalActiveMagicEffectValue);
			hit.m_damage.m_blunt *= GetCappedResistanceValue(Player.m_localPlayer, MagicEffectType.AddBluntResistancePercentage, totalActiveMagicEffectValue2);
			hit.m_damage.m_slash *= GetCappedResistanceValue(Player.m_localPlayer, MagicEffectType.AddSlashingResistancePercentage, totalActiveMagicEffectValue2);
			hit.m_damage.m_pierce *= GetCappedResistanceValue(Player.m_localPlayer, MagicEffectType.AddPiercingResistancePercentage, totalActiveMagicEffectValue2);
			hit.m_damage.m_chop *= GetCappedResistanceValue(Player.m_localPlayer, MagicEffectType.AddChoppingResistancePercentage, totalActiveMagicEffectValue2);
		}
	}

	private static float GetCappedResistanceValue(Player player, string effect, float additionalResistance = 0f)
	{
		return 1f - GetResistanceFraction(player, effect, additionalResistance);
	}

	public static string GetResistanceEffect(HitData.DamageType type)
	{
		return type switch
		{
			HitData.DamageType.Blunt => MagicEffectType.AddBluntResistancePercentage,
			HitData.DamageType.Slash => MagicEffectType.AddSlashingResistancePercentage,
			HitData.DamageType.Pierce => MagicEffectType.AddPiercingResistancePercentage,
			HitData.DamageType.Chop => MagicEffectType.AddChoppingResistancePercentage,
			HitData.DamageType.Fire => MagicEffectType.AddFireResistancePercentage,
			HitData.DamageType.Frost => MagicEffectType.AddFrostResistancePercentage,
			HitData.DamageType.Lightning => MagicEffectType.AddLightningResistancePercentage,
			HitData.DamageType.Poison => MagicEffectType.AddPoisonResistancePercentage,
			HitData.DamageType.Spirit => MagicEffectType.AddSpiritResistancePercentage,
			_ => null,
		};
	}

	public static string GetGroupResistanceEffect(HitData.DamageType type)
	{
		switch (type)
		{
		case HitData.DamageType.Blunt:
		case HitData.DamageType.Slash:
		case HitData.DamageType.Pierce:
		case HitData.DamageType.Chop:
			return MagicEffectType.AddPhysicalResistancePercentage;
		case HitData.DamageType.Fire:
		case HitData.DamageType.Frost:
		case HitData.DamageType.Lightning:
		case HitData.DamageType.Poison:
		case HitData.DamageType.Spirit:
			return MagicEffectType.AddElementalResistancePercentage;
		default:
			return null;
		}
	}

	public static float GetResistanceCap(string effect)
	{
		Dictionary<string, float> effectConfig = MagicItemEffectDefinitions.GetEffectConfig(effect);
		if (effectConfig != null && effectConfig.TryGetValue("MaxResistance", out var value))
		{
			return Mathf.Clamp01(value / 100f);
		}
		string groupOf = GetGroupOf(effect);
		if (groupOf == null)
		{
			return 1f;
		}
		return GetResistanceCap(groupOf);
	}

	private static string GetGroupOf(string effect)
	{
		foreach (HitData.DamageType value in Enum.GetValues(typeof(HitData.DamageType)))
		{
			if (GetResistanceEffect(value) == effect)
			{
				string groupResistanceEffect = GetGroupResistanceEffect(value);
				return (groupResistanceEffect != effect) ? groupResistanceEffect : null;
			}
		}
		return null;
	}

	public static float GetUncappedResistanceFraction(Player player, string effect, float additionalResistance = 0f)
	{
		return player.GetTotalActiveMagicEffectValue(effect, 0.01f) + additionalResistance;
	}

	public static float GetResistanceFraction(Player player, string effect, float additionalResistance = 0f)
	{
		return Mathf.Clamp(GetUncappedResistanceFraction(player, effect, additionalResistance), 0f, GetResistanceCap(effect));
	}
}
