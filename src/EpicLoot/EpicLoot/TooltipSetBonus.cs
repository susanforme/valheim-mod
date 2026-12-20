using System;

namespace EpicLoot;

[Serializable]
public class TooltipSetBonus
{
	public int Count;

	public string EffectType = "";

	public float Value;

	public string Text = "";

	public bool Active;

	public int Tier = -1;

	public bool TierVaries;

	public string Detail;

	public string ActivationKey;
}
