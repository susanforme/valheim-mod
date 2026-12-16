using System;
using System.Collections.Generic;
using System.Linq;

namespace ImmersiveTrader.Roots;

internal static class ProcessingRules
{
	internal const int Capacity = 12;

	internal const int FuelMax = 50;

	internal static List<string> Advance(ref float fuel, ref int tier, ref float progress, List<string> queue, float dt, float secondsPerFood, Func<string, int, string> outName)
	{
		List<string> list = new List<string>();
		if (fuel <= 0f || dt <= 0f)
		{
			return list;
		}
		float num = Math.Min(dt, fuel);
		fuel -= num;
		if (queue.Count > 0)
		{
			progress += num;
			while (queue.Count > 0 && progress >= secondsPerFood)
			{
				progress -= secondsPerFood;
				string text = outName(queue[0], tier);
				if (text != null)
				{
					list.Add(text);
				}
				queue.RemoveAt(0);
			}
			if (queue.Count == 0)
			{
				progress = 0f;
			}
		}
		else
		{
			progress = 0f;
		}
		if (fuel <= 0.001f)
		{
			fuel = 0f;
			tier = 0;
		}
		return list;
	}

	internal static int ChooseFuelTier(int burningTier, int[] haveCounts, bool best, out bool blockedByOther)
	{
		blockedByOther = false;
		if (burningTier > 0)
		{
			if (haveCounts[burningTier - 1] > 0)
			{
				return burningTier;
			}
			blockedByOther = Enumerable.Range(1, 3).Any((int t) => t != burningTier && haveCounts[t - 1] > 0);
			return 0;
		}
		List<int> list = (from t in Enumerable.Range(1, 3)
			where haveCounts[t - 1] > 0
			select t).ToList();
		if (list.Count == 0)
		{
			return 0;
		}
		if (!best)
		{
			return list.Min();
		}
		return list.Max();
	}

	internal static int RackIndex(int slot, int head, int queueCount)
	{
		int num = ((slot - head) % 12 + 12) % 12;
		if (num >= queueCount)
		{
			return -1;
		}
		return num;
	}

	internal static int ShelfIndex(int shelf, int queueCount)
	{
		if (shelf >= (queueCount + 3) / 4)
		{
			return -1;
		}
		return shelf * 4;
	}

	internal static int FuelSpace(float fuel, float secondsPerWood)
	{
		return (int)Math.Floor((50f * secondsPerWood - fuel) / secondsPerWood + 0.001f);
	}
}
