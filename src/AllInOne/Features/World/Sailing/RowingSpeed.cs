using System;

namespace AllInOne.Sailing;

internal static class RowingSpeed
{
	// Ship.GetSailForce at full sail and maximum wind. For wind/forward dot x >= 0,
	// the forward component (1 - 0.3x) * sqrt((1 + x) / 2) peaks at x = 4/9.
	private const float PeakForwardFactor = 0.73652504f;

	internal static float LimitPush(float push, float speed, float ratio, float sailForce,
		float forwardDamping, float depth, float forceDistance)
	{
		if (ratio == 0 || push == 0) return push;

		// Match the quadratic drag in Ship.CustomFixedUpdate using this tick's water sample.
		// Balance it against a full sail even when the actual sail is furled or facing upwind.
		float immersion = forceDistance > 0 ? Math.Min(1f, Math.Abs(depth) / forceDistance) : 1f;
		float drag = forwardDamping * immersion;
		if (!(ratio > 0 && sailForce > 0 && drag > 0)) return 0;
		float limit = ratio * (float)Math.Sqrt(PeakForwardFactor * sailForce / drag);

		// Only trim the requested impulse. Never brake a faster ship or block counter-rowing.
		return push > 0 ? Math.Min(push, Math.Max(0, limit - speed))
			: Math.Max(push, Math.Min(0, -limit - speed));
	}
}
