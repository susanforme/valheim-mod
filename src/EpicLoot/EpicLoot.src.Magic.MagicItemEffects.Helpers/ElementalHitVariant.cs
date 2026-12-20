namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public static class ElementalHitVariant
{
	public static void ModifyOutgoingHit(HitData hit, Character attacker)
	{
		if (hit.m_variant < 0 && attacker is Player && (hit.m_damage.m_fire > 0f || hit.m_damage.m_lightning > 0f))
		{
			hit.m_variant = 0;
		}
	}
}
