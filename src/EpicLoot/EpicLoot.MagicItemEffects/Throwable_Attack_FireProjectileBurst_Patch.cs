using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Attack), "FireProjectileBurst")]
public static class Throwable_Attack_FireProjectileBurst_Patch
{
	public static void Postfix(Attack __instance)
	{
		if (__instance.m_weapon.m_lastProjectile != null && __instance.m_weapon.IsMagic() && __instance.m_weapon.GetMagicItem().HasEffect(MagicEffectType.Throwable, checkHealthCritical: false, includeSocketed: true))
		{
			Transform transform = __instance.m_weapon.m_lastProjectile.transform.Find("spear");
			if (transform != null)
			{
				ZNetScene.instance.Destroy(transform.gameObject);
			}
			Transform transform2 = __instance.m_weapon.m_dropPrefab.transform.Find("attach");
			if (!(transform2 == null))
			{
				Object.Instantiate(transform2.gameObject, __instance.m_weapon.m_lastProjectile.transform, worldPositionStays: false).AddComponent<Spinny>();
			}
		}
	}
}
