namespace ImmersiveTrader.Quests.Wyrm;

internal sealed class ItBrineFrost : SE_Frost
{
	public override void Setup(Character character)
	{
		SE_Frost sE_Frost = (ObjectDB.instance ? (ObjectDB.instance.GetStatusEffect(SEMan.s_statusEffectFrost) as SE_Frost) : null);
		if ((bool)sE_Frost)
		{
			m_icon = sE_Frost.m_icon;
			m_startEffects = sE_Frost.m_startEffects;
			m_frostSlowMultipliers = sE_Frost.m_frostSlowMultipliers;
		}
		base.Setup(character);
	}
}
