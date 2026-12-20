using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects.Shards;

public static class StaminaIncreaseForMovementPenalty
{
	public static void Apply(Player player, ref float stamina)
	{
		if (!(player != Player.m_localPlayer))
		{
			float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.StaminaIncreaseForMovementPenalty, 0.01f);
			if (totalActiveMagicEffectValue != 0f)
			{
				stamina += stamina * totalActiveMagicEffectValue * PenaltyScaling.MovementPenaltyFactor(player);
			}
		}
	}
}
