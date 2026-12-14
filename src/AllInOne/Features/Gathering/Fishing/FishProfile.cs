namespace AllInOne.Angling;

public readonly struct FishProfile(float difficulty, FishMotion motion)
{
	public readonly float Difficulty = difficulty;

	public readonly FishMotion Motion = motion;
}
