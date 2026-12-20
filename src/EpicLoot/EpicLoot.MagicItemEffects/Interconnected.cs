namespace EpicLoot.MagicItemEffects;

public static class Interconnected
{
	private static readonly Skills.SkillType[] BowsPartners = new Skills.SkillType[2]
	{
		Skills.SkillType.Axes,
		Skills.SkillType.Polearms
	};

	private static readonly Skills.SkillType[] BloodMagicPartners = new Skills.SkillType[2]
	{
		Skills.SkillType.Clubs,
		Skills.SkillType.Unarmed
	};

	private static readonly Skills.SkillType[] ElementalMagicPartners = new Skills.SkillType[2]
	{
		Skills.SkillType.Swords,
		Skills.SkillType.Spears
	};

	private static readonly Skills.SkillType[] BowsOnly = new Skills.SkillType[1] { Skills.SkillType.Bows };

	private static readonly Skills.SkillType[] BloodMagicOnly = new Skills.SkillType[1] { Skills.SkillType.BloodMagic };

	private static readonly Skills.SkillType[] ElementalMagicOnly = new Skills.SkillType[1] { Skills.SkillType.ElementalMagic };

	private static readonly Skills.SkillType[] CrossbowsOnly = new Skills.SkillType[1] { Skills.SkillType.Crossbows };

	private static readonly Skills.SkillType[] KnivesOnly = new Skills.SkillType[1] { Skills.SkillType.Knives };

	private static bool _computing;

	public static Skills.SkillType[] GetPartners(Skills.SkillType skill)
	{
		switch (skill)
		{
		case Skills.SkillType.Bows:
			return BowsPartners;
		case Skills.SkillType.Polearms:
		case Skills.SkillType.Axes:
			return BowsOnly;
		case Skills.SkillType.BloodMagic:
			return BloodMagicPartners;
		case Skills.SkillType.Clubs:
		case Skills.SkillType.Unarmed:
			return BloodMagicOnly;
		case Skills.SkillType.ElementalMagic:
			return ElementalMagicPartners;
		case Skills.SkillType.Swords:
		case Skills.SkillType.Spears:
			return ElementalMagicOnly;
		case Skills.SkillType.Crossbows:
			return KnivesOnly;
		case Skills.SkillType.Knives:
			return CrossbowsOnly;
		default:
			return null;
		}
	}

	public static int GetBonusLevels(Player player, Skills.SkillType skillType)
	{
		Skills.SkillType[] partners = GetPartners(skillType);
		if (partners == null || player == null || _computing)
		{
			return 0;
		}
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.Interconnected);
		if (totalActiveMagicEffectValue <= 0f || HeldSkill(player) != skillType)
		{
			return 0;
		}
		_computing = true;
		try
		{
			float num = 0f;
			Skills.SkillType[] array = partners;
			foreach (Skills.SkillType skillType2 in array)
			{
				float skillFactor = player.m_skills.GetSkillFactor(skillType2);
				if (skillFactor > num)
				{
					num = skillFactor;
				}
			}
			return (int)(num * totalActiveMagicEffectValue);
		}
		finally
		{
			_computing = false;
		}
	}

	private static Skills.SkillType HeldSkill(Player player)
	{
		ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
		if (currentWeapon == null)
		{
			return Skills.SkillType.None;
		}
		Skills.SkillType skillType = currentWeapon.m_shared.m_skillType;
		if (skillType == Skills.SkillType.Bows && ElementalArchery.IsRemapping)
		{
			return Skills.SkillType.ElementalMagic;
		}
		return skillType;
	}
}
