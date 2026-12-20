using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects.Shards;

public static class StaminaRegenBonusFromPlayerWeight
{
	public static void Apply(SEMan seman, ref float staminaMultiplier)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(seman.m_character != localPlayer))
		{
			float totalActiveMagicEffectValue = localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.StaminaRegenBonusFromPlayerWeight, 0.01f);
			if (totalActiveMagicEffectValue != 0f)
			{
				staminaMultiplier += totalActiveMagicEffectValue * PenaltyScaling.WeightFactor(localPlayer);
			}
		}
	}
}
