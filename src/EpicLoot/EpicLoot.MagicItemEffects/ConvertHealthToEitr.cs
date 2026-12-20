using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class ConvertHealthToEitr
{
	private const float MaxFraction = 0.9f;

	private const float MinResultingMaxHealth = 1f;

	public static void Apply(Player player, ref float hp, ref float eitr)
	{
		if (player != Player.m_localPlayer)
		{
			return;
		}
		float num = Mathf.Min(player.GetTotalActiveMagicEffectValue(MagicEffectType.ConvertHealthToEitr, 0.01f), 0.9f);
		if (!(num <= 0f))
		{
			float num2 = Mathf.Min(hp * num, hp - 1f);
			if (!(num2 <= 0f))
			{
				hp -= num2;
				eitr += num2;
			}
		}
	}
}
