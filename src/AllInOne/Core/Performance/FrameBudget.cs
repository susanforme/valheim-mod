using System;
using System.Diagnostics;
using UnityEngine;

namespace AllInOne;

// Main thread. Charge only active work, not gaps between Update, terrain hooks
// and LateUpdate. A nested placement inside object creation is billed once.
internal struct FrameBudget
{
	private int frame, depth;
	private long started, spent;

	internal static long Ticks(double milliseconds) => (long)(milliseconds * Stopwatch.Frequency / 1000d);
	internal static bool Available(long deadline) => Stopwatch.GetTimestamp() < deadline;

	internal void Begin(int now, long ticks)
	{
		if (frame != now)
		{
			frame = now;
			depth = 0;
			spent = 0;
		}
		if (depth++ == 0) started = ticks;
	}

	internal void End(int now, long ticks)
	{
		if (frame == now && depth > 0 && --depth == 0) spent += ticks - started;
	}

	private readonly long Used(int now, long ticks) =>
		frame != now ? 0 : spent + (depth > 0 ? ticks - started : 0);

	internal readonly bool Exhausted(int now, long ticks, int milliseconds) =>
		milliseconds > 0 && Used(now, ticks) >= Ticks(milliseconds);

	internal readonly long Deadline(int now, long ticks, double milliseconds) =>
		ticks + Math.Max(0, Ticks(milliseconds) - Used(now, ticks));

	// Only optional visual work consults this balance. Client display settings
	// cannot throttle world generation, collision updates or network processing.
	internal static FrameBudget Shared;

	internal readonly struct Slice : IDisposable
	{
		internal readonly long Start;
		internal Slice(long start)
		{
			Start = start;
			Shared.Begin(Time.frameCount, start);
		}

		internal long Deadline(double milliseconds) => Shared.Deadline(Time.frameCount, Start, milliseconds);
		public void Dispose() => Shared.End(Time.frameCount, Stopwatch.GetTimestamp());
	}

	internal static Slice Enter() => new(Stopwatch.GetTimestamp());
}
