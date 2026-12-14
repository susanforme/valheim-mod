using System;
using System.Collections.Generic;

namespace AllInOne;

// Main-thread broad phase only. Preserve registration order even when searches
// overlap. Never cache ownership, ward access, inventory or open/closed state.
internal sealed class ContainerIndex<T>(Func<T, (float X, float Z)> position)
{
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
		Invalidate();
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
		positions.Clear();
		dense = default;
		first = count = 0;
		Array.Clear(areas, 0, areas.Length);
	}

	internal void Invalidate()
	{
		dense = default;
		positions.Clear();
		// In-flight readers may still hold these lists. Recycle only next frame.
		first = count;
	}

	internal void Advance(int frame)
	{
		if (snapshot == frame) return;
		while (count > 0) areas[--count].Boxes.Clear();
		borrowed = false;
		positions.Clear();
		first = 0;
		snapshot = frame;
	}

	// Borrow for one synchronous traversal. Callers recheck exact 3D distance
	// against the live transform. Moving ships/carts refresh on the next frame.
	internal List<T> Candidates(float x, float z, float radius, int frame)
	{
		Advance(frame);
		if (all.Count == 0 || !(radius > 0f) || radius > 4096f) return All;

		int column = (int)Math.Floor(x / Cell), row = (int)Math.Floor(z / Cell);
		int extent = (int)Math.Ceiling(radius / Cell);
		// If the query just included every loaded container, briefly skip
		// rebuilding that area. Returning all is safe even when objects move.
		if (dense.Extent == extent && dense.Column == column && dense.Row == row &&
			unchecked((uint)(frame - dense.Frame)) < 32) return All;
		for (int i = count - 1; i >= first; i--)
		{
			var cached = areas[i];
			if (column == cached.Column && row == cached.Row && extent == cached.Extent) return cached.Boxes;
		}
		// No lossy result cap. A scattered workload falls back to the original scan.
		if (count == MaxAreas) return All;
		var area = areas[count] ??= new Area();
		area.Column = column;
		area.Row = row;
		area.Extent = extent;

		float left = (column - extent) * Cell, right = (column + 1 + extent) * Cell;
		float bottom = (row - extent) * Cell, top = (row + 1 + extent) * Cell;
		for (int i = 0; i < all.Count; ++i)
		{
			var box = all[i];
			if (i == positions.Count) positions.Add(position(box));
			var point = positions[i];
			if (point.X >= left && point.X <= right && point.Z >= bottom && point.Z <= top) area.Boxes.Add(box);
		}
		if (area.Boxes.Count == all.Count) dense = (column, row, extent, frame);
		++count;
		return area.Boxes;
	}
}
