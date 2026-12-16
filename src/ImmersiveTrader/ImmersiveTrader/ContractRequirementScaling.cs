using System;

namespace ImmersiveTrader;

public static class ContractRequirementScaling
{
	public static float MultiplierForLevel(int reputationLevel)
	{
		if (reputationLevel > 1)
		{
			return reputationLevel switch
			{
				2 => 0.9f,
				3 => 0.8f,
				4 => 0.7f,
				_ => 0.6f,
			};
		}
		return 1f;
	}

	public static int Scale(int baseRequired, int reputationLevel)
	{
		if (baseRequired <= 1)
		{
			return Math.Max(1, baseRequired);
		}
		return Math.Max(1, (int)Math.Ceiling((float)baseRequired * MultiplierForLevel(reputationLevel)));
	}
}
