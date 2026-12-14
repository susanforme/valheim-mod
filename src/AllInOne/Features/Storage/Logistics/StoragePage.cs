using System;

namespace AllInOne.Logistics;

// Page wide containers in horizontal strips, preserving the original row
// boundaries and leaving padding outside the chest non-interactive.
internal readonly struct StoragePage(int width, int height)
{
	internal const int Columns = 8, Rows = 3, Size = Columns * Rows;
	private int Across => Math.Max(1, (width + Columns - 1) / Columns);
	internal int Count => Across * Math.Max(1, (height + Rows - 1) / Rows);

	internal (int X, int Y) Slot(int page, int index)
	{
		int x = page % Across * Columns + index % Columns;
		int y = page / Across * Rows + index / Columns;
		return x < width && y < height ? (x, y) : (-1, -1);
	}
}
