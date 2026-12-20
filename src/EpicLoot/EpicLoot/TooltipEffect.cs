using System;

namespace EpicLoot;

[Serializable]
public class TooltipEffect
{
	public string EffectType = "";

	public float Value;

	public string Text = "";

	public string Marker = "Plain";

	public float? RollMin;

	public float? RollMax;

	public string Detail;
}
