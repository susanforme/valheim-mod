using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class StaggerOnDamageTaken_Character_Damage_Patch
{
	public static void OnDamageDealt(Character __instance, HitData hit, Character attacker)
	{
		if (hit != null && !(__instance == null) && !(__instance.m_nview == null) && __instance.m_nview.IsValid() && !__instance.IsDead() && attacker == Player.m_localPlayer && attacker != __instance && Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.StaggerOnDamageTaken, out var effectValue, 0.01f) && (!(__instance is Player) || __instance.IsPVPEnabled()) && Random.Range(0f, 1f) <= effectValue)
		{
			__instance.Stagger(-__instance.transform.forward);
		}
	}
}
