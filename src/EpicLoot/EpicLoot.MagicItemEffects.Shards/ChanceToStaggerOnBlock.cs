using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class ChanceToStaggerOnBlock
{
	public static void StaggerOnBlock(Character attacker)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && !(attacker == null) && !(attacker == localPlayer) && attacker.m_staggerWhenBlocked && !attacker.IsStaggering())
		{
			float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.StaggerOnBlock, 0.01f);
			float num = Random.Range(0f, 1f);
			if (totalActiveMagicEffectValue > num)
			{
				attacker.Stagger(Vector3.zero);
			}
		}
	}
}
