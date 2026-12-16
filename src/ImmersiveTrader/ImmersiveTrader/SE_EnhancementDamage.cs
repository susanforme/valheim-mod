using UnityEngine;

namespace ImmersiveTrader;

internal sealed class SE_EnhancementDamage : StatusEffect
{
	internal enum Kind
	{
		Fire,
		Frost,
		Lightning,
		Poison,
		Spirit,
		Chop,
		Pickaxe
	}

	internal Kind DamageKind;

	public override void ModifyAttack(Skills.SkillType skill, ref HitData hitData)
	{
		base.ModifyAttack(skill, ref hitData);
		switch (DamageKind)
		{
		case Kind.Fire:
			hitData.m_damage.m_fire += Random.Range(5f, 10f);
			break;
		case Kind.Frost:
			hitData.m_damage.m_frost += Random.Range(5f, 10f);
			break;
		case Kind.Lightning:
			hitData.m_damage.m_lightning += Random.Range(5f, 10f);
			break;
		case Kind.Poison:
			hitData.m_damage.m_poison += Random.Range(5f, 10f);
			break;
		case Kind.Spirit:
			hitData.m_damage.m_spirit += Random.Range(5f, 10f);
			break;
		case Kind.Chop:
			hitData.m_damage.m_chop *= 1.2f;
			break;
		case Kind.Pickaxe:
			hitData.m_damage.m_pickaxe *= 1.2f;
			break;
		}
	}
}
