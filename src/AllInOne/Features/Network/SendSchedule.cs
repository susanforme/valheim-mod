using System;

namespace AllInOne.Networking;

// Credits are measured in peer visits, not bytes. Drop catch-up work after
// a stall instead of increasing the amount queued on the following frames.
internal struct SendSchedule
{
	private double fraction;
	private int next;

	internal int Take(int peers, float dt, float interval, int cap, out int first)
	{
		if (peers <= 0) { this = default; first = 0; return 0; }
		first = next % peers;
		if (!(dt > 0) || !(interval > 0)) return 0;
		double work = Math.Max(peers, Math.Min(15.0, peers * 1.5));
		double due = fraction + work * dt / interval;
		int count = due >= peers ? peers : (int)due;
		fraction = due >= peers + 1.0 ? 0 : due - count;
		if (cap > 0) count = Math.Min(count, cap);
		next = (first + count) % peers;
		return count;
	}
}
