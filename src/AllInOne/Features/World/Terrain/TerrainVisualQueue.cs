using System;
using System.Collections.Generic;

namespace AllInOne;

// Only for work that can be replaced by a later view of the same tile.
// Keep FIFO order across frames, including when a busy tile is dirtied again.
internal sealed class TerrainVisualQueue<T>(Action<T> refresh) where T : class
{
	private readonly Queue<T> order = new();
	private readonly HashSet<T> pending = new();
	private int? last;

	internal void Schedule(T tile)
	{
		if (pending.Add(tile)) order.Enqueue(tile);
	}

	internal void Cancel(T tile)
	{
		if (pending.Remove(tile) && pending.Count == 0) order.Clear();
	}

	internal void Drain(int frame, Func<bool> available)
	{
		int limit = order.Count;
		while (limit-- > 0 && order.Count != 0)
		{
			T tile = order.Peek();
			if (!pending.Contains(tile))
			{
				order.Dequeue();
				continue;
			}
			// Even with no spare display budget, let one tile advance every
			// four frames. Unsigned subtraction also handles frame rollover.
			if (!available() && last.HasValue && unchecked((uint)(frame - last.Value)) < 4) break;
			order.Dequeue();
			pending.Remove(tile);
			last = frame;
			refresh(tile);
		}
	}

	internal void Clear()
	{
		pending.Clear();
		order.Clear();
		last = null;
	}
}
