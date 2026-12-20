namespace EpicLoot.MagicItemEffects.Shards;

public static class BlockAsDodgeAsBlock
{
	public static readonly Skills.SkillType[] type = new Skills.SkillType[2]
	{
		Skills.SkillType.Blocking,
		Skills.SkillType.Dodge
	};

	public static readonly Skills.SkillType[] asType = new Skills.SkillType[2]
	{
		Skills.SkillType.Blocking,
		Skills.SkillType.Dodge
	};

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.BlockAsDodgeAsBlock, (float value) =>
		{
			Player localPlayer = Player.m_localPlayer;
			if (!(localPlayer == null))
			{
				float skillFactor = localPlayer.m_skills.GetSkillFactor(Skills.SkillType.Blocking);
				float num = (int)(localPlayer.m_skills.GetSkillFactor(Skills.SkillType.Dodge) * value);
				float num2 = (int)(skillFactor * value);
				return new object[3] { value, num, num2 };
			}
			return new object[3] { value, 0f, 0f };
		});
	}
}
