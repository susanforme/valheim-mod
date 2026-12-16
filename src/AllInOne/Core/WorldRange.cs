namespace AllInOne;

// Validate coordinates before using a position from a peer. A negative check
// such as "distance >= radius" alone lets NaN through.
internal static class WorldRange
{
	internal static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

	internal static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

	// Keep coordinate validation independent of Unity. Do not add components together:
	// individually finite coordinates may overflow when summed.
	internal static bool Finite(float x, float y) => Finite(x) && Finite(y);
	internal static bool Finite(float x, float y, float z) => Finite(x, y) && Finite(z);

	internal static bool Positive(float value) => value > 0f && Finite(value);

	internal static bool Near(float dx, float dy, float dz, float range) =>
		Positive(range) &&
		(double)dx * dx + (double)dy * dy + (double)dz * dz <= (double)range * range;
}
