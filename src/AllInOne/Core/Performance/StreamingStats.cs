using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace AllInOne;

// Main thread, one bounded window per PerformanceMetrics report. Names are
// resolved once per hash, not once per clone. Do not retain a ZDO or a view.
internal static class StreamingStats
{
	private sealed class Sample
	{
		internal string Name;
		internal Phase Kind;
		internal int Calls, Slow, VerySlow, PeakFrame;
		internal long Total, Peak, Before, After;
	}

	private static readonly Dictionary<(Phase, int), Sample> rows = new();
	private static readonly List<Sample> sorted = new();
	private static int near, far, forced, houses, staged, chunks, overflow;
	private static int serial, parallel, operations;

	internal static void Reset()
	{
		rows.Clear();
		sorted.Clear();
		near = far = forced = houses = staged = chunks = overflow = serial = parallel = operations = 0;
	}

	internal static void Deferred(bool distant)
	{
		if (!PerformanceMetrics.Enabled) return;
		if (distant) far++;
		else near++;
	}
	internal static void Forced() { if (PerformanceMetrics.Enabled) forced++; }
	internal static void House() { if (PerformanceMetrics.Enabled) houses++; }
	internal static void Staged(int count) { if (PerformanceMetrics.Enabled) { staged++; chunks += count; } }
	internal static void Replay(int count, bool threaded)
	{
		if (!PerformanceMetrics.Enabled) return;
		if (threaded) parallel++;
		else serial++;
		operations += count;
	}

	internal static bool First(Phase kind, int hash) => PerformanceMetrics.Enabled && rows.Count < 256 && !rows.ContainsKey((kind, hash));

	internal static string Clone(Phase kind, int hash, string name, long elapsed, long before, long after)
	{
		if (!PerformanceMetrics.Enabled) return null;
		if (!rows.TryGetValue((kind, hash), out var row))
		{
			if (rows.Count >= 256) { overflow++; return null; }
			rows.Add((kind, hash), row = new Sample { Kind = kind, Name = name });
		}
		row.Calls++;
		row.Total += elapsed;
		if (elapsed >= FrameBudget.Ticks(4)) row.Slow++;
		if (elapsed >= FrameBudget.Ticks(10)) row.VerySlow++;
		if (elapsed <= row.Peak) return null;
		row.Peak = elapsed;
		row.PeakFrame = Time.frameCount;
		row.Before = before;
		row.After = after;
		bool firstSlow = row.Slow == 1 && elapsed >= FrameBudget.Ticks(4);
		return firstSlow || (row.Calls == 1 && name == "Birch1") ? row.Name : null;
	}

	internal static void Report()
	{
		if (!PerformanceMetrics.Enabled) return;
		if (rows.Count + near + far + forced + houses + staged + serial + parallel == 0) return;
		sorted.AddRange(rows.Values);
		sorted.Sort((a, b) => b.Total.CompareTo(a.Total));
		const int limit = 12;
		AllInOnePlugin.Log.LogDebug(string.Format("Streaming through frame {0}. Predicted deferrals near {1}, distant {2}. Distant quota releases {3}, house deferrals {4}. Staged {5} cave zones with {6} chunks. Serial replays {7}, parallel replays {8}, operations {9}. Omitted {10} groups and {11} calls beyond capacity.",
			Time.frameCount, near, far, forced, houses, staged, chunks, serial, parallel, operations,
			Math.Max(0, rows.Count - limit), overflow));
		double ms = 1000d / Stopwatch.Frequency;
		for (int i = 0; i < Math.Min(limit, sorted.Count); i++)
		{
			var r = sorted[i];
			AllInOnePlugin.Log.LogDebug(string.Format("Instantiate {0} {1} ×{2} total {3:F2} ms, mean {4:F3} ms, ≥4 ms ×{5}, ≥10 ms ×{6}. Peak {7:F3} ms at frame {8}, before first timed Awake {9:F3} ms, after last timed Awake {10:F3} ms.",
				r.Kind, r.Name, r.Calls, r.Total * ms, r.Total * ms / r.Calls, r.Slow, r.VerySlow,
				r.Peak * ms, r.PeakFrame, r.Before < 0 ? -1 : r.Before * ms, r.After < 0 ? -1 : r.After * ms));
		}
		Reset();
	}
}
