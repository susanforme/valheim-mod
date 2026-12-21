namespace AllInOne;

internal static class RescueAim
{
	// Radius in world units, independent of camera zoom and display resolution.
	internal static bool Hit(float depth, float missSquared, float nearest) =>
		depth > 0 && depth < nearest && missSquared <= .38f * .38f;
}
