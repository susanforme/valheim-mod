namespace AllInOne.SkillFeatures;

internal static class RewardCurve
{
	// Only the fixed part of a perk needs interpolation. Multiplying a
	// level-scaled part by this ramp again would make it quadratic.
	internal static float Fixed(float level, float target, bool linear)
	{
		if (float.IsInfinity(level)) return 0f;
		if (level >= target) return 1f;
		if (!linear || !(level > 0f) || !(target > 0f)) return 0f;
		return level / target;
	}

	internal static float Jump(float factor, bool linear, int fullLevel, float legacyThreshold, bool past100)
	{
		float level = factor * 100f;
		if (linear) return Fixed(level, fullLevel, true);
		return level >= legacyThreshold ? Scaled(factor, past100) : 0f;
	}

	// As in Movement.ApplyLand, ballistic height scales with velocity squared.
	internal static float JumpSpeedMultiplier(float progress, float heightPercent, bool linear)
	{
		float multiplier = 1f + (heightPercent / 100f - 1f) * progress;
		return linear ? (float)System.Math.Sqrt(multiplier) : multiplier;
	}

	internal static float Durability(float factor, float roundedLevel, float target, bool linear, bool scaleByLevel, bool past100)
	{
		if (!scaleByLevel) return Fixed(roundedLevel, target, linear);
		return linear || roundedLevel >= target ? Scaled(factor, past100) : 0f;
	}

	internal static float Scaled(float factor, bool past100)
	{
		if (!(factor > 0f) || float.IsInfinity(factor)) return 0f;
		return past100 || factor < 1f ? factor : 1f;
	}
}
