using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class LuckyBlock
{
	public static void OnBlock(Humanoid blocker, HitData hit, Character attacker)
	{
		if (hit != null && !(attacker == null) && blocker is Player player && !(player != Player.m_localPlayer) && !(attacker == player) && attacker.m_staggerWhenBlocked && !attacker.IsStaggering())
		{
			float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.LuckyBlock, 0.01f);
			if (!(totalActiveMagicEffectValue <= 0f) && !(Random.value >= totalActiveMagicEffectValue))
			{
				attacker.Stagger(-hit.m_dir);
			}
		}
	}
}
