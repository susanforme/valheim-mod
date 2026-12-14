using System;

namespace AllInOne.SkillFeatures;

// Core owns overlapping rewards when enabled. Independent perks (cart, crew,
// honey, feeding) remain available even when the distance/level effects overlap.
internal readonly struct SkillPairPolicy(bool core, bool perks)
{
	internal bool Core { get; } = core;
	internal bool Perks { get; } = perks;
	internal bool Enabled => Core || Perks;
	internal bool Fallback => !Core && Perks;
}

internal static class SkillPairs
{
	internal const int Hauling = 15006, Sailing = 15007, Taming = 15008;

	// Jötunn 2.30.3 SkillConfig.Identifier -> abs(GetStableHashCode(identifier)).
	// These values are persisted in Skills.Save and never registered as new skills.
	internal static int LegacyId(int current) => current switch
	{
		Hauling => 924814679,
		Sailing => 8168726,
		Taming => 810230043,
		_ => 0
	};

	internal static string LegacyName(int current) => current switch
	{
		Hauling => "midnightsfx.hauling",
		Sailing => "midnightsfx.voyager",
		Taming => "midnightsfx.animalwhisper",
		_ => null
	};

	internal static string Token(int current) => current switch
	{
		Hauling => "Hauling",
		Sailing => "Voyager",
		Taming => "AnimalHandling",
		_ => null
	};

	// Only new perk rewards need this conversion. A saved accumulator is already
	// expressed in XP, and must never be multiplied again during migration.
	internal static float LegacyAmount(int current, float amount) => current switch
	{
		Hauling or Taming => amount * .1f,
		Sailing => amount * .15f,
		_ => amount
	};

	internal static bool Valid(float level, float progress) => !float.IsNaN(level) && !float.IsInfinity(level) &&
		progress >= 0 && !float.IsInfinity(progress);

	internal static bool PreferSource(float level, float progress, float currentLevel, float currentProgress)
	{
		if (!Valid(level, progress) || (level == 0 && progress == 0)) return false;
		return !Valid(currentLevel, currentProgress) || (currentLevel == 0 && currentProgress == 0) ||
			level > currentLevel || (level == currentLevel && progress > currentProgress);
	}
}

// A creature's remaining tame time decreases monotonically. The old owner can
// resend an interval, but only a later interval is eligible for a reward.
internal sealed class TamingReceipt
{
	private float last;

	internal static float Amount(float before, float after, bool completed, float fullXp, float completionBonus) =>
		(after - before) * fullXp + (completed ? completionBonus : 0f);

	internal bool Accept(float before, float after, bool complete)
	{
		if (!(before >= last && after > before && after <= 1f) || (complete && after != 1f)) return false;
		last = after;
		return true;
	}
}
