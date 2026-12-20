namespace EpicLoot;

public sealed class LootScalingContext
{
	public float EffectiveLevel { get; internal set; }

	public float LootSteps { get; internal set; }

	public float RarityExtra { get; internal set; }

	public LootScalingMath.ScalingParams Scaling { get; internal set; }

	public float[] Promote(float[] rarity)
	{
		return LootScalingMath.PromoteRarity(rarity, Scaling.RarityShift, Scaling.RarityFalloff, LootSteps, RarityExtra, Scaling.MaxRarity);
	}
}
