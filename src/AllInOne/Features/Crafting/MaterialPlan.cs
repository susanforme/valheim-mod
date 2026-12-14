using System;
using System.Collections.Generic;

namespace AllInOne;

// The reserve is per material in each box. Items of another quality can satisfy
// the reserve, but can never satisfy the requested quality.
internal static class MaterialBudget
{
	// Count whole runs in tier order, consuming the player's stock first.
	// Keep the one-per-box budget shared across every tier of this material.
	internal static int Batches(int[][] tiers, int cost, bool reserve)
	{
		if (cost <= 0 || tiers.Length == 0) return 0;
		int[] budgets = new int[tiers.Length];
		for (int i = 0; i < tiers.Length; ++i)
		{
			foreach (int count in tiers[i]) budgets[i] += count;
			if (reserve && i > 0 && budgets[i] > 0) --budgets[i];
		}
		int result = 0;
		for (int tier = 0; tier < tiers[0].Length; ++tier)
		{
			int sum = 0;
			for (int i = 0; i < tiers.Length; ++i) sum += Math.Min(budgets[i], tiers[i][tier]);
			int crafts = sum / cost;
			result += crafts;
			int remaining = crafts * cost;
			for (int i = 0; remaining > 0; ++i)
			{
				int spend = Math.Min(remaining, Math.Min(budgets[i], tiers[i][tier]));
				budgets[i] -= spend;
				remaining -= spend;
			}
		}
		return result;
	}

	internal static int Available(int total, int matching, bool leaveOne) =>
		Math.Max(0, Math.Min(matching, total - (leaveOne && total > 0 ? 1 : 0)));
}

internal interface IMaterialSource
{
	int Count(string name, int quality);
	bool Acquire();
	bool CanWrite { get; }
	void Spend(string name, int quality, int amount);
}

// A short-lived, synchronous plan. Collect all costs before asking for any
// ownership transfers. An asynchronous handoff requires a new attempt.
internal sealed class MaterialPlan<T> where T : IMaterialSource
{
	private readonly Dictionary<string, (int Amount, int MaxQuality)> costs = new(StringComparer.Ordinal);
	private readonly List<(T Source, string Name, int Quality, int Amount)> debits = new();
	private bool prepared;
	internal bool AwaitingHandoff { get; private set; }
	internal IReadOnlyList<(T Source, string Name, int Quality, int Amount)> Debits => debits;

	internal void Require(string name, int amount, int maxQuality)
	{
		prepared = false;
		if (amount <= 0) return;
		costs.TryGetValue(name, out var old);
		costs[name] = (checked(old.Amount + amount), Math.Max(maxQuality, old.MaxQuality));
	}

	internal static int Tier(List<T> sources, string name, int maxQuality, int needed)
	{
		for (int quality = 1; quality <= maxQuality; ++quality)
		{
			int remaining = needed;
			foreach (var source in sources)
			{
				remaining -= source.Count(name, quality);
				if (remaining <= 0) return quality;
			}
		}
		return 0;
	}

	internal bool Prepare(List<T> sources, int itemQuality)
	{
		prepared = AwaitingHandoff = false;
		debits.Clear();
		foreach (var cost in costs)
		{
			int quality = itemQuality;
			int remaining = cost.Value.Amount;
			if (quality < 0 && cost.Value.MaxQuality > 1)
			{
				quality = Tier(sources, cost.Key, cost.Value.MaxQuality, remaining);
				if (quality == 0) return false;
			}
			foreach (var source in sources)
			{
				int take = Math.Min(remaining, source.Count(cost.Key, quality));
				if (take <= 0) continue;
				debits.Add((source, cost.Key, quality, take));
				remaining -= take;
				if (remaining == 0) break;
			}
			if (remaining != 0) return false;
		}
		foreach (var debit in debits)
			if (!debit.Source.Acquire()) AwaitingHandoff = true;
		return prepared = !AwaitingHandoff && Valid();
	}

	private bool Valid()
	{
		foreach (var debit in debits)
			if (!debit.Source.CanWrite || debit.Source.Count(debit.Name, debit.Quality) < debit.Amount) return false;
		return true;
	}

	internal bool Commit()
	{
		if (!prepared) return false;
		prepared = false;
		if (!Valid()) return false;
		foreach (var debit in debits) debit.Source.Spend(debit.Name, debit.Quality, debit.Amount);
		return true;
	}
}

// A reply can authorize just one player action in the current session.
internal sealed class CraftPermit(int serial, float deadline)
{
	internal bool Answered { get; private set; }
	private bool allowed;

	internal bool Waiting(float now) => !Answered && now < deadline;

	internal bool Reply(int id, bool accepted, float now)
	{
		if (id != serial || !Waiting(now)) return false;
		Answered = true;
		allowed = accepted;
		return true;
	}

	internal bool Use(float now)
	{
		bool grant = allowed && now < deadline;
		allowed = false;
		return grant;
	}
}
