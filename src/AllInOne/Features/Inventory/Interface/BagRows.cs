using System;

namespace AllInOne.InventoryFeatures;

// Offsets are measured in rows below the fixed hotbar.
internal readonly struct BagRows(int count)
{
	internal const int Full = 4;
	internal const float Preview = .24f;
	internal readonly int Count = count;
	internal bool Scrollable => Count > Full;
	internal float Height => Scrollable ? Full + Preview : Count;
	internal float Travel => Count - Height;

	internal bool Visible(float offset, int row) => row == 0 || row > offset && row < offset + Height;

	internal float Step(float offset, int direction) =>
		Math.Max(0, Math.Min(Travel, direction > 0 ? (float)Math.Floor(offset + .001f) + 1 : (float)Math.Ceiling(offset - .001f) - 1));

	internal float Follow(float offset, int row)
	{
		if (row < 1 || row >= Count) return offset;
		if (row - 1 < offset) return row - 1;
		if (row + 1 > offset + Height) return Math.Min(Travel, row + 1 - Full);
		return offset;
	}
}
