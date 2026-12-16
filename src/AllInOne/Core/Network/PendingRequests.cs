using System;
using System.Collections.Generic;

namespace AllInOne;

// Each channel has its own positive 32-bit sequence. Some protocols reserve
// negative numbers for cancellation, so never wrap a live sequence into them.
internal sealed class RequestSequence
{
	internal int Last { get; private set; }

	internal bool TryIssue(out int id)
	{
		id = 0;
		if (Last == int.MaxValue) return false;
		id = ++Last;
		return true;
	}

	internal bool TryAccept(int id)
	{
		if (id <= Last) return false;
		Last = id;
		return true;
	}

	internal void Reset() => Last = 0;
}

// Unity thread only. The caller owns the clock, timeout boundary, permissions
// and retry policy. Snapshot keys before callbacks that can send RPCs, add a new
// request or cancel one. Remove before releasing so a reply cannot consume it twice.
internal sealed class PendingRequests<TKey, TValue>(
	Func<TKey, TValue, float, bool> finished, Action<TKey, TValue> release = null)
{
	internal readonly Dictionary<TKey, TValue> Entries = new();
	private readonly List<TKey> keys = new();

	internal bool TryTake(TKey key, out TValue value)
	{
		if (!Entries.TryGetValue(key, out value)) return false;
		Entries.Remove(key);
		return true;
	}

	internal int Sweep(float now)
	{
		if (Entries.Count == 0 || keys.Count != 0) return 0;
		keys.AddRange(Entries.Keys);
		int count = 0;
		try
		{
			foreach (var key in keys)
			{
				if (!Entries.TryGetValue(key, out var value) || !finished(key, value, now)) continue;
				if (!Entries.TryGetValue(key, out var current) ||
					!EqualityComparer<TValue>.Default.Equals(value, current)) continue;
				Entries.Remove(key);
				count++;
				release?.Invoke(key, value);
			}
			return count;
		}
		finally { keys.Clear(); }
	}
}
