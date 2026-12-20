namespace EpicLoot.MagicItemEffects.Shards;

public static class IncreaseAllPoisonDamageDone
{
	public static void ModifyOutgoingHit(HitData hit, Character attacker)
	{
		if (hit != null && !(hit.m_damage.m_poison <= 0f) && !(attacker != Player.m_localPlayer))
		{
			float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.IncreaseAllPoisonDamageDone, 0.01f);
			if (totalActiveMagicEffectValue > 0f)
			{
				hit.m_damage.m_poison *= 1f + totalActiveMagicEffectValue;
			}
		}
	}
}
