namespace EpicLoot.MagicItemEffects.Shards;

public static class PerfectDodgeGivesEitr
{
	public static void OnPerfectDodge(Player player)
	{
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.PerfectDodgeGivesEitr, 0.01f);
		if (totalActiveMagicEffectValue > 0f && player.GetMaxEitr() > 0f)
		{
			player.AddEitr(player.GetMaxEitr() * totalActiveMagicEffectValue);
		}
	}
}
