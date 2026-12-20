using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class BloodDrinker
{
	[HarmonyPatch(typeof(Player), "GetTotalFoodValue")]
	public static class Player_GetTotalFoodValue_Patch
	{
		public static void Postfix(Player __instance, ref float hp)
		{
			ApplyMaxHealthReduction(__instance, ref hp);
		}
	}

	[HarmonyPatch(typeof(Player), "GetBaseFoodHP")]
	public static class Player_GetBaseFoodHP_Patch
	{
		public static void Postfix(Player __instance, ref float __result)
		{
			ApplyMaxHealthReduction(__instance, ref __result);
		}
	}

	public const float DefaultMaxHealthPercentPerValue = 2.5f;

	public const float DefaultMinHealthReduction = 10f;

	private const float MinResultingMaxHealth = 1f;

	private const string MaxHealthPercentPerValueKey = "MaxHealthPercentPerValue";

	private const string MinHealthReductionKey = "MinHealthReduction";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float>
	{
		{ "MaxHealthPercentPerValue", 2.5f },
		{ "MinHealthReduction", 10f }
	};

	private static float GetMaxHealthPercentPerValue()
	{
		return Mathf.Max(0f, EffectConfig.Get(MagicEffectType.BloodDrinker, "MaxHealthPercentPerValue", 2.5f));
	}

	private static float GetMinHealthReduction()
	{
		return Mathf.Max(0f, EffectConfig.Get(MagicEffectType.BloodDrinker, "MinHealthReduction", 10f));
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.BloodDrinker, (float value) => new object[2]
		{
			value,
			value * GetMaxHealthPercentPerValue()
		});
	}

	private static void ApplyMaxHealthReduction(Player player, ref float hp)
	{
		if (player != Player.m_localPlayer)
		{
			return;
		}
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.BloodDrinker);
		if (!(totalActiveMagicEffectValue <= 0f))
		{
			float num = Mathf.Clamp01(totalActiveMagicEffectValue * GetMaxHealthPercentPerValue() * 0.01f);
			if (!(num <= 0f))
			{
				float num2 = Mathf.Max(hp * num, GetMinHealthReduction());
				hp = Mathf.Max(hp - num2, 1f);
			}
		}
	}

	public static void OnDamageDealt(HitData hit, Character attacker, float healthBeforeHit)
	{
		if (!(attacker is Player player) || player != Player.m_localPlayer)
		{
			return;
		}
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.BloodDrinker, 0.01f);
		if (!(totalActiveMagicEffectValue <= 0f))
		{
			float num = MagicEffectsHelper.GetCountedDamage(hit, healthBeforeHit) * totalActiveMagicEffectValue;
			if (num > 0f)
			{
				player.Heal(num);
			}
		}
	}
}
