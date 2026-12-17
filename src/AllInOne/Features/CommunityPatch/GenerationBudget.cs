using System.Diagnostics;

namespace AllInOne.CommunityPatch;

// An early scene pass is useful only if the last one actually made progress.
// Keep the game's timer, list rebuild and ownership checks, never replay a ZDO.
internal struct ScenePacingHint
{
	internal const float Normal = 1f / 30f;
	internal const int Threshold = 128;
	private double cost;
	internal void Complete(int candidates, int created, long elapsed)
	{
		cost = created > 0 && candidates - created >= Threshold && elapsed > 0
			? elapsed * (1000d / Stopwatch.Frequency) : 0;
	}

	internal bool Ready => cost > 0 && cost < 1000d / 60;
	internal bool Fits(double intervalMs) =>
		Ready && intervalMs > 0 && intervalMs + cost < 1000d / 60;

	internal float Interval(double intervalMs)
	{
		// A single fast frame after a hitch is insufficient to resume catch-up.
		// Require a fresh normal pass before accelerating again.
		if (!(intervalMs > 0 && intervalMs < 1000d / 60)) cost = 0;
		if (!Fits(intervalMs)) return Normal;
		// Limit additional scene work to an estimated 80 ms per second of
		// main-thread time. Cheap passes can run at 60 Hz. A 5 ms pass gets
		// at most 16 extra opportunities, even on a very fast display.
		return (float)(1d / System.Math.Min(60d, 30d + 80d / cost));
	}
}

// Sorting large backlogs can itself take several milliseconds. Start at the
// first eligible object so a long scan does not throttle every pass to one.
internal struct CreationBudget(int milliseconds, int count = 0)
{
	private readonly long duration = FrameBudget.Ticks(milliseconds);
	private readonly int maximum = count;
	private long deadline;
	internal long PassStart { get; set; }
	internal int Candidates { get; set; }
	internal bool NearListReady;
	internal int Created { get; set; }
	internal bool Protected;
	internal bool Active => duration > 0 || maximum > 0;

	internal bool Started => deadline != 0;
	internal bool Waiting => duration > 0 && deadline == 0;
	internal void Start(long ticks, double availableMs = double.PositiveInfinity)
	{
		if (!Waiting) return;
		long available = double.IsPositiveInfinity(availableMs) ? duration : FrameBudget.Ticks(System.Math.Max(0, availableMs));
		deadline = ticks + System.Math.Min(duration, available);
	}

	// Called only at vanilla quota checks, never in place of CreateObject.
	internal int Limit(int original, long ticks, bool distant = false)
	{
		if (!distant && Protected) return original;
		if (deadline > 0 && ticks >= deadline) return 0;
		// The near loop stops at >= quota. The distant loop stops at > quota,
		// and both use the same running count.
		return maximum <= 0 ? original : System.Math.Min(original, maximum - (distant ? 1 : 0));
	}

	internal int Quota(int original, bool distant) =>
		Limit(original, deadline == 0 ? 0 : Stopwatch.GetTimestamp(), distant);
}

// The vanilla distant loop uses 'created > max', both on entry and after
// each success. Lift only the entry check after four soft-budget deferrals.
// The second check still sees the normal cap so this buys just one object.
internal struct DistantTurn
{
	private int skipped;

	internal bool Take(bool queued, int created, int vanilla, int soft)
	{
		if (!queued || created <= soft) { skipped = 0; return false; }
		if (created > vanilla) return false;
		if (skipped < 4) { skipped++; return false; }
		skipped = 0;
		return true;
	}
}

internal struct RestoreBudget
{
	private int? last;

	// Only cold, distant snapshots compete for a slot. Four busy frames
	// unlock progress, but never flush the entire waiting group together.
	internal bool Allow(int frame, bool nearby, bool busy, ref int? waiting)
	{
		if (!nearby && (last == frame || busy && (!waiting.HasValue || unchecked((uint)(frame - waiting.Value)) < 4)))
		{
			waiting ??= frame;
			return false;
		}
		last = frame;
		waiting = null;
		return true;
	}
}

// Only optional late updates enter this budget. The pending request remains
// on the game's own tile until it runs or a synchronous rebuild supersedes it.
internal struct TileBudget
{
	private int frame, used;

	internal bool Allow(int now, int limit, bool urgent, ref int? firstWait, bool busy = false)
	{
		if (frame != now) { frame = now; used = 0; }
		if (limit <= 0 || urgent || (!busy && used < limit) ||
			firstWait.HasValue && unchecked((uint)(now - firstWait.Value)) >= 4)
		{
			firstWait = null;
			used++;
			return true;
		}
		firstWait ??= now;
		return false;
	}
}

// Only the prefab hash survives a pass. A transient spike decays on subsequent
// samples. Do not allocate entries for the long tail of cheap objects.
internal sealed class PrefabCosts
{
	private readonly System.Collections.Generic.Dictionary<int, double> milliseconds = new();
	private int waits;
	internal bool YieldedToTerrain => waits == 4;

	internal void Reset()
	{
		milliseconds.Clear();
		waits = 0;
	}

	internal void Observe(int id, long elapsed)
	{
		if (id == 0 || elapsed <= 0) return;
		double sample = System.Math.Min(16, elapsed * (1000d / Stopwatch.Frequency));
		bool known = milliseconds.TryGetValue(id, out double previous);
		if (known) sample = .75 * previous + .25 * sample;
		if (sample < 1)
		{
			if (known) milliseconds.Remove(id);
			return;
		}
		if (!known && milliseconds.Count >= 256) milliseconds.Clear();
		milliseconds[id] = sample;
	}

	// Preserve near order: the first eligible object can always progress.
	// Distant work can wait on slow frames, but never indefinitely. The
	// vanilla entry quota has already been checked, including DistantTurn.
	internal bool Delay(int id, bool distant, bool started, double interval, double remaining, bool forced,
		bool busy = false, bool rebuilt = false)
	{
		bool known = milliseconds.TryGetValue(id, out double cost);
		// Distant clones around 1 ms can spend most of that inside
		// ParticleSystemRenderer.AwakeFromLoad. Yield at most once for
		// this tier, and never change the near-object policy for it.
		if (known && cost < 2)
		{
			if (!distant) return false;
			bool collision = rebuilt || interval + cost >= 1000d / 60 || started && remaining < cost;
			waits = !forced && waits == 0 && collision ? 1 : 0;
			return waits != 0;
		}
		if (!known || forced ||
			(!started || remaining >= cost) && (!distant || !busy && !rebuilt && remaining > 0 && interval + cost < 1000d / 60))
		{
			if (distant) waits = 0;
			return false;
		}
		if (!distant) return started;
		// The fourth pass often coincides with SpawnZone enabling a heightmap.
		// Give that rebuild one pass of its own. The next eligible pass must run.
		if (++waits <= (rebuilt ? 4 : 3)) return true;
		waits = 0;
		return false;
	}
}
