using System;

namespace VNEI.UI;

// Measurements are in the parent canvas's local units, independent of screen DPI.
internal static class PanelLayout
{
	internal const int Cell = 50;
	internal const int Frame = 10;
	internal const int Toolbars = 100;
	internal const int CraftingHeader = 100;
	internal const int AugaHeader = 20;

	// Reserve room for the translated title at the craft tab's font size. On a
	// crowded strip leave each neighbour at least half its proportional width.
	internal static (float Start, float Ratio, float Gap, float BookRatio) CraftingTabs(
		float left, float right, float start, float width, int count, float book, float title)
	{
		float extra = book > 0 ? Math.Max(0, title - book) : 0;
		var (x, ratio, gap) = Tabs(left, right, start, width + extra, count);
		if (book <= 0 || ratio <= 0) return (x, ratio, gap, ratio);
		float others = width - book;
		float space = (width + extra) * ratio;
		float reserved = Math.Min(Math.Max(title, book * ratio), space - others * ratio * .5f);
		return (x, others > 0 ? (space - reserved) / others : ratio, gap, reserved / book);
	}

	internal static (float Start, float Ratio, float Gap) Tabs(float left, float right, float start, float width, int count)
	{
		if (count <= 0 || width <= 0 || right <= left) return default;
		float inset = Math.Min(8f, (right - left) * .05f);
		float available = right - left - 2 * inset;
		float gap = Math.Min(4f, available / (count * 4f));
		float space = available - (count - 1) * gap;
		float ratio = Math.Min(1f, space / width);
		return (left + inset + Math.Max(0, Math.Min(start - left - inset, space - width * ratio)), ratio, gap);
	}

	internal static (int Columns, int Rows, float Scale) Fit(float width, float height, int header)
	{
		// Keep the filters and paging controls usable even on a narrow replacement panel.
		float available = height - header - Frame;
		if (!(width > 0 && available > 0)) return default;
		float scale = Math.Min(1f, Math.Min(width / (6 * Cell + Frame), available / (4 * Cell + Toolbars)));
		int columns = (int)Math.Min(25f, (width / scale - Frame) / Cell);
		int rows = (int)Math.Min(25f, (available / scale - Toolbars) / Cell);
		return (Math.Max(6, columns), Math.Max(4, rows), scale);
	}
}
