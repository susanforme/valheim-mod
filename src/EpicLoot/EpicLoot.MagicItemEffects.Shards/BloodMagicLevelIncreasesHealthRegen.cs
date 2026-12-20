namespace EpicLoot.MagicItemEffects.Shards;

public static class BloodMagicLevelIncreasesHealthRegen
{
	public static void Apply(SEMan seman, ref float regenMultiplier)
	{
		if (!(seman.m_character != Player.m_localPlayer))
		{
			float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.BloodMagicLevelIncreasesHealthRegen, 0.01f);
			if (!(totalActiveMagicEffectValue <= 0f))
			{
				Skills skills = Player.m_localPlayer.GetSkills();
				float num = ((skills != null) ? skills.GetSkillFactor(Skills.SkillType.BloodMagic) : 0f);
				regenMultiplier += totalActiveMagicEffectValue * num;
			}
		}
	}
}
