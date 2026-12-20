using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class HealthOnEitrUse
{
	[HarmonyPatch(typeof(Player), "UseEitr")]
	private static class UseEitr_Patch
	{
		[UsedImplicitly]
		private static void Postfix(Player __instance, float v)
		{
			if (v <= 0f || __instance != Player.m_localPlayer)
			{
				return;
			}
			ItemDrop.ItemData activeWeapon = MagicEffectsHelper.GetActiveWeapon(__instance);
			if (activeWeapon == null || !activeWeapon.IsMagic())
			{
				return;
			}
			float totalActiveMagicEffectValueForWeapon = MagicEffectsHelper.GetTotalActiveMagicEffectValueForWeapon(__instance, activeWeapon, MagicEffectType.HealthOnEitrUse);
			if (!(totalActiveMagicEffectValueForWeapon <= 0f))
			{
				float eitrPerTrigger = GetEitrPerTrigger();
				_accumulatedEitr += v;
				if (!(_accumulatedEitr < eitrPerTrigger))
				{
					int num = (int)(_accumulatedEitr / eitrPerTrigger);
					_accumulatedEitr -= (float)num * eitrPerTrigger;
					__instance.Heal((float)num * totalActiveMagicEffectValueForWeapon);
				}
			}
		}
	}

	public const float DefaultEitrPerTrigger = 100f;

	private const string EitrPerTriggerKey = "EitrPerTrigger";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float> { { "EitrPerTrigger", 100f } };

	private static float _accumulatedEitr;

	private static float GetEitrPerTrigger()
	{
		return Mathf.Max(1f, EffectConfig.Get(MagicEffectType.HealthOnEitrUse, "EitrPerTrigger", 100f));
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.HealthOnEitrUse, (float value) => new object[2]
		{
			value,
			GetEitrPerTrigger()
		});
	}
}
