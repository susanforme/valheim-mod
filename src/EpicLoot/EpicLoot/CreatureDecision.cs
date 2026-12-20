namespace EpicLoot;

public sealed class CreatureDecision
{
	public string Name;

	public CreatureFacts Facts;

	public string Biome;

	public string BiomeSource;

	public float HealthRatio;

	public CreatureClass Class;

	public string Template;

	public CreatureClassExtras Extras;

	public CreatureAction Action;

	public string Reason;

	public bool Disagrees;

	public bool IsCandidate
	{
		get
		{
			if (Action != CreatureAction.OwnTable)
			{
				return Action != CreatureAction.Excluded;
			}
			return false;
		}
	}
}
