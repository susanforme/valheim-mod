namespace AllInOne;

// Four logical pixels per degree, with one repeating strip for the full circle.
internal static class CompassRuler
{
	internal const int Width = 1440;
	internal const int Height = 9;
	internal static float Left(float heading) => (heading - 90f) / 360f;
	internal static int TickHeight(int tick) => tick % 9 == 0 ? 9 : tick % 3 == 0 ? 6 : 3;
}
