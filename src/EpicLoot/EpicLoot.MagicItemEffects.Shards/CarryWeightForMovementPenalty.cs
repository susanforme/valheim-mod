using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects.Shards;

public static class CarryWeightForMovementPenalty
{
	public static void ModifyMaxCarryWeight(Player player, float baseLimit, ref float limit)
	{
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.CarryWeightForMovementPenalty, 0.01f);
		if (totalActiveMagicEffectValue != 0f)
		{
			limit += baseLimit * totalActiveMagicEffectValue * PenaltyScaling.MovementPenaltyFactor(player);
		}
	}
}
