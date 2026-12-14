namespace AllInOne.Angling;

public static class Presets
{
	public static DifficultyTuning Current => For(FishingModule.difficulty.Value);

	private static DifficultyTuning For(FishingModule.DifficultyPreset preset)
	{
		return preset switch
		{
			FishingModule.DifficultyPreset.Relaxed => new DifficultyTuning(0.7f, 48f, 1.35f, 0.55f, 0.35f),
			FishingModule.DifficultyPreset.Casual => new DifficultyTuning(0.88f, 24f, 1.15f, 0.8f, 0.7f),
			FishingModule.DifficultyPreset.Challenging => new DifficultyTuning(1f, -14f, 0.95f, 1.15f, 1.2f),
			FishingModule.DifficultyPreset.Brutal => new DifficultyTuning(1f, -26f, 0.9f, 1.3f, 1.45f),
			_ => new DifficultyTuning(1f, 0f, 1f, 1f, 1f),
		};
	}
}
