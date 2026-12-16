namespace ImmersiveTrader;

internal sealed class SE_EnhancementWard : StatusEffect
{
	internal WardScrolls.Kind WardKind;

	public override void OnDamaged(HitData hit, Character attacker)
	{
		base.OnDamaged(hit, attacker);
		float num = 0.9f;
		switch (WardKind)
		{
		case WardScrolls.Kind.Slash:
			hit.m_damage.m_slash *= num;
			break;
		case WardScrolls.Kind.Pierce:
			hit.m_damage.m_pierce *= num;
			break;
		case WardScrolls.Kind.Blunt:
			hit.m_damage.m_blunt *= num;
			break;
		case WardScrolls.Kind.Fire:
			hit.m_damage.m_fire *= num;
			break;
		case WardScrolls.Kind.Frost:
			hit.m_damage.m_frost *= num;
			break;
		case WardScrolls.Kind.Lightning:
			hit.m_damage.m_lightning *= num;
			break;
		case WardScrolls.Kind.Poison:
			hit.m_damage.m_poison *= num;
			break;
		case WardScrolls.Kind.Spirit:
			hit.m_damage.m_spirit *= num;
			break;
		case WardScrolls.Kind.Fall:
			if (hit.m_hitType == HitData.HitType.Fall)
			{
				hit.m_damage.m_damage *= num;
			}
			break;
		}
	}
}
