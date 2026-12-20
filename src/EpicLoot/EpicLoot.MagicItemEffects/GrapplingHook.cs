using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch]
public static class GrapplingHook
{
	[HarmonyPatch(typeof(Projectile), "Setup")]
	[HarmonyPostfix]
	public static void Projectile_Setup_Postfix(Projectile __instance, Character owner)
	{
		if (!(owner == null) && !(owner != Player.m_localPlayer) && IsGrapplingShot(__instance))
		{
			float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyGrappleFlightTime, 0.01f);
			if (totalActiveMagicEffectValue > 0f)
			{
				__instance.m_ttl *= 1f + totalActiveMagicEffectValue;
			}
		}
	}

	[HarmonyPatch(typeof(Attack), "ProjectileAttackTriggered")]
	[HarmonyPostfix]
	public static void Attack_ProjectileAttackTriggered_Postfix(Attack __instance)
	{
		if (__instance.m_character is Player player && !(player != Player.m_localPlayer) && !(__instance.m_attackProjectile == null) && __instance.m_attackProjectile.TryGetComponent<Projectile>(out var component) && IsGrapplingShot(component))
		{
			float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyGrappleFlightTime, 0.01f);
			if (totalActiveMagicEffectValue > 0f)
			{
				player.m_blockReload = Mathf.Max(player.m_blockReload, component.m_ttl * (1f + totalActiveMagicEffectValue));
			}
		}
	}

	[HarmonyPatch(typeof(GrapplingPoint), "Activate")]
	[HarmonyPostfix]
	public static void GrapplingPoint_Activate_Postfix(GrapplingPoint __instance, Character character)
	{
		if (!(character == null) && !(character != Player.m_localPlayer))
		{
			Player localPlayer = Player.m_localPlayer;
			float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyGrapplePullSpeed, 0.01f);
			if (totalActiveMagicEffectValue > 0f)
			{
				__instance.m_pullForce *= 1f + totalActiveMagicEffectValue;
			}
			float totalActiveMagicEffectValue2 = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyGrappleFlightTime, 0.01f);
			float totalActiveMagicEffectValue3 = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyProjectileSpeed, 0.01f);
			if (totalActiveMagicEffectValue2 > 0f || totalActiveMagicEffectValue3 > 0f)
			{
				__instance.m_maxLength *= (1f + totalActiveMagicEffectValue2) * (1f + totalActiveMagicEffectValue3);
			}
		}
	}

	private static bool IsGrapplingShot(Projectile projectile)
	{
		if (projectile.m_spawnOnHit != null)
		{
			return projectile.m_spawnOnHit.GetComponent<GrapplingPoint>() != null;
		}
		return false;
	}
}
