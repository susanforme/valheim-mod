namespace AllInOne.Angling;

public readonly struct Tackle(float barBonus = 0f, float drainScale = 1f, float clingStrength = 0f, float bounceScale = 1f, float doubleChance = 0f, int qualityBonus = 0, bool treasureHunter = false)
{
	public readonly float BarBonus = barBonus;

	public readonly float DrainScale = drainScale;

	public readonly float ClingStrength = clingStrength;

	public readonly float BounceScale = bounceScale;

	public readonly float DoubleChance = doubleChance;

	public readonly int QualityBonus = qualityBonus;

	public readonly bool TreasureHunter = treasureHunter;
}
