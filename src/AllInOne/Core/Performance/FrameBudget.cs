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

	// Shared by both roles of a listen server. Optional work checks the balance.
	// Authoritative operations finish normally even when they overrun it.
	internal static FrameBudget Shared;
	private static double cadence, allowance, sceneAllowance;
	private static int updated;

	internal static void Reset()
	{
		Shared = default;
		cadence = allowance = sceneAllowance = 0;
		updated = -1;
	}

	// Run from Update, not FixedUpdate. Unscaled frame intervals include VSync
	// and GPU waits, so they are a pacing signal, never an estimate of CPU time.
	// Track sustained changes slowly on the way up. A hitch must not immediately
	// earn a larger slice on the next frame. No history buffer or per-task timer.
	internal static void Advance(int frameIndex, double intervalMs, double ceiling, bool dedicated)
	{
		if (!(ceiling > 0 && ceiling <= 10))
		{
			cadence = allowance = sceneAllowance = 0;
			return;
		}
		if (allowance > 0 && updated == frameIndex) return;
		updated = frameIndex;
		sceneAllowance = 0;
		double fastest = dedicated ? 1000d / 60 : 1000d / 240;
		const double slowest = 1000d / 30;
		if (!(intervalMs > 0 && intervalMs < 250))
			intervalMs = cadence > 0 ? cadence : 1000d / 60;
		double sample = Math.Min(slowest, Math.Max(fastest, intervalMs));
		if (cadence == 0) cadence = sample;
		double ratio = intervalMs / cadence;
		cadence += (sample - cadence) * (sample < cadence ? .2 : .015);
		double target = Math.Min(ceiling, cadence * .16);
		if (ratio > 1.2)
			allowance = Math.Max(Math.Min(.25, target), Math.Min(allowance, target) * (ratio > 1.6 ? .5 : .8));
		else
			allowance = allowance == 0 ? target : Math.Min(target, allowance + target * .05);
	}

	internal static bool Adaptive => allowance > 0;
	// The first fast frame after a hitch can still have a depleted budget.
	// Only discretionary heavy work yields during recovery.
	internal static bool Busy => Adaptive && allowance < cadence * .10;
	// A scene pass only runs every few frames. For a large, progressing queue
	// let it use a little more of this frame's ceiling, without feeding that
	// temporary allowance back into the pacing controller or other modules.
	internal static double CreationMs(bool catchUp, double ceiling)
	{
		if (!Adaptive || !catchUp || !(ceiling > 0)) return RemainingMs;
		double used = Shared.Used(Time.frameCount, Stopwatch.GetTimestamp()) * (1000d / Stopwatch.Frequency);
		if (used >= allowance) return 0;
		sceneAllowance = Math.Min(ceiling, Math.Max(allowance, 1.5));
		return Math.Max(0, sceneAllowance - used);
	}

	internal static double RemainingMs => !Adaptive ? double.PositiveInfinity :
		Math.Max(0, allowance - Shared.Used(Time.frameCount, Stopwatch.GetTimestamp()) * (1000d / Stopwatch.Frequency));

	internal static void EndShared(int now, long ticks)
	{
		Shared.End(now, ticks);
		if (Adaptive && PerformanceMetrics.Enabled && Shared.depth == 0 && Shared.frame == now)
			FrameTrace.Budget(Math.Max(allowance, sceneAllowance), Shared.spent);
	}

	internal readonly struct Slice : IDisposable
	{
		internal readonly long Start;
		internal Slice(long start)
		{
			Start = start;
			Shared.Begin(Time.frameCount, start);
		}

		internal long Deadline(double milliseconds) =>
			Shared.Deadline(Time.frameCount, Start, Adaptive ? Math.Min(allowance, milliseconds) : milliseconds);
		public void Dispose() => EndShared(Time.frameCount, Stopwatch.GetTimestamp());
	}

	internal static Slice Enter() => new(Stopwatch.GetTimestamp());
}
