namespace AllInOne.Combat;

internal static class ProjectilePolicy
{
	internal static bool ApplyGeneral(bool ready, bool enabled, bool enhanced) => ready && enabled && !enhanced;

	internal static float Accuracy(float original, float bowAccuracy, bool noSpread) =>
		noSpread ? 0f : bowAccuracy >= 0 && !float.IsInfinity(bowAccuracy) ? bowAccuracy : original;
}
