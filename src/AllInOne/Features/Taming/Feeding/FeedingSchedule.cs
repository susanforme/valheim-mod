using System;
using System.Collections.Generic;

namespace AllInOne.Domestication;

// A granted operation is exclusive until its four-second permit has expired.
// A longer pantry cooldown only limits automatic requests, never the player.
internal sealed class FeedingSchedule<T>
{
	private readonly Dictionary<T, (float BusyUntil, float LastAutomatic)> claims = new();
	private readonly List<T> expired = new();

	internal static bool HasMeal(long now, long last) => last > 0 && last <= now;

	internal static bool Hungry(long now, long last, float duration, bool wild = false) =>
		duration > 0 && last >= 0 && now > last && now <= DateTime.MaxValue.Ticks &&
		(wild && last == 0 || (now - last) / (double)TimeSpan.TicksPerSecond > duration);

	internal bool Blocked(T target, float now, bool automatic, float cooldown) =>
		claims.TryGetValue(target, out var entry) && (entry.BusyUntil > now ||
			automatic && now - entry.LastAutomatic < cooldown);

	internal bool Reserve(T target, float now, bool automatic, float cooldown)
	{
		if (Blocked(target, now, automatic, cooldown)) return false;
		float previous = claims.TryGetValue(target, out var claim) ? claim.LastAutomatic : float.NegativeInfinity;
		claims[target] = (now + 5f, automatic ? now : previous);
		return true;
	}

	internal void Prune(float now, float cooldown)
	{
		foreach (var pair in claims)
			if (pair.Value.BusyUntil <= now && now - pair.Value.LastAutomatic >= cooldown) expired.Add(pair.Key);
		foreach (var id in expired) claims.Remove(id);
		expired.Clear();
	}

	internal void Clear()
	{
		claims.Clear();
		expired.Clear();
	}
}
