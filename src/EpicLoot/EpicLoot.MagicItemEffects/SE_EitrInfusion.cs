namespace EpicLoot.MagicItemEffects;

public class SE_EitrInfusion : StatusEffect
{
	public override string GetIconText()
	{
		return StatusEffect.GetTimeString(EitrInfusion.SecondsLeft);
	}

	public override bool IsDone()
	{
		return !EitrInfusion.IsInfused;
	}
}
