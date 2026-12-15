using System;

namespace AllInOne;

internal static class WindowLayout
{
	internal static (float X, float Y, float Scale) Fit(float screenWidth, float screenHeight,
		float x, float y, float width, float height)
	{
		if (screenWidth <= 0 || screenHeight <= 0 || width <= 0 || height <= 0) return default;
		float scale = Math.Min(1, Math.Min(screenWidth / width, screenHeight / height));
		return (Math.Max(0, Math.Min(x, screenWidth / scale - width)),
			Math.Max(0, Math.Min(y, screenHeight / scale - height)), scale);
	}

	// Dropdown geometry is independent of the dialog's size and drag position.
	internal static (float Top, float Height) Dropdown(float screenHeight, float top, float bottom, float row, int count)
	{
		const float margin = 4;
		float below = screenHeight - bottom - margin, above = top - margin;
		float desired = Math.Min(11, count) * row;
		bool up = below < desired && above > below;
		float height = Math.Min(desired, Math.Max(row, (float)Math.Floor((up ? above : below) / row) * row));
		return (up ? top - height - margin : bottom + margin, height);
	}

	// Last is exclusive. Include partial rows at both edges during wheel scrolling.
	internal static (int First, int Last) Visible(float scroll, float height, float row, int count)
	{
		int first = Math.Max(0, Math.Min(count, (int)Math.Floor(scroll / row)));
		return (first, Math.Max(first, Math.Min(count, (int)Math.Ceiling((scroll + height) / row))));
	}
}
