using System;

namespace ImmersiveTrader;

public static class RewardScaling
{
	public static float GetBiomeMultiplier(int sourceBiomeTier, int targetBiomeTier)
	{
		return Math.Abs(sourceBiomeTier - targetBiomeTier) switch
		{
			0 => 1f,
			1 => 1.25f,
			2 => 1.5f,
			3 => 1.75f,
			_ => 2f,
		};
	}

	public static float GetDistanceMultiplier(float metres)
	{
		if (metres < 1000f)
		{
			return 1f;
		}
		if (metres < 2000f)
		{
			return 1.3f;
		}
		if (metres < 3000f)
		{
			return 1.6f;
		}
		if (metres < 4000f)
		{
			return 1.9f;
		}
		if (metres < 7500f)
		{
			return 2.2f;
		}
		return 2.5f;
	}

	public static int GetRewardAmount(int baseAmount, int sourceBiomeTier, int targetBiomeTier, float metres)
	{
		return Math.Max(1, (int)Math.Round((float)baseAmount * GetBiomeMultiplier(sourceBiomeTier, targetBiomeTier) * GetDistanceMultiplier(metres)));
	}

	public static float GetMultiplier(int sourceBiomeTier, int targetBiomeTier)
	{
		return GetBiomeMultiplier(sourceBiomeTier, targetBiomeTier);
	}
}
