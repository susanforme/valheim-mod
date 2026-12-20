using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects;

public class ReflectiveDamage_Character_Damage_Patch
{
	private static bool _isApplyingReflectiveDmg;

	public static void OnIncomingHit(Character __instance, HitData hit)
	{
		Character attacker = hit.GetAttacker();
		if (__instance is Player player && attacker != null && attacker != __instance && !_isApplyingReflectiveDmg && player.HasActiveMagicEffect(MagicEffectType.ReflectDamage, out var effectValue, 0.01f) && effectValue > 0f)
		{
			HitData hit2 = new HitData
			{
				m_attacker = __instance.GetZDOID(),
				m_dir = hit.m_dir * -1f,
				m_point = attacker.transform.localPosition,
				m_damage =
				{
					m_pierce = (hit.GetTotalPhysicalDamage() + hit.GetTotalElementalDamage()) * effectValue
				}
			};
			try
			{
				_isApplyingReflectiveDmg = true;
				HitSource.DealBonusDamage(attacker, hit2);
			}
			finally
			{
				_isApplyingReflectiveDmg = false;
			}
		}
	}
}
