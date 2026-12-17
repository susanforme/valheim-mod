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

	private static readonly Window[] windows = new Window[3];
	private static int x, z, first, next, last;
	private static bool known, active;
	private static double elapsed;
	private static ulong cycles;

	internal static void Reset()
	{
		known = active = false;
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

	internal static void Accumulate(int frame, float seconds, FrameTrace.Sample[] samples)
	{
		if (!active) return;
		if (frame != next || !(seconds > 0 && seconds < 1)) { Reset(); return; }
		next++;
		ref var w = ref windows[(int)(elapsed / 400)];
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
			AllInOnePlugin.Log.LogDebug(Loc.T("CommunityPatch.perf.crossing", first, x, z,
				i * 400, (i + 1) * 400, row.Frames, row.Duration / row.Frames, row.Peak,
				row.Near, row.NearTicks * ms, row.BacklogNear, row.Far, row.FarTicks * ms, row.BacklogFar,
				row.Terrain * ms, row.Sync * ms, row.Builds, row.BuildTicks * ms, row.Proxy * ms, row.Effects * ms, row.Cycles,
				row.FirstNear ?? -1));
		}
	}
}
