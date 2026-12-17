using System;
using System.Diagnostics;

namespace AllInOne;

// Match the report's windows by frame start. Update observes the reference
// zone after the previous frame was consumed. Never merge two crossings.
internal static class CrossingTrace
{
	private struct Window
	{
		internal int Frames, Near, Far, BacklogNear, BacklogFar, Builds;
		internal double? FirstNear;
		internal long NearTicks, FarTicks, Terrain, Proxy, Effects, Sync, BuildTicks;
		internal double Duration, Peak;
		internal ulong Cycles;
	}

	// Reuse the plugin's timestamps. LateUpdate to the next poll also includes
	// the next frame's early physics, so this is not a render-thread timer.
	private struct Timing
	{
		internal int Count;
		internal long ToLate, ToNext;

		internal void Add(long poll, long late, long nextPoll)
		{
			Count++;
			ToLate += late - poll;
			ToNext += nextPoll - late;
		}
	}

	private static readonly (long Poll, long Late, long End)[] history = new (long, long, long)[128];
	private static int cursor, count, yields, overlaps, doubles;
	private static Timing before, after;

	private static readonly Window[] windows = new Window[3];
	private static int x, z, first, next, last;
	private static bool known, active;
	private static double elapsed;
	private static ulong cycles;

	internal static void Reset()
	{
		known = active = false;
		cursor = count = 0;
		cycles = 0;
	}

	internal static void Observe(int frame, int zoneX, int zoneZ)
	{
		if (known && frame == last) return;
		if (known && frame != unchecked(last + 1)) Reset();
		last = frame;
		if (known && (zoneX != x || zoneZ != z))
		{
			Array.Clear(windows, 0, windows.Length);
			active = true;
			first = next = frame;
			elapsed = 0;
			before = after = default;
			yields = overlaps = doubles = 0;
			long cutoff = history[(cursor + history.Length - 1) % history.Length].End - FrameBudget.Ticks(400);
			for (int i = 1; i <= count; ++i)
			{
				var row = history[(cursor + history.Length - i) % history.Length];
				if (row.Poll < cutoff) break;
				before.Add(row.Poll, row.Late, row.End);
			}
			cycles = CreationTrace.ReadCycles();
		}
		x = zoneX;
		z = zoneZ;
		known = true;
	}

	// Called only on the main thread, when the preceding worker totals arrive.
	internal static void Builds(int count, long ticks)
	{
		if (!active) return;
		ref var w = ref windows[(int)(elapsed / 400)];
		w.Builds += count;
		w.BuildTicks += ticks;
	}

	internal static void Accumulate(int frame, float seconds, FrameTrace.Sample[] samples, long nextPoll, bool distantYield)
	{
		if (!known) return;
		if (frame != last || !(seconds > 0 && seconds < 1)) { Reset(); return; }
		long poll = samples[(int)Phase.PerformanceLog].Start;
		long late = samples[(int)Phase.AllInOneLateUpdate].Start;
		if (poll > 0 && poll <= late && late <= nextPoll)
		{
			history[cursor] = (poll, late, nextPoll);
			cursor = (cursor + 1) % history.Length;
			count = Math.Min(history.Length, count + 1);
			if (active && elapsed < 400) after.Add(poll, late, nextPoll);
		}
		else count = 0;
		if (!active) return;
		if (frame != next) { Reset(); return; }
		next++;
		ref var w = ref windows[(int)(elapsed / 400)];
		if (elapsed < 400)
		{
			int rebuilds = samples[(int)Phase.Regenerate].Calls;
			if (distantYield) yields++;
			if (rebuilds > 0 && samples[(int)Phase.DistantObject].Calls > 0) overlaps++;
			if (rebuilds > 1) doubles++;
		}
		w.Frames++;
		double duration = seconds * 1000d;
		w.Duration += duration;
		w.Peak = Math.Max(w.Peak, duration);
		if (samples[(int)Phase.NearObject].Calls > 0) w.FirstNear ??= elapsed;
		w.Near += samples[(int)Phase.NearObject].Calls;
		w.Far += samples[(int)Phase.DistantObject].Calls;
		w.NearTicks += samples[(int)Phase.CreateObjectsSorted].Total;
		w.FarTicks += samples[(int)Phase.CreateDistantObjects].Total;
		w.BacklogNear = Math.Max(w.BacklogNear, samples[(int)Phase.CreateObjectsSorted].Pending);
		w.BacklogFar = Math.Max(w.BacklogFar, samples[(int)Phase.CreateDistantObjects].Pending);
		w.Terrain += samples[(int)Phase.Regenerate].Total;
		w.Proxy += samples[(int)Phase.ProxyInstantiate].Total;
		w.Effects += samples[(int)Phase.EffectCreate].Total;
		w.Sync += samples[(int)Phase.TerrainSync].Total;
		ulong end = cycles == 0 ? 0 : CreationTrace.ReadCycles();
		if (end > cycles) w.Cycles += end - cycles;
		cycles = end;
		elapsed += duration;
		if (elapsed < 1200) return;
		active = false;
		double ms = 1000d / Stopwatch.Frequency;
		for (int i = 0; i < windows.Length; ++i)
		{
			var row = windows[i];
			if (row.Frames == 0) continue;
			AllInOnePlugin.Log.LogDebug(string.Format("Crossing at frame {0}, zone ({1},{2}), window {3}–{4} ms, {5} frames, mean {6:F2} ms, peak {7:F2} ms. Near objects {8}, first in window at {21:F1} ms after crossing, loop {9:F2} ms, peak pending {10}. Distant objects {11}, loop {12:F2} ms, peak pending {13}. Terrain rebuild {14:F2} ms, synchronous requests {15:F2} ms, completed grid jobs {16} in {17:F2} ms, proxy cloning {18:F2} ms, effect creation {19:F2} ms, main thread CPU cycles {20}.", first, x, z,
				i * 400, (i + 1) * 400, row.Frames, row.Duration / row.Frames, row.Peak,
				row.Near, row.NearTicks * ms, row.BacklogNear, row.Far, row.FarTicks * ms, row.BacklogFar,
				row.Terrain * ms, row.Sync * ms, row.Builds, row.BuildTicks * ms, row.Proxy * ms, row.Effects * ms, row.Cycles,
				row.FirstNear ?? -1));
		}
		double Mean(long ticks, int n) => n == 0 ? -1 : ticks * ms / n;
		AllInOnePlugin.Log.LogDebug(string.Format(
			"Crossing split at frame {0} (400 ms, Update to LateUpdate / LateUpdate to next Update). " +
			"Before {1} frames {2:F2}/{3:F2} ms, after {4} frames {5:F2}/{6:F2} ms. " +
			"After crossing: terrain yields={7}, distant overlaps={8}, multiple rebuilds={9}.", first,
			before.Count, Mean(before.ToLate, before.Count), Mean(before.ToNext, before.Count),
			after.Count, Mean(after.ToLate, after.Count), Mean(after.ToNext, after.Count), yields, overlaps, doubles));
	}
}
