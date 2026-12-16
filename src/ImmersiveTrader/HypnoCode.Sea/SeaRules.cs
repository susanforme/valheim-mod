namespace HypnoCode.Sea;

internal static class SeaRules
{
	internal const float Chance = 0.075f;

	internal const float ChanceNoCargo = 0.009375f;

	internal const float Ahead = 200f;

	internal const float Apart = 600f;

	internal const float Lasts = 900f;

	internal const float Fade = 20f;

	internal const float Ramp = 100f;

	internal const float FogRadius = 100f;

	internal const float WaveNear = 100f;

	internal const float WaveAfter = 20f;

	internal const float ReturnFar = 1000f;

	internal const float ShoalLeaves = 20f;

	internal const float CapturedFar = 1000f;

	internal const float ContractFar = 1000f;

	internal const float LeviathanClear = 300f;

	internal static readonly int[][] PirateSets = new int[5][]
	{
		new int[1],
		new int[1] { 1 },
		new int[1] { 2 },
		new int[2] { 0, 2 },
		new int[2] { 1, 2 }
	};

	internal static readonly string[] PirateSetNames = new string[5] { "ram", "board", "patrol", "ram+patrol", "board+patrol" };

	internal const float PairNear = 9f;

	internal const float PairFar = 45f;
}
