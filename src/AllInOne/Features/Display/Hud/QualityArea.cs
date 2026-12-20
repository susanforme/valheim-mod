using System;

namespace AllInOne.Display;

// Coordinates from the top left of a slot. Keep the lower half for counts,
// durability, and ammo or bait. The mead icon occupies the upper right.
internal readonly struct QualityArea
{
	internal readonly float Right, Top, Width, Height;

	internal QualityArea(float width, float height, float keyWidth, float keyHeight, bool mead = false, bool freeBottom = false)
	{
		Right = width * (mead ? .6f : 1f) - 3f;
		Top = 2f;
		float left = 3f + keyWidth + 2f;
		float bottom = height * .5f - 1f;
		if (Right - left < 18f && (freeBottom || keyHeight + 10f <= bottom))
		{
			// A long or centered binding takes the entire first line.
			Top += keyHeight + 1f;
			left = 3f;
			if (freeBottom) bottom = height - 2f;
		}
		Width = Math.Max(0f, Right - left);
		Height = Math.Max(0f, bottom - Top);
	}

	internal float Scale(float width, float height) =>
		Math.Min(1f, Math.Min(Width / Math.Max(1f, width), Height / Math.Max(1f, height)));
}
