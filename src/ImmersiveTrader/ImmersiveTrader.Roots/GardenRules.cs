using System;

namespace ImmersiveTrader.Roots;

internal static class GardenRules
{
	internal const float SecondsPerUnit = 1200f;

	internal static float Tick(float progress, double elapsed, bool clockReady, bool wasAllowed, bool allowed, int level, int capacity, out int result)
	{
		return Advance(progress, clockReady ? elapsed : 0.0, allowed & wasAllowed, level, capacity, out result);
	}

	internal static float Advance(float progress, double elapsed, bool allowed, int level, int capacity, out int result)
	{
		result = level;
		if (level >= capacity)
		{
			return 0f;
		}
		if (float.IsNaN(progress) || float.IsInfinity(progress) || progress < 0f)
		{
			progress = 0f;
		}
		if (!allowed || double.IsNaN(elapsed) || double.IsInfinity(elapsed) || elapsed <= 0.0)
		{
			return progress;
		}
		double num = Math.Min((double)progress + elapsed, (double)(capacity - level) * 1200.0);
		int num2 = (int)(num / 1200.0);
		result = level + num2;
		if (result < capacity)
		{
			return (float)(num - (double)((float)num2 * 1200f));
		}
		return 0f;
	}
}
