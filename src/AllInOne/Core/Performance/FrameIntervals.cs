using System;

namespace AllInOne;

// Debug only. A fixed histogram avoids storing or sorting entire play sessions.
// The final bucket contains all intervals of at least one second.
internal sealed class FrameIntervals
{
	private readonly int[] buckets = new int[4001];
	internal int Count, Long, OverBudget;
	internal double Peak;

	internal void Add(float seconds, bool overBudget)
	{
		if (!(seconds > 0) || float.IsInfinity(seconds)) return;
		double ms = seconds * 1000d;
		buckets[(int)Math.Min(4000, ms * 4 + .5)]++;
		Count++;
		if (seconds > .025f) Long++;
		if (overBudget) OverBudget++;
		if (ms > Peak) Peak = ms;
	}

	internal double P99
	{
		get
		{
			int rank = Count - Count / 100;
			for (int i = 0; i < buckets.Length; ++i)
				if ((rank -= buckets[i]) <= 0) return i * .25;
			return 0;
		}
	}

	internal void Clear()
	{
		Array.Clear(buckets, 0, buckets.Length);
		Count = Long = OverBudget = 0;
		Peak = 0;
	}
}
