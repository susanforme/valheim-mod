using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects;

public class ModifyStaggerDamage_Character_Damage_Patch
{
	public static float? HandlingProjectileDamage;

	public static void ApplyStaggerModifier(Character __instance, HitData hit, Character attacker)
	{
		if (attacker is Player player && __instance.IsStaggering())
		{
			float multiplier = HandlingProjectileDamage ?? ReadStaggerDamageValue(player);
			hit.ApplyModifier(multiplier);
		}
	}

	public static float ReadStaggerDamageValue(Player player)
	{
		if (Attack_Patch.ActiveAttack != null)
		{
			return 1f + MagicEffectsHelper.GetTotalActiveMagicEffectValueForWeapon(player, Attack_Patch.ActiveAttack.m_weapon, MagicEffectType.ModifyStaggerDamage, 0.01f);
		}
		return 1f + player.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyStaggerDamage, 0.01f);
	}
}
