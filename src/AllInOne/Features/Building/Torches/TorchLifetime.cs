using System;
using System.Collections.Generic;

namespace AllInOne;

// Keep only live session IDs. Neither unloading a view nor changing the recipe
// changes a torch's deadline. The insertion order also gives us the oldest per player.
internal sealed class TorchLifetime<T>
{
	internal const int Limit = 20;
	private readonly List<(T Id, long Player, long Until)> live = new();

	internal int Count => live.Count;
	internal void Clear() => live.Clear();

	internal bool Contains(T id) => Find(id) >= 0;

	private int Find(T id)
	{
		for (int i = live.Count - 1; i >= 0; --i)
			if (EqualityComparer<T>.Default.Equals(live[i].Id, id)) return i;
		return -1;
	}

	internal void Add(T id, long player, long until, Action<T> destroy)
	{
		int count = 0;
		for (int i = live.Count - 1; i >= 0; --i)
			if (live[i].Player == player && ++count == Limit)
			{
				RemoveAt(i, destroy);
				break;
			}
		live.Add((id, player, until));
	}

	internal void Expire(long now, Action<T> destroy)
	{
		for (int i = live.Count - 1; i >= 0; --i)
			if (live[i].Until <= now) RemoveAt(i, destroy);
	}

	internal bool Remove(T id, Action<T> destroy)
	{
		int i = Find(id);
		if (i < 0) return false;
		RemoveAt(i, destroy);
		return true;
	}

	private void RemoveAt(int i, Action<T> destroy)
	{
		T id = live[i].Id;
		live.RemoveAt(i);
		destroy(id);
	}

	internal static int SecondsLeft(long until, long now) =>
		until <= now ? 0 : (int)((until - now - 1) / TimeSpan.TicksPerSecond + 1);
}
