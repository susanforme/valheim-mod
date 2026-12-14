namespace AllInOne.Angling;

internal static class FishingPolicy
{
	internal static bool Instant(bool ready, bool instant, bool minigame) => ready && instant && !minigame;

	internal static float Rate(bool ready, float percent) =>
		ready && percent > 100f && !float.IsInfinity(percent) ? System.Math.Min(5f, percent / 100f) : 1f;
}
