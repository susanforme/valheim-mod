namespace EpicLoot.MagicItemEffects.Shards;

public static class NightCarryWeight
{
	public static void ModifyMaxCarryWeight(Player player, float baseLimit, ref float limit)
	{
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.NightCarryWeight, 0.01f);
		if (totalActiveMagicEffectValue != 0f && EnvMan.IsNight())
		{
			limit += baseLimit * totalActiveMagicEffectValue;
		}
	}
}
