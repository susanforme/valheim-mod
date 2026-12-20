namespace EpicLoot.MagicItemEffects.Shards;

internal static class DamageConversionHelper
{
	internal static void RemovePhysicalShare(ref HitData.DamageTypes damage, float fraction)
	{
		float num = 1f - fraction;
		damage.m_blunt *= num;
		damage.m_slash *= num;
		damage.m_pierce *= num;
	}
}
