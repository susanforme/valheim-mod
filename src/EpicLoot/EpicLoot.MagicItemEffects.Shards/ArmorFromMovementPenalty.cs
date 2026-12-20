using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects.Shards;

public static class ArmorFromMovementPenalty
{
	public static void ModifyArmor(Player player, ref float armor)
	{
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.ArmorFromMovementPenalty, 0.01f);
		if (totalActiveMagicEffectValue != 0f)
		{
			float num = totalActiveMagicEffectValue * PenaltyScaling.MovementPenaltyFactor(player);
			if (num != 0f)
			{
				armor *= 1f + num;
			}
		}
	}
}
