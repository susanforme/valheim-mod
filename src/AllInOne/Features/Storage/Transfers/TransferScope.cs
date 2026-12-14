using System;

namespace AllInOne.Logistics;

// The active chest and area targets have different authorization ranges.
internal readonly struct TransferScope(bool open, bool onlyCurrent, bool allowNearby, float range)
{
	internal bool Current => open;
	internal bool Nearby => !onlyCurrent && allowNearby && range > 0 && !float.IsInfinity(range);
	internal bool InRange(float squaredDistance) => Nearby && squaredDistance <= range * range;
	internal static (int Amount, int Projected) Refill(int target, int pending, int live, int available)
	{
		int current = Math.Max(pending, live);
		int amount = Math.Max(0, Math.Min(target - current, available));
		return (amount, current + amount);
	}
}

// Only the original waiting request may resume, even after a world switch.
internal sealed class TransferSession
{
	private int serial, active;
	internal bool Busy => active != 0;
	internal int Begin()
	{
		if (Busy) return 0;
		serial = serial == int.MaxValue ? 1 : serial + 1;
		return active = serial;
	}
	internal bool Current(int token) => token != 0 && token == active;
	internal void End(int token) { if (Current(token)) Reset(); }
	internal void Reset() => active = 0;
}
