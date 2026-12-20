namespace EpicLoot.MagicItemEffects.Shards;

public static class PerfectDodgeGivesStamina
{
	public static void OnPerfectDodge(Player player)
	{
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.PerfectDodgeGivesStamina, 0.01f);
		if (totalActiveMagicEffectValue > 0f)
		{
			player.AddStamina(player.GetMaxStamina() * totalActiveMagicEffectValue);
		}
	}
}
