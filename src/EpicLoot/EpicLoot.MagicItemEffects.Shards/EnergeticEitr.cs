namespace EpicLoot.MagicItemEffects.Shards;

public static class EnergeticEitr
{
	public static void Apply(Player player, float maxStamina, ref float eitr)
	{
		if (!(eitr <= 0f))
		{
			eitr += maxStamina * player.GetTotalActiveMagicEffectValue(MagicEffectType.EnergeticEitr, 0.01f);
		}
	}
}
