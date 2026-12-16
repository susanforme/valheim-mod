using System;
using System.Collections.Generic;

namespace AllInOne;

// Main-thread broad phase only. Preserve registration order even when searches
// overlap. Never cache ownership, ward access, inventory or open/closed state.
internal sealed class ContainerIndex<T>(Func<T, (float X, float Z)> position, Predicate<T> stationary = null)
{
	// Bucket indices are registry ordinals, not object IDs. A structural change
	// invalidates the ordinals; a cart only needs a fresh position next frame.
	private const int BucketWidth = 32;
	private readonly Dictionary<(int X, int Z), List<int>> grid = new();
	private readonly Stack<List<int>> free = new();
	private readonly List<int> moving = new(), matches = new();
	private readonly List<(float X, float Z)> fixedPositions = new();
	private int auditFrame, auditCursor;
	internal bool CacheHit { get; private set; }
	private static int Bucket(float p) => (int)Math.Floor(p / BucketWidth);

	private void IndexNewBoxes()
	{
		for (int i = fixedPositions.Count; i < all.Count; i++)
		{
			var box = all[i];
			if (!stationary(box)) { moving.Add(i); fixedPositions.Add((float.NaN, float.NaN)); continue; }
			var p = position(box);
			fixedPositions.Add(p);
			var key = (Bucket(p.X), Bucket(p.Z));
			if (!grid.TryGetValue(key, out var group))
				grid.Add(key, group = free.Count > 0 ? free.Pop() : new List<int>());
			group.Add(i);
		}
	}

	// Furniture moves invalidate synchronously. Audit a slice of the stationary
	// registry for third-party moves that bypass the normal placement hooks.
	private void Audit()
	{
		if (auditFrame == snapshot || fixedPositions.Count == 0) return;
		auditFrame = snapshot;
		int budget = (fixedPositions.Count + 31) / 32;
		for (int n = 0; n < budget; n++)
		{
			if (auditCursor >= fixedPositions.Count) auditCursor = 0;
			int i = auditCursor++;
			var old = fixedPositions[i];
			if (float.IsNaN(old.X)) continue;
			var point = position(all[i]);
			if (point == old) continue;
			Invalidate();
			return;
		}
	}

	private bool CollectBuckets(Area area, float left, float right, float bottom, float top)
	{
		int x0 = Bucket(left), x1 = Bucket(right), z0 = Bucket(bottom), z1 = Bucket(top);
		if (stationary == null || all.Count < 64 || (x1 - x0 + 1) * (z1 - z0 + 1) > all.Count / 4) return false;
		Audit();
		IndexNewBoxes();
		if (moving.Count >= all.Count / 2) return false;
		matches.Clear();
		for (int x = x0; x <= x1; x++)
		for (int z = z0; z <= z1; z++)
		{
			if (!grid.TryGetValue((x, z), out var group)) continue;
			foreach (int index in group)
			{
				var p = fixedPositions[index];
				if (p.X >= left && p.X <= right && p.Z >= bottom && p.Z <= top) matches.Add(index);
			}
		}
		if (matches.Count + moving.Count >= all.Count * 3 / 4)
		{
			// A broad phase may include extra candidates. Keep dense scans linear.
			area.Boxes.AddRange(all);
			return true;
		}
		for (int i = 0; i < moving.Count; i++)
		{
			int ordinal = moving[i];
			if (i == mobilePositions.Count) mobilePositions.Add(position(all[ordinal]));
			var p = mobilePositions[i];
			if (p.X >= left && p.X <= right && p.Z >= bottom && p.Z <= top) matches.Add(ordinal);
		}
		matches.Sort();
		foreach (int ordinal in matches) area.Boxes.Add(all[ordinal]);
		return true;
	}

	private readonly List<(float X, float Z)> mobilePositions = new();
	private const int MaxAreas = 16;
	private const float Cell = 8f;
	private readonly HashSet<T> known = new();
	private readonly List<(float X, float Z)> positions = new();
	private sealed class Area
	{
		internal int Column, Row, Extent;
		internal readonly List<T> Boxes = new();
	}

	private readonly Area[] areas = new Area[MaxAreas];
	private int snapshot, first, count;
	private (int Column, int Row, int Extent, int Frame) dense;
	private bool borrowed;

	private List<T> all = new();
	internal List<T> All
	{
		get
		{
			borrowed = true;
			return all;
		}
	}

	// Unbounded and overflow queries borrow the ordered registry directly.
	// Keep the previous view alive if an Awake/OnDestroyed hook reenters.
	private void BeforeWrite()
	{
		if (borrowed) all = new List<T>(all);
		borrowed = false;
	}

	internal void Add(T box)
	{
		if (!known.Add(box)) return;
		BeforeWrite();
		all.Add(box);
		InvalidateViews();
	}

	internal void Remove(T box)
	{
		if (!known.Remove(box)) return;
		BeforeWrite();
		all.Remove(box);
		Invalidate();
	}

	internal void Prune(Predicate<T> expired)
	{
		if (borrowed && !all.Exists(expired)) return;
		BeforeWrite();
		if (all.RemoveAll(expired) == 0) return;
		known.Clear();
		foreach (var box in all) known.Add(box);
		Invalidate();
	}

	internal void Reset()
	{
		all = new();
		borrowed = false;
		known.Clear();
		fixedPositions.Clear();
		grid.Clear();
		moving.Clear();
		free.Clear();
		auditCursor = auditFrame = 0;
		positions.Clear();
		mobilePositions.Clear();
		dense = default;
		first = count = 0;
		Array.Clear(areas, 0, areas.Length);
	}

	internal void Invalidate()
	{
		foreach (var bucket in grid.Values)
		{
			bucket.Clear();
			if (free.Count < 256 && bucket.Capacity <= 512) free.Push(bucket);
		}
		grid.Clear();
		fixedPositions.Clear();
		moving.Clear();
		InvalidateViews();
	}

	private void InvalidateViews()
	{
		dense = default;
		positions.Clear();
		mobilePositions.Clear();
		// In-flight readers may still hold these lists. Recycle only next frame.
		first = count;
	}

	internal void Advance(int frame)
	{
		if (snapshot == frame) return;
		while (count > 0) areas[--count].Boxes.Clear();
		borrowed = false;
		positions.Clear();
		mobilePositions.Clear();
		first = 0;
		snapshot = frame;
	}

	// Borrow for one synchronous traversal. Callers recheck exact 3D distance
	// against the live transform. Moving ships/carts refresh on the next frame.
	internal List<T> Candidates(float x, float z, float radius, int frame, bool measure = false)
	{
		Advance(frame);
		if (measure) CacheHit = false;
		if (all.Count == 0 || !(radius > 0f) || radius > 4096f) return All;

		int column = (int)Math.Floor(x / Cell), row = (int)Math.Floor(z / Cell);
		int extent = (int)Math.Ceiling(radius / Cell);
		// If the query just included every loaded container, briefly skip
		// rebuilding that area. Returning all is safe even when objects move.
		if (dense.Extent == extent && dense.Column == column && dense.Row == row &&
			unchecked((uint)(frame - dense.Frame)) < 32) { if (measure) CacheHit = true; return All; }
		for (int i = count - 1; i >= first; i--)
		{
			var cached = areas[i];
			if (column == cached.Column && row == cached.Row && extent == cached.Extent) { if (measure) CacheHit = true; return cached.Boxes; }
		}
		// No lossy result cap. A scattered workload falls back to the original scan.
		if (count == MaxAreas) return All;
		var area = areas[count] ??= new Area();
		area.Column = column;
		area.Row = row;
		area.Extent = extent;

		float left = (column - extent) * Cell, right = (column + 1 + extent) * Cell;
		float bottom = (row - extent) * Cell, top = (row + 1 + extent) * Cell;
		if (!CollectBuckets(area, left, right, bottom, top))
		{
			for (int i = 0; i < all.Count; ++i)
			{
				var box = all[i];
				if (i == positions.Count) positions.Add(position(box));
				var point = positions[i];
				if (point.X >= left && point.X <= right && point.Z >= bottom && point.Z <= top) area.Boxes.Add(box);
			}
		}
		if (area.Boxes.Count == all.Count) dense = (column, row, extent, frame);
		++count;
		return area.Boxes;
	}
}
