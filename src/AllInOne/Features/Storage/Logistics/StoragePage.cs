using System;

namespace AllInOne.Logistics;

// Page wide containers in horizontal strips, preserving the original row
// boundaries and leaving padding outside the chest non-interactive.
internal readonly struct StoragePage(int width, int height)
{
	internal const int Columns = 8, Rows = 4, Size = Columns * Rows;
	private int Across => Math.Max(1, (width + Columns - 1) / Columns);
	internal int Count => Across * Math.Max(1, (height + Rows - 1) / Rows);

	internal (int X, int Y) Slot(int page, int index)
	{
		int x = page % Across * Columns + index % Columns;
		int y = page / Across * Rows + index / Columns;
		return x < width && y < height ? (x, y) : (-1, -1);
	}
}

// In frame-local units. Vertical space may reduce the icon size, but must
// never pull the columns or the outside buttons away from the inventory.
internal readonly struct StorageLayout
{
	internal const float Width = 584, Inset = 12, Header = 46, ActionsLeft = Width + 6;
	internal const float ActionWidth = 56, ActionHeight = 42, ActionMargin = 6;
	internal static float ActionTop(int index) => index * (ActionHeight + 8) + (index >= 3 ? 10 : 0);
	internal static float ActionsHeight => ActionTop(5) + ActionHeight;
	internal float ActionsScale => Math.Min(1, (Height - 2 * ActionMargin) / ActionsHeight);
	internal readonly float First, Step, Row;
	internal float Height => Header * 2 + Row * StoragePage.Rows;
	internal float X(int column) => First + column * Step;

	internal StorageLayout(float first, float last, float available)
	{
		Step = (last - first) / (StoragePage.Columns - 1);
		First = first;
		if (!(Step > 0) || first < 0 || last > Width)
		{
			Step = (Width - 2 * Inset) / StoragePage.Columns;
			First = Inset + Step / 2;
		}
		Row = Math.Min(Step, Math.Max(1, (available - Header * 2) / StoragePage.Rows));
	}
}
