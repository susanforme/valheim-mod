using System.Diagnostics;

namespace AllInOne.CommunityPatch;

// Sorting large backlogs can itself take several milliseconds. Start at the
// first eligible object so a long scan does not throttle every pass to one.
internal struct CreationBudget(int milliseconds, int count = 0)
{
	private readonly long duration = FrameBudget.Ticks(milliseconds);
	private readonly int maximum = count;
	private long deadline;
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

// Only optional late updates enter this budget. The pending request remains
// on the game's own tile until it runs or a synchronous rebuild supersedes it.
internal struct TileBudget
{
	private int frame, used;

	internal bool Allow(int now, int limit, bool urgent, ref int? firstWait)
	{
		if (frame != now) { frame = now; used = 0; }
		if (limit <= 0 || urgent || used < limit || firstWait.HasValue && now - firstWait.Value >= 4)
		{
			firstWait = null;
			used++;
			return true;
		}
		firstWait ??= now;
		return false;
	}
}
