using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class AvoidDamageTaken_Character_RPC_Damage_Patch
{
	public static bool ShouldTakeDamage(Character __instance, HitData hit, Character attacker)
	{
		if (__instance is Player player && attacker != null && attacker != __instance)
		{
			float num = ModifyWithLowHealth.Sum(player, MagicEffectType.AvoidDamageTaken);
			bool flag = Random.Range(0f, 1f) < num;
			if (flag)
			{
				DamageText.instance.ShowText(HitData.DamageModifier.VeryResistant, hit.m_point, 0f, player: true);
			}
			return !flag;
		}
		return true;
	}
}
