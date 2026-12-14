namespace AllInOne.Angling;

public readonly struct DifficultyTuning(float difficulty, float barBonus, float fill, float drain, float escape)
{
	public readonly float Difficulty = difficulty;

	public readonly float BarBonus = barBonus;

	public readonly float Fill = fill;

	public readonly float Drain = drain;

	public readonly float Escape = escape;
}
