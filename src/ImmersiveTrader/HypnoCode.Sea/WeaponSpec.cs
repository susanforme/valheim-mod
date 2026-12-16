namespace HypnoCode.Sea;

internal sealed class WeaponSpec
{
	internal enum Kind
	{
		Slash,
		Blunt,
		Pierce,
		Fire,
		Frost,
		Lightning,
		Poison
	}

	internal Kind Damage;

	internal float Reach = 2.3f;

	internal float Mult = 1f;

	internal float Interval = 2f;

	internal bool Staff;

	internal HitData.DamageTypes Damages(float amount)
	{
		HitData.DamageTypes result = default;
		amount *= Mult;
		switch (Damage)
		{
		case Kind.Blunt:
			result.m_blunt = amount;
			break;
		case Kind.Pierce:
			result.m_pierce = amount;
			break;
		case Kind.Fire:
			result.m_fire = amount;
			break;
		case Kind.Frost:
			result.m_frost = amount;
			break;
		case Kind.Lightning:
			result.m_lightning = amount;
			break;
		case Kind.Poison:
			result.m_poison = amount;
			break;
		default:
			result.m_slash = amount;
			break;
		}
		return result;
	}
}
