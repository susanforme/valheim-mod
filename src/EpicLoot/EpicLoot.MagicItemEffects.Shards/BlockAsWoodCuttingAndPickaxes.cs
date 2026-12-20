namespace EpicLoot.MagicItemEffects.Shards;

public static class BlockAsWoodCuttingAndPickaxes
{
	public static readonly Skills.SkillType[] type = new Skills.SkillType[1] { Skills.SkillType.Blocking };

	public static readonly Skills.SkillType[] asType = new Skills.SkillType[2]
	{
		Skills.SkillType.WoodCutting,
		Skills.SkillType.Pickaxes
	};

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.BlockAsWoodCuttingAndPickaxes, (float value) =>
		{
			Player localPlayer = Player.m_localPlayer;
			if (!(localPlayer == null))
			{
				float skillFactor = localPlayer.m_skills.GetSkillFactor(Skills.SkillType.WoodCutting);
				float skillFactor2 = localPlayer.m_skills.GetSkillFactor(Skills.SkillType.Pickaxes);
				int num = (int)((skillFactor + skillFactor2) * value);
				return new object[2] { value, num };
			}
			return new object[2] { value, 0 };
		});
	}
}
