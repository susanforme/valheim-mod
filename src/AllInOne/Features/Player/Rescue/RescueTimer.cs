using System;
using System.Collections.Generic;

namespace AllInOne;

// Integrate work in server milliseconds before changing the active group. A new
// rescuer never multiplies work that was already performed by somebody else.
internal sealed class RescueTimer
{
	internal sealed class Hold
	{
		internal long Player, Last;
		internal ZDOID Character;
		internal float Health;
	}

	internal readonly List<Hold> Helpers = new();
	internal long Deadline;
	internal double Work { get; private set; }
	private long lastUpdate, hurryUntil;
	private const int Lease = 550;

	internal RescueTimer(long now, long deadline)
	{
		lastUpdate = now;
		Deadline = deadline;
	}

	// Sum of 1 + r + r² + ... + r^(n-1). The synchronized ratio is below one.
	internal static double Speed(int count, int percent)
	{
		if (count <= 1) return count;
		double ratio = percent / 100d;
		return (1 - Math.Pow(ratio, count)) / (1 - ratio);
	}

	internal bool Advance(long now, int multiplier, int contribution)
	{
		if (now <= lastUpdate) return false;
		// A stalled tick may span the end of the last valid hold. Pause only
		// through that lease, once per interval regardless of the helper count.
		long heldUntil = lastUpdate;
		for (int i = Helpers.Count - 1; i >= 0; --i)
		{
			long until = Helpers[i].Last + Lease;
			heldUntil = Math.Max(heldUntil, Math.Min(now, until));
			if (now > until) Helpers.RemoveAt(i);
		}
		long fast = Math.Max(0, Math.Min(hurryUntil, now) - heldUntil);
		Deadline += heldUntil - lastUpdate - fast * (multiplier - 1);
		if (Helpers.Count == 0) Work = 0;
		else Work += (now - lastUpdate) * Speed(Helpers.Count, contribution);
		bool changed = heldUntil > lastUpdate || fast > 0;
		lastUpdate = now;
		return changed;
	}

	internal void Hurry(long now, bool active) => hurryUntil = active && Helpers.Count == 0 ? now + Lease : 0;

	internal void Pulse(long id, ZDOID character, float health, long now)
	{
		if (now >= Deadline || id == 0) return;
		hurryUntil = 0;
		foreach (var h in Helpers)
		{
			if (h.Player != id) continue;
			if (h.Character == character) h.Last = now;
			return;
		}
		Helpers.Add(new Hold { Player = id, Character = character, Last = now, Health = health });
	}

	internal void Stop(long id)
	{
		for (int i = Helpers.Count - 1; i >= 0; --i)
			if (Helpers[i].Player == id) Helpers.RemoveAt(i);
		if (Helpers.Count == 0) Work = 0;
	}

	internal void Clear()
	{
		Helpers.Clear();
		hurryUntil = 0;
		Work = 0;
	}

	internal bool Finished(long now, int seconds) =>
		Helpers.Count != 0 && now < Deadline && Work >= seconds * 1000L;
}
