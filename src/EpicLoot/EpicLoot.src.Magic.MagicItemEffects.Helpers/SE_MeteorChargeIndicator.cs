using EpicLoot.MagicItemEffects.Shards;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public class SE_MeteorChargeIndicator : StatusEffect
{
	public override string GetIconText()
	{
		int currentCharges = MeteorSummoner.CurrentCharges;
		if (currentCharges <= 0)
		{
			return "";
		}
		return $"{currentCharges}/{MeteorSummoner.MaxChargeCount}";
	}

	public override bool IsDone()
	{
		if (MeteorSummoner.CurrentCharges > 0 && !(Player.m_localPlayer == null))
		{
			return !Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.MeteorSummoner);
		}
		return true;
	}
}
