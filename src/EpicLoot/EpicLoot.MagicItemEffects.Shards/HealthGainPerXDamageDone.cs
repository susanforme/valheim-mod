using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class HealthGainPerXDamageDone
{
	public const float DefaultDamagePerTrigger = 200f;

	private const string DamagePerTriggerKey = "DamagePerTrigger";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float> { { "DamagePerTrigger", 200f } };

	private static float _accumulatedDamage;

	private static float GetDamagePerTrigger()
	{
		return Mathf.Max(1f, EffectConfig.Get(MagicEffectType.HealthGainPerXDamageDone, "DamagePerTrigger", 200f));
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.HealthGainPerXDamageDone, (float value) => new object[2]
		{
			value,
			GetDamagePerTrigger()
		});
	}

	public static void OnDamageDealt(HitData hit, Character attacker, float healthBeforeHit)
	{
		if (!(attacker is Player player) || player != Player.m_localPlayer)
		{
			return;
		}
		ItemDrop.ItemData activeWeapon = MagicEffectsHelper.GetActiveWeapon(player);
		if (activeWeapon == null || !activeWeapon.IsMagic())
		{
			return;
		}
		float totalActiveMagicEffectValueForWeapon = MagicEffectsHelper.GetTotalActiveMagicEffectValueForWeapon(player, activeWeapon, MagicEffectType.HealthGainPerXDamageDone);
		if (!(totalActiveMagicEffectValueForWeapon <= 0f))
		{
			float damagePerTrigger = GetDamagePerTrigger();
			_accumulatedDamage += MagicEffectsHelper.GetCountedDamage(hit, healthBeforeHit);
			if (!(_accumulatedDamage < damagePerTrigger))
			{
				int num = (int)(_accumulatedDamage / damagePerTrigger);
				_accumulatedDamage -= (float)num * damagePerTrigger;
				player.Heal((float)num * totalActiveMagicEffectValueForWeapon);
			}
		}
	}
}
