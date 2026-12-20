namespace EpicLoot.MagicItemEffects;

public static class AddCarryWeight
{
	public static void ModifyMaxCarryWeight(Player player, ref float limit)
	{
		limit += player.GetTotalActiveMagicEffectValue(MagicEffectType.AddCarryWeight);
	}
}
