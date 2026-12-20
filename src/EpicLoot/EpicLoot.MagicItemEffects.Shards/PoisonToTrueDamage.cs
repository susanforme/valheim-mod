using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class PoisonToTrueDamage
{
	public static void ModifyOutgoingHit(Character __instance, HitData hit, Character attacker)
	{
		if (hit == null || __instance == null || attacker != Player.m_localPlayer)
		{
			return;
		}
		float poison = hit.m_damage.m_poison;
		if (!(poison <= 0f))
		{
			float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.PoisonToTrueDamage, 0.01f);
			if (!(totalActiveMagicEffectValue <= 0f))
			{
				float num = poison * Mathf.Clamp01(totalActiveMagicEffectValue);
				HitData.DamageModifiers damageModifiers = __instance.GetDamageModifiers();
				hit.m_damage.m_poison -= num;
				AddToLeastResisted(ref hit.m_damage, damageModifiers, num);
			}
		}
	}

	private static void AddToLeastResisted(ref HitData.DamageTypes damage, HitData.DamageModifiers mods, float amount)
	{
		HitData.DamageType bestType = HitData.DamageType.Blunt;
		float bestScore = float.MinValue;
		Consider(HitData.DamageType.Blunt);
		Consider(HitData.DamageType.Slash);
		Consider(HitData.DamageType.Pierce);
		Consider(HitData.DamageType.Fire);
		Consider(HitData.DamageType.Frost);
		Consider(HitData.DamageType.Lightning);
		Consider(HitData.DamageType.Spirit);
		switch (bestType)
		{
		case HitData.DamageType.Blunt:
			damage.m_blunt += amount;
			break;
		case HitData.DamageType.Slash:
			damage.m_slash += amount;
			break;
		case HitData.DamageType.Pierce:
			damage.m_pierce += amount;
			break;
		case HitData.DamageType.Fire:
			damage.m_fire += amount;
			break;
		case HitData.DamageType.Frost:
			damage.m_frost += amount;
			break;
		case HitData.DamageType.Lightning:
			damage.m_lightning += amount;
			break;
		case HitData.DamageType.Spirit:
			damage.m_spirit += amount;
			break;
		}
		void Consider(HitData.DamageType type)
		{
			float num = Effectiveness(mods.GetModifier(type));
			if (num > bestScore)
			{
				bestScore = num;
				bestType = type;
			}
		}
	}

	private static float Effectiveness(HitData.DamageModifier modifier)
	{
		switch (modifier)
		{
		case HitData.DamageModifier.Immune:
		case HitData.DamageModifier.Ignore:
			return 0f;
		case HitData.DamageModifier.VeryResistant:
			return 0.25f;
		case HitData.DamageModifier.Resistant:
			return 0.5f;
		case HitData.DamageModifier.SlightlyResistant:
			return 0.75f;
		case HitData.DamageModifier.SlightlyWeak:
			return 1.25f;
		case HitData.DamageModifier.Weak:
			return 1.5f;
		case HitData.DamageModifier.VeryWeak:
			return 2f;
		default:
			return 1f;
		}
	}
}
