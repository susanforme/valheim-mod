using System;

namespace AllInOne.SkillFeatures;

// An expired coroutine can finish after a replacement starts, including on
// a different server. Only the worker that acquired the slot may release it.
internal sealed class GatherWork
{
	private int sequence, active;
	private float started;

	internal int Begin(float now, float timeout)
	{
		if (active != 0 && now - started < Math.Max(.1f, timeout)) return 0;
		started = now;
		sequence = sequence == int.MaxValue ? 1 : sequence + 1;
		return active = sequence;
	}

	internal bool Active(int token) => token != 0 && token == active;
	internal void End(int token) { if (Active(token)) Reset(); }
	internal void Reset() => active = 0;

	internal static bool NextStack(ref int remaining, int limit, out int count)
	{
		count = Math.Min(remaining, limit);
		if (count <= 0) return false;
		remaining -= count;
		return true;
	}

	internal static bool UseLegacyHarvest(bool ready, bool enabled, bool primary, bool aoe) =>
		ready && enabled && !primary && aoe;

	internal static int ExtraDrops(int primary, float level, float chanceAt100, int amount, float percentile)
	{
		float chance = Math.Min(1f, Math.Max(0f, level / 100f)) * Math.Min(1f, Math.Max(0f, chanceAt100));
		return chance >= 1f || percentile < chance ? Math.Max(primary, amount) : primary;
	}

	internal static float Level(HitData hit, Skills.SkillType skill, bool uncapped)
	{
		// Keep unbounded values out of the RPC. Only the loaded player's
		// effective skill may extend the ordinary upper limit.
		if (uncapped && hit.GetAttacker() is Player actor)
		{
			float level = actor.GetSkillFactor(skill) * 100f;
			if (level > 100f && WorldRange.Finite(level)) return level;
		}
		return SkillHitUtil.GetPlayerSkillLevel(hit, skill);
	}

	internal static float DirectMultiplier(float level, float secondary, bool enabled, float bonus, bool uncapped)
	{
		if (!enabled || !(level > 0)) return secondary;
		float factor = (uncapped ? level : Math.Min(100f, level)) / 100f;
		return Math.Max(secondary, 1f + factor * bonus);
	}
}
