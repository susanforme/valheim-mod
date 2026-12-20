namespace EpicLoot.MagicItemEffects;

public class SE_Frostwalker : StatusEffect
{
	public override string GetIconText()
	{
		return Frostwalker.GetSecondsLeftText();
	}

	public override bool IsDone()
	{
		return !Frostwalker.IsHoldingLocalPlayer;
	}
}
