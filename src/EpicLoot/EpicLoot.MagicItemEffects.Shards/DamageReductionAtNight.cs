using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class DamageReductionAtNight
{
	public static void ModifyIncoming(Character __instance, HitData hit)
	{
		if (hit != null && !(__instance != Player.m_localPlayer) && EnvMan.IsNight())
		{
			float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.DamageReductionAtNight, 0.01f);
			if (totalActiveMagicEffectValue > 0f)
			{
				hit.m_damage.Modify(1f - Mathf.Clamp01(totalActiveMagicEffectValue));
			}
		}
	}
}
