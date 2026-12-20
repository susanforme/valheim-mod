using EpicLoot.MagicItemEffects.Shards;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public class SE_ShockingChargeIndicator : StatusEffect
{
	public override string GetIconText()
	{
		int currentCharges = EikthyrShockingCharge.CurrentCharges;
		if (currentCharges <= 0)
		{
			return "";
		}
		return $"{currentCharges}/{EikthyrShockingCharge.MaxChargeCount}";
	}

	public override bool IsDone()
	{
		if (EikthyrShockingCharge.CurrentCharges > 0 && !(Player.m_localPlayer == null))
		{
			return !Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.ShockingCharge);
		}
		return true;
	}
}
