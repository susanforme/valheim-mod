using System.Linq;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Attack), "ProjectileAttackTriggered")]
public static class Throwable_Attack_ProjectileAttackTriggered_Patch
{
	public static void Prefix(Attack __instance, ref EffectList __state)
	{
		if (__instance.m_weapon.IsMagic() && __instance.m_weapon.GetMagicItem().HasEffect(MagicEffectType.Throwable, checkHealthCritical: false, includeSocketed: true))
		{
			__state = __instance.m_weapon.m_shared.m_triggerEffect;
			__instance.m_weapon.m_shared.m_triggerEffect = new EffectList();
		}
	}

	public static void Postfix(Attack __instance, EffectList __state)
	{
		if (__instance.m_weapon.IsMagic() && __instance.m_weapon.GetMagicItem().HasEffect(MagicEffectType.Throwable, checkHealthCritical: false, includeSocketed: true))
		{
			Projectile component = __instance.m_weapon.m_lastProjectile.GetComponent<Projectile>();
			if ((object)component != null)
			{
				component.m_spawnOnHitEffects = new EffectList
				{
					m_effectPrefabs = component.m_spawnOnHitEffects.m_effectPrefabs.Concat(__state.m_effectPrefabs).ToArray()
				};
				component.m_aoe = __instance.m_weapon.m_shared.m_attack.m_attackRayWidth;
			}
			__instance.m_weapon.m_shared.m_triggerEffect = __state;
		}
	}
}
