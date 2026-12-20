using System;

namespace EpicLoot.LegendarySystem;

[Serializable]
public class WeaponGlowInfo
{
	public string Color = "#FFFFFF";

	public float Alpha = 0.3f;

	public float Rate = 40f;

	public float Size = 1f;

	public float Speed;

	public float Glints;

	public string GlintColor;

	public string Accent;

	public string AccentColor;

	public float AccentScale = 1f;

	public float LightIntensity = 0.8f;

	public float LightRange = 2.5f;
}
