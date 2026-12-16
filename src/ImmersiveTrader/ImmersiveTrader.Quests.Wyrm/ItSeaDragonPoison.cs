namespace ImmersiveTrader.Quests.Wyrm;

internal sealed class ItSeaDragonPoison : SE_Poison
{
	public override void Setup(Character character)
	{
		SE_Poison sE_Poison = (ObjectDB.instance ? (ObjectDB.instance.GetStatusEffect(SEMan.s_statusEffectPoison) as SE_Poison) : null);
		if ((bool)sE_Poison)
		{
			m_icon = sE_Poison.m_icon;
			m_startEffects = sE_Poison.m_startEffects;
			m_tickEffect = sE_Poison.m_tickEffect;
		}
		base.Setup(character);
		AddDamage(25f);
	}
}
