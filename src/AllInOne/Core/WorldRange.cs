namespace AllInOne;

// Validate coordinates before using a position from a peer. A negative check
// such as "distance >= radius" alone lets NaN through.
internal static class WorldRange
{
	internal static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

	internal static bool Near(float dx, float dy, float dz, float range) =>
		range > 0 && Finite(range) &&
		(double)dx * dx + (double)dy * dy + (double)dz * dz <= (double)range * range;
}
