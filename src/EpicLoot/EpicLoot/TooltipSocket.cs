using System;

namespace EpicLoot;

[Serializable]
public class TooltipSocket
{
	public string SourcePrefab = "";

	public int Rarity;

	public string EffectType = "";

	public float Value;

	public string Text = "";

	public string State = "Active";

	public float StackMultiplier = 1f;

	public string Removal = "Free";

	public string Detail;
}
