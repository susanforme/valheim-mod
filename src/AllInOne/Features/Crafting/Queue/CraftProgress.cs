using System;

namespace AllInOne;

// The native timer can stop on cancellation, a failed payment or a real craft.
// Only a confirmed result may advance the queue or consume a recipe pin.
internal sealed class CraftProgress
{
	internal static bool OwnsQueue(bool craft, bool upgrade, bool display, bool native) =>
		!native && (upgrade || craft && !display);

	private int pending;
	private int completed;

	internal void Begin(int amount)
	{
		pending = amount;
		completed = 0;
	}

	internal int Record(float before, float after, bool executed, bool targetMatched)
	{
		float delta = after - before;
		if (!executed || !targetMatched || !(delta >= 1 && delta < int.MaxValue)) return 0;
		int count = (int)delta;
		if (pending > 0) completed = Math.Min(pending, count);
		return count;
	}

	internal int Finish()
	{
		int remaining = completed > 0 ? pending - completed : 0;
		Reset();
		return remaining;
	}

	internal void Reset() => Begin(0);
}
