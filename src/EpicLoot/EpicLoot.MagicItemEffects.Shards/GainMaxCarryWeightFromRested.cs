namespace EpicLoot.MagicItemEffects.Shards;

public static class GainMaxCarryWeightFromRested
{
	internal static SE_Rested RestedEffect;

	internal static int RestedComfort;

	public static void ModifyMaxCarryWeight(Player player, SEMan seman, ref float limit)
	{
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.GainMaxCarryWeightFromRested);
		if (totalActiveMagicEffectValue != 0f && !(RestedEffect == null) && RestedComfort > 0 && (object)seman.GetStatusEffect(SEMan.s_statusEffectRested) == RestedEffect)
		{
			limit += totalActiveMagicEffectValue * (float)RestedComfort;
		}
	}
}
