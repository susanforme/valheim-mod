using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class Kindling
{
	[HarmonyPatch(typeof(Character), "ApplyDamage")]
	private static class ApplyDamage_Patch
	{
		[UsedImplicitly]
		private static void Postfix(Character __instance, HitData hit)
		{
			Player localPlayer = Player.m_localPlayer;
			if (__instance != localPlayer || localPlayer.IsDead() || hit == null || hit.m_damage.m_fire <= 0f)
			{
				return;
			}
			float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.Kindling);
			if (!(totalActiveMagicEffectValue <= 0f))
			{
				float damagePerTrigger = GetDamagePerTrigger();
				_accumulatedFireDamage += hit.m_damage.m_fire;
				if (!(_accumulatedFireDamage < damagePerTrigger))
				{
					int num = (int)(_accumulatedFireDamage / damagePerTrigger);
					_accumulatedFireDamage -= (float)num * damagePerTrigger;
					localPlayer.AddStamina((float)num * totalActiveMagicEffectValue);
				}
			}
		}
	}

	public const float DefaultDamagePerTrigger = 75f;

	private const string DamagePerTriggerKey = "DamagePerTrigger";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float> { { "DamagePerTrigger", 75f } };

	private static float _accumulatedFireDamage;

	private static float GetDamagePerTrigger()
	{
		return Mathf.Max(1f, EffectConfig.Get(MagicEffectType.Kindling, "DamagePerTrigger", 75f));
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.Kindling, (float value) => new object[2]
		{
			value,
			GetDamagePerTrigger()
		});
	}
}
