using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class CloseQuarter
{
	public static void ModifyOutgoingHit(HitData hit, Character attacker)
	{
		if (!(hit.m_pushForce <= 0f) && attacker is Player player && !(player != Player.m_localPlayer))
		{
			float totalActiveMagicEffectValueForWeapon = MagicEffectsHelper.GetTotalActiveMagicEffectValueForWeapon(player, MagicEffectsHelper.GetActiveWeapon(player), MagicEffectType.CloseQuarter, 0.01f);
			if (totalActiveMagicEffectValueForWeapon > 0f)
			{
				hit.m_pushForce *= 1f - Mathf.Clamp01(totalActiveMagicEffectValueForWeapon);
			}
		}
	}

	public static float GetKnockback(ItemDrop.ItemData item, MagicItem magicItem)
	{
		float value = magicItem?.GetTotalEffectValue(MagicEffectType.CloseQuarter, 0.01f) ?? 0f;
		return item.m_shared.m_attackForce * (1f - Mathf.Clamp01(value));
	}
}
