using System;
using System.Diagnostics;
using UnityEngine;

namespace AllInOne;

// Main thread only. Keep formatting and logging outside the measured hot paths.
internal enum WorkKind { Containers, Materials, Ground, Buildings, Terrain, Scene, Spawn, Network, Grid, Save, Navigation, Solid, Support, Zones, Locations, SpawnCycle, SpawnPoint, SpawnCount, SpawnCreate }

internal static class PerformanceMetrics
{
	private struct Sample
	{
		internal long Calls, Total, Peak, Checked, Hits;
		internal int Pending;
	}

	private static readonly Sample[] Samples = new Sample[Enum.GetValues(typeof(WorkKind)).Length];
	private static float next;
	private static bool enabled;

	internal readonly struct Scope : IDisposable
	{
		private readonly WorkKind kind;
		private readonly long start;
		internal Scope(WorkKind kind)
		{
			this.kind = kind;
			start = Stopwatch.GetTimestamp();
		}

		public void Dispose()
		{
			if (start == 0) return;
			long ticks = Stopwatch.GetTimestamp() - start;
			ref var sample = ref Samples[(int)kind];
			sample.Calls++;
			sample.Total += ticks;
			sample.Peak = Math.Max(sample.Peak, ticks);
		}
	}

	internal static bool Enabled => enabled;

	// Worker totals are merged only by the main thread.
	internal static void Merge(WorkKind kind, long calls, long total, long peak, long items)
	{
		if (!enabled) return;
		ref var sample = ref Samples[(int)kind];
		sample.Calls += calls;
		sample.Total += total;
		sample.Peak = Math.Max(sample.Peak, peak);
		sample.Checked += items;
	}

	internal static Scope Measure(WorkKind kind) => enabled ? new Scope(kind) : default;

	internal static void Count(WorkKind kind, int inspected, int hits = 0, int pending = 0)
	{
		if (!enabled) return;
		ref var sample = ref Samples[(int)kind];
		sample.Checked += inspected;
		sample.Hits += hits;
		sample.Pending = pending;
	}

	internal static void Reset()
	{
		Array.Clear(Samples, 0, Samples.Length);
		CommunityPatch.SpawnQueries.ResetDiagnostics();
		CommunityPatch.SpawnTimings.Reset();
		FrameTrace.Reset();
		enabled = false;
		next = 0;
	}

	internal static void Poll()
	{
		if (!AllInOnePlugin.Log.DebugEnabled || !Settings.Ready)
		{
			if (enabled) Reset();
			return;
		}
		float now = Time.unscaledTime;
		if (!enabled)
		{
			enabled = true;
			next = now + 30;
			CommunityPatch.SpawnTimings.Report();
		}
		using var trace = FrameTrace.Measure(Phase.PerformanceLog);
		FrameTrace.Poll();
		if (now < next) return;
		next = now + 30;
		if (Samples[(int)WorkKind.SpawnCycle].Calls > 0) CommunityPatch.SpawnQueries.Report();
		double ms = 1000d / Stopwatch.Frequency;
		for (int i = 0; i < Samples.Length; ++i)
		{
			var s = Samples[i];
			Samples[i] = default;
			if (s.Calls > 0) AllInOnePlugin.Log.LogDebug(Loc.T("CommunityPatch.perf.sample",
				Loc.T("CommunityPatch.perf." + (WorkKind)i), s.Calls, s.Total * ms, s.Peak * ms, s.Checked, s.Hits, s.Pending));
		}
	}
}
