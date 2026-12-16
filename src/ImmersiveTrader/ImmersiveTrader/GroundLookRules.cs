using System;

namespace ImmersiveTrader;

internal static class GroundLookRules
{
	internal const float Ash = 0.1f;

	internal const float Lava = 0.8f;

	internal static float Over(float r, float g, float b, float a, float mask)
	{
		float num = 1f - Math.Max(Math.Max(Math.Abs(r - 1f), Math.Abs(g)), Math.Max(Math.Abs(b), Math.Abs(a - 1f)));
		if (!(num <= 0f))
		{
			return 0.1f * num + 0.8f * num * mask;
		}
		return 0f;
	}

	internal static float Share(float distance, float reach, float spare, float back)
	{
		if (!(distance <= reach + spare))
		{
			if (!(distance >= reach + spare + back))
			{
				return 1f - (distance - reach - spare) / back;
			}
			return 0f;
		}
		return 1f;
	}
}
