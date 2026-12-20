namespace EpicLoot.Compendium;

public class MagicEffectTextInfo : MagicTextInfo
{
	public MagicEffectTextInfo(string topic)
		: base(topic)
	{
	}

	public override void Build(MagicPages instance)
	{
		if ((bool)Player.m_localPlayer)
		{
			StatSourceLines.BeginBuild();
			VitalsTextSection.Build(instance);
			OffenseTextSection.Build(instance);
			DefenseTextSection.Build(instance);
			ArmorTextSection.Build(instance);
			SkillsTextSection.Build(instance);
			EffectGroupsSection.Build(instance);
		}
	}
}
