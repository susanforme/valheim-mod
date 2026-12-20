namespace EpicLoot.MagicItemEffects.Shards;

public static class DayArmor
{
	public static void ModifyArmor(Player player, ref float armor)
	{
		if (EnvMan.IsDay())
		{
			float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.DayArmor, 0.01f);
			if (totalActiveMagicEffectValue != 0f)
			{
				armor *= 1f + totalActiveMagicEffectValue;
			}
		}
	}
}
