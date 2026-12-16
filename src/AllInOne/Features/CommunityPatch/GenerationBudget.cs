using System.Diagnostics;

namespace AllInOne.CommunityPatch;

// PlaceLocations can call SpawnProxyLocation synchronously. Account for the
// outermost call once, including its still-running part at the delay check.
internal struct GenerationBudget
{
	private int frame, depth;
	private long started, spent;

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

	internal bool Exhausted(int now, long ticks, int milliseconds) =>
		milliseconds > 0 && frame == now &&
		spent + (depth > 0 ? ticks - started : 0) >= milliseconds * Stopwatch.Frequency / 1000;
}

// Sorting large backlogs can itself take several milliseconds. Start at the
// first eligible object so a long scan does not throttle every pass to one.
internal struct CreationBudget(int milliseconds, int count = 0)
{
	private readonly long duration = milliseconds * Stopwatch.Frequency / 1000;
	private readonly int maximum = count;
	private long deadline;
	internal bool Protected;
	internal bool Active => duration > 0 || maximum > 0;

	internal bool Waiting => duration > 0 && deadline == 0;
	internal void Start(long ticks)
	{
		if (Waiting) deadline = ticks + duration;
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
