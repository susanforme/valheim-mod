namespace EpicLoot.MagicItemEffects.Shards;

public static class PerfectDodgeGivesHealth
{
	public static void OnPerfectDodge(Player player)
	{
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.PerfectDodgeGivesHealth, 0.01f);
		if (totalActiveMagicEffectValue > 0f)
		{
			player.Heal(player.GetMaxHealth() * totalActiveMagicEffectValue);
		}
	}
}
