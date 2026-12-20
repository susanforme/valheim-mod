using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class EitrImbueAttack
{
	public const float DefaultEitrCostPerDamage = 1f;

	private const string EitrCostPerDamageKey = "EitrCostPerDamage";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float> { { "EitrCostPerDamage", 1f } };

	private static float GetEitrCostPerDamage()
	{
		return Mathf.Max(0f, EffectConfig.Get(MagicEffectType.EitrImbueAttack, "EitrCostPerDamage", 1f));
	}

	public static void ModifyOutgoingHit(HitData hit, Character attacker)
	{
		if (!(attacker is Player player) || player != Player.m_localPlayer)
		{
			return;
		}
		float spiritBonus = GetSpiritBonus(MagicEffectsHelper.GetActiveWeapon(player)?.GetMagicItem(), hit.m_damage);
		if (!(spiritBonus <= 0f))
		{
			float num = spiritBonus * GetEitrCostPerDamage();
			if (!(player.GetEitr() < num))
			{
				player.UseEitr(num);
				hit.m_damage.m_spirit += spiritBonus;
			}
		}
	}

	public static float GetSpiritBonus(MagicItem magicItem, HitData.DamageTypes damage)
	{
		if (magicItem == null || !magicItem.HasEffect(MagicEffectType.EitrImbueAttack, checkHealthCritical: false, includeSocketed: true))
		{
			return 0f;
		}
		float totalEffectValue = magicItem.GetTotalEffectValue(MagicEffectType.EitrImbueAttack, 0.01f);
		float num = (damage.m_blunt + damage.m_slash + damage.m_pierce) * totalEffectValue;
		if (!(num > 0f))
		{
			return 0f;
		}
		return num;
	}
}
