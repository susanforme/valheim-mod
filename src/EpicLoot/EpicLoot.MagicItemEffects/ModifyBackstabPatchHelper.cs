using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects;

public static class ModifyBackstabPatchHelper
{
	public static float DoPrefix(Attack __instance)
	{
		ItemDrop.ItemData weapon = __instance.m_weapon;
		if (weapon == null)
		{
			return -1f;
		}
		if (__instance.m_character is Player player && MagicEffectsHelper.HasActiveMagicEffectOnWeapon(player, __instance.m_weapon, MagicEffectType.ModifyBackstab, out var effectValue, 0.01f))
		{
			float backstabBonus = weapon.m_shared.m_backstabBonus;
			weapon.m_shared.m_backstabBonus *= 1f + effectValue;
			return backstabBonus;
		}
		return -1f;
	}

	public static void Restore(Attack __instance, float original)
	{
		ItemDrop.ItemData weapon = __instance.m_weapon;
		if (weapon != null && original >= 0f)
		{
			weapon.m_shared.m_backstabBonus = original;
		}
	}
}
