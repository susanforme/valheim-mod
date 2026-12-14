using System;

namespace AllInOne;

// Coordinates are relative to the visible grid, excluding dedicated slot storage.
internal readonly struct InventoryLayout
{
	internal readonly int Rows;
	internal readonly int QuickRow;
	private readonly int gearFromBottom;
	private readonly int gearCount;

	internal InventoryLayout(int rows, int quickFromBottom, int gearFromBottom, int gearCount)
	{
		Rows = rows;
		QuickRow = rows > 1 && quickFromBottom > 0 ? Math.Max(1, rows - quickFromBottom) : -1;
		this.gearFromBottom = gearFromBottom;
		this.gearCount = gearCount;
	}

	internal bool IsEquipment(int y)
	{
		if (y <= 0 || y >= Rows || y == QuickRow || gearFromBottom <= 0) return false;
		int offset = Rows - y - gearFromBottom;
		return offset >= 0 && offset < gearCount;
	}

	internal bool IsReserved(int y) => y > 0 && (y == QuickRow || IsEquipment(y));

	internal static int AfterResize(int nativeRows, int requestedRows, int visibleRows) =>
		Math.Max(1, visibleRows + requestedRows - nativeRows);
}
