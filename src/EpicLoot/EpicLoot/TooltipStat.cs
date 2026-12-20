using System;

namespace EpicLoot;

[Serializable]
public class TooltipStat
{
	public const string Bloodlust = "Bloodlust";

	public const string Indestructible = "Indestructible";

	public const string Percent = "Percent";

	public string Id = "";

	public string Variant;

	public float Value;

	public float? Secondary;

	public float? Min;

	public float? Max;

	public bool Modified;
}
