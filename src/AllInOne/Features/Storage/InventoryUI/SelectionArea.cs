using System;
using System.Collections.Generic;

namespace AllInOne.Storage;

// Coordinates are grid indices, independent of zoom, scrolling and UI scale.
// Recompute from the pre-gesture set so shrinking a rectangle restores it.
internal sealed class SelectionArea
{
	private readonly HashSet<int> before = new();
	internal readonly HashSet<int> Selected = new();
	private int start, end, columns;
	private bool remove;

	internal void Clear()
	{
		Selected.Clear();
		before.Clear();
	}

	internal void Begin(int index, int width, bool additive)
	{
		before.Clear();
		if (additive) before.UnionWith(Selected);
		start = index;
		end = -1;
		columns = width;
		remove = before.Contains(index);
	}

	internal bool Extend(int index, Func<int, bool> selectable)
	{
		if (index == end || index < 0) return false;
		end = index;
		Selected.Clear();
		Selected.UnionWith(before);
		int left = Math.Min(start % columns, end % columns), right = Math.Max(start % columns, end % columns);
		int bottom = Math.Max(start, end) / columns;
		for (int y = Math.Min(start, end) / columns; y <= bottom; y++)
		for (int x = left; x <= right; x++)
		{
			int i = y * columns + x;
			if (remove) Selected.Remove(i);
			else if (selectable(i)) Selected.Add(i);
		}
		return true;
	}
}
