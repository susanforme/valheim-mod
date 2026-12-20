using System;

namespace EpicLoot.LegendarySystem;

[Serializable]
public class DrawArrowInfo
{
	public string Model = "ArrowFrost/model";

	public float Length = 0.9f;

	public string Color = "#FFFFFF";

	public float Alpha = 0.3f;

	public float Rate = 60f;

	public float Size = 0.5f;

	public string Accent;

	public string AccentColor;

	public float AccentScale = 1f;

	public float LightIntensity = 0.8f;

	public float LightRange = 2f;
}
