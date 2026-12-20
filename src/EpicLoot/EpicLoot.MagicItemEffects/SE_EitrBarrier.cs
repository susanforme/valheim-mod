namespace EpicLoot.MagicItemEffects;

public class SE_EitrBarrier : StatusEffect
{
	public override string GetIconText()
	{
		return EitrBarrier.GetIconText();
	}

	public override void OnDamaged(HitData hit, Character attacker)
	{
		EitrBarrier.Absorb(m_character as Player, hit, attacker);
	}
}
