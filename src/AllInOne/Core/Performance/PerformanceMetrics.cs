using System;
using System.Diagnostics;
using UnityEngine;

namespace AllInOne;

// Main thread only. Keep formatting and logging outside the measured hot paths.
internal enum WorkKind { Containers, Materials, Ground, Buildings, Terrain, Scene, Spawn, Network, Grid, Save, Navigation, Solid, Support, Zones, Locations, SpawnCycle, SpawnPoint, SpawnCount, SpawnCreate,
	InventoryGrid, RecipePanel, RecipeTooltip, CaveDensity, CaveClip, CollisionIndices, BatchUV }

internal static class PerformanceMetrics
{
	private struct Sample
	{
		internal long Calls, Total, Peak, Checked, Hits;
		internal int Pending;
	}

	private static readonly Sample[] Samples = new Sample[Enum.GetValues(typeof(WorkKind)).Length];
	private static float next;
	// Workers only read the session token, never Unity config.
	private static volatile int session;
	private static int sequence;
	private static bool tracking;

	// Config callbacks may run outside Update. Stop immediately and drain on the main thread.
	internal static void Stop() => session = 0;
	internal static int Session => session;
	internal static bool Enabled => session != 0;

	// A timer can outlive a frame (mesh swap, teleport, background terrain).
	// A disabled or obsolete timer must not even read the clock on completion.
	internal readonly struct Timer
	{
		internal readonly int Session;
		internal readonly long Start;
		internal Timer(int token)
		{
			Session = token;
			Start = token == 0 ? 0 : Stopwatch.GetTimestamp();
		}

		internal bool Active => Session != 0 && Session == session;
		internal long ElapsedTicks => Active ? Stopwatch.GetTimestamp() - Start : 0;
		internal double ElapsedMilliseconds => ElapsedTicks * 1000d / Stopwatch.Frequency;
	}

	internal static Timer Start() => new(session);

	internal readonly struct Scope(WorkKind kind) : IDisposable
	{
		private readonly Timer timer = Start();
		public void Dispose()
		{
			if (timer.Active) Record(kind, timer.ElapsedTicks);
		}
	}

	// FrameTrace can publish its exact elapsed interval to the rolling summary.
	internal static void Record(WorkKind kind, long ticks, int inspected = 0, bool hit = false)
	{
		if (!Enabled) return;
		ref var sample = ref Samples[(int)kind];
		sample.Calls++;
		sample.Total += ticks;
		sample.Peak = Math.Max(sample.Peak, ticks);
		sample.Checked += inspected;
		if (hit) sample.Hits++;
	}

	// Worker totals are merged only by the main thread.
	internal static void Merge(WorkKind kind, long calls, long total, long peak, long items)
	{
		if (!Enabled) return;
		ref var sample = ref Samples[(int)kind];
		if (kind == WorkKind.Grid) CrossingTrace.Builds((int)calls, total);
		sample.Calls += calls;
		sample.Total += total;
		sample.Peak = Math.Max(sample.Peak, peak);
		sample.Checked += items;
	}

	internal static Scope Measure(WorkKind kind) => Enabled ? new Scope(kind) : default;

	internal static void Count(WorkKind kind, int inspected, int hits = 0, int pending = 0)
	{
		if (!Enabled) return;
		ref var sample = ref Samples[(int)kind];
		sample.Checked += inspected;
		sample.Hits += hits;
		sample.Pending = pending;
	}

	internal static void Reset()
	{
		Stop();
		tracking = false;
		Array.Clear(Samples, 0, Samples.Length);
		CommunityPatch.SpawnQueries.ResetDiagnostics();
		CommunityPatch.SpawnTimings.Reset();
		FrameTrace.Reset();
		StreamingStats.Reset();
		RenderTimings.Reset();
		next = 0;
	}

	internal static void Poll(bool playing = true)
	{
		if (tracking && !Enabled) Reset();
		if (!AllInOnePlugin.Log.DebugEnabled || !Settings.Ready)
		{
			if (Enabled) Reset();
			return;
		}
		float now = Time.unscaledTime;
		if (!Enabled)
		{
			if (unchecked(++sequence) == 0) ++sequence;
			tracking = true;
			session = sequence;
			next = now + 30;
			CommunityPatch.SpawnTimings.Report();
		}
		using var trace = FrameTrace.Measure(Phase.PerformanceLog);
		FrameTrace.Poll(playing, trace.Timer.Start);
		if (now < next) return;
		next = now + 30;
		FrameTrace.ReportIntervals();
		StreamingStats.Report();
		if (Samples[(int)WorkKind.SpawnCycle].Calls > 0) CommunityPatch.SpawnQueries.Report();
		double ms = 1000d / Stopwatch.Frequency;
		for (int i = 0; i < Samples.Length; ++i)
		{
			var s = Samples[i];
			Samples[i] = default;
			if (s.Calls > 0) AllInOnePlugin.Log.LogDebug(string.Format("{0} ran {1} times in {2:F2} ms total, peak {3:F2} ms, {4} checked, {5} hits, {6} pending.",
				(WorkKind)i, s.Calls, s.Total * ms, s.Peak * ms, s.Checked, s.Hits, s.Pending));
		}
	}
}
