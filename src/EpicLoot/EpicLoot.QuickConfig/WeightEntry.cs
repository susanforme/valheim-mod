namespace EpicLoot.QuickConfig;

internal sealed class WeightEntry
{
	internal int Count;

	internal float Weight;

	internal WeightEntry Clone()
	{
		return new WeightEntry
		{
			Count = Count,
			Weight = Weight
		};
	}
}
