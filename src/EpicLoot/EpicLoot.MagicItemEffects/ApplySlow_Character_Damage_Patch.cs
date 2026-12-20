using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class ApplySlow_Character_Damage_Patch
{
	public static void OnDamageDealt(Character __instance, HitData hit, Character attacker)
	{
		if (!(__instance == null) && !(__instance.m_nview == null) && __instance.m_nview.IsValid() && !(attacker != Player.m_localPlayer) && !__instance.IsBoss() && Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.Slow, out var effectValue, 0.01f))
		{
			float num = Slow.ClampMultiplier(1f - effectValue);
			if (!Mathf.Approximately(num, 1f))
			{
				__instance.m_nview.InvokeRPC(0L, "epic loot slow", num);
			}
		}
	}
}
