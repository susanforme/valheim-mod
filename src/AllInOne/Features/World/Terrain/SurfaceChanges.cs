using System;
using System.Collections.Generic;

namespace AllInOne;

// References identify a loaded tile. A replacement at the same coordinates has
// its own lifetime. Keep changes raised by a callback for the next drain.
internal sealed class SurfaceChanges<T>(Action<T> refresh) where T : class
{
	private readonly HashSet<T> pending = new();
	private readonly List<T> batch = new();
	private bool draining;

	internal bool Mark(T tile) => pending.Add(tile);

	internal void Forget(T tile) => pending.Remove(tile);

	internal void Flush(T tile)
	{
		// Consume before calling into the game. An edit after this point is a
		// new surface, even if it arrives within the same frame as this flush.
		if (pending.Remove(tile)) refresh(tile);
	}

	internal void Flush()
	{
		if (draining || pending.Count == 0) return;
		draining = true;
		try
		{
			batch.AddRange(pending);
			for (int i = 0; i < batch.Count; i++) Flush(batch[i]);
		}
		finally
		{
			batch.Clear();
			draining = false;
		}
	}

	internal void Clear()
	{
		pending.Clear();
		batch.Clear();
	}
}
