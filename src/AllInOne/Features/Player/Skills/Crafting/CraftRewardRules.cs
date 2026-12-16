using System;

namespace AllInOne.SkillFeatures;

// The refund hook immediately follows ConsumeResources. A mod may replace the
// requirements array there without changing the recipe (Epic Loot LuckyCraft).
internal struct CraftPayment<T>
{
	private T[] paid;

	internal void Record(T[] requirements, bool vanilla, bool containers) =>
		paid = vanilla || containers ? requirements : null;

	internal T[] Take()
	{
		var result = paid;
		paid = null;
		return result;
	}
}

internal static class CraftRewardRules
{
	internal static float CookTime(float duration, float factor, float speed, float grace, bool burn)
	{
		if (!WorldRange.Finite(factor)) factor = 0;
		factor = Math.Max(-1f, Math.Min(factor, 1f));
		float done = duration * (1 - Math.Max(-.5f, Math.Min(.5f, factor * speed)));
		return burn ? done + duration * (1 + Math.Max(-.9f, Math.Min(2f, factor * grace))) : done;
	}

	internal static int Yield(int output, int stackLimit, int requested, bool safe) =>
		stackLimit < 2 || requested <= 0 || safe && output < 2 ? 0 : safe ? 1 : requested;

	internal static int Refund(int cost, int ordinary, int mastery, bool discounted) =>
		Math.Max(0, Math.Min(cost, Math.Max(ordinary, discounted ? 0 : mastery)));
}

internal sealed class CookingStreak
{
	private long player;
	private float last;

	internal int Count { get; private set; }
	internal float Bonus { get; private set; }

	internal void Reset()
	{
		player = 0;
		last = Bonus = Count = 0;
	}

	internal float Earn(long id, float now, float timeout, float xp, int units, float step, float cap)
	{
		if (!(xp > 0) || units <= 0 || id == 0) return xp;
		if (id != player || now < last || timeout > 0 && now - last > timeout) Reset();
		player = id;
		last = now;
		float perUnit = xp / units;
		for (int i = 0; i < units; ++i)
		{
			Bonus = Math.Min(Count * step, cap);
			xp += perUnit * Bonus;
			if (Count < int.MaxValue) ++Count;
		}
		return xp;
	}
}
