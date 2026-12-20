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
		long[] budgets = new long[tiers.Length];
		for (int i = 0; i < tiers.Length; ++i)
		{
			foreach (int count in tiers[i]) budgets[i] += count;
			if (reserve && i > 0 && budgets[i] > 0) --budgets[i];
		}
		long result = 0;
		for (int tier = 0; tier < tiers[0].Length; ++tier)
		{
			long sum = 0;
			for (int i = 0; i < tiers.Length; ++i) sum += Math.Min(budgets[i], tiers[i][tier]);
			long crafts = sum / cost;
			result += crafts;
			long remaining = crafts * cost;
			for (int i = 0; remaining > 0; ++i)
			{
				long spend = Math.Min(remaining, Math.Min(budgets[i], tiers[i][tier]));
				budgets[i] -= spend;
				remaining -= spend;
			}
		}
		return (int)Math.Min(int.MaxValue, result);
	}

	// A crafted item does not record which of several alternative ingredients was used.
	internal static bool Refundable(bool enabled, bool alternative) => enabled && !alternative;

	internal static int Uncredited(int requested, int before, int after) =>
		Math.Max(0, requested - Math.Max(0, after - before));

	internal static bool ValidTier(int level, int maxQuality, int quality, int previous) =>
		(previous == 0 || previous == quality) &&
		(quality == -1 ? level is 0 or -1 || maxQuality <= 1 : quality > 0 && quality <= maxQuality);

	internal static int Available(int total, int matching, bool leaveOne) =>
		Math.Max(0, Math.Min(matching, total - (leaveOne && total > 0 ? 1 : 0)));
}

// Unqualified UI rows only. Quality-sensitive spending stays on live sources.
internal sealed class MaterialCountSnapshot
{
	private readonly Dictionary<string, long> totals = new(StringComparer.Ordinal);
	private readonly HashSet<string> reserved = new(StringComparer.Ordinal);
	private (int Generation, int WorldLevel, bool Reserve)? key;

	internal bool Matches(int generation, int worldLevel, bool reserve) => key == (generation, worldLevel, reserve);
	internal void Publish(int generation, int worldLevel, bool reserve) => key = (generation, worldLevel, reserve);
	internal void Clear() { key = null; totals.Clear(); reserved.Clear(); }
	internal void BeginBox() => reserved.Clear();
	internal void Add(string name, int count, bool leaveOne)
	{
		if (string.IsNullOrEmpty(name) || count <= 0) return;
		totals.TryGetValue(name, out long previous);
		totals[name] = previous + MaterialBudget.Available(count, count, leaveOne && reserved.Add(name));
	}

	internal int Read(string name, int limit) =>
		totals.TryGetValue(name, out long n) ? (int)Math.Min(n, Math.Max(0, limit)) : 0;
}

// Batch limits, previews and commits must charge duplicate material rows together.
// Alternative recipes consume only the first matching row for each material.
internal sealed class MaterialCosts
{
	internal readonly Dictionary<string, (int Amount, int MaxQuality)> Items = new(StringComparer.Ordinal);
	internal bool Invalid { get; private set; }

	internal void Add(string name, int amount, int maxQuality, bool alternative = false)
	{
		if (amount <= 0) return;
		if (Items.TryGetValue(name, out var old) && alternative) return;
		if (amount > int.MaxValue - old.Amount) { Invalid = true; return; }
		Items[name] = (old.Amount + amount, Math.Max(maxQuality, old.MaxQuality));
	}
}

internal interface IMaterialSource
{
	object Identity { get; }
	int Count(string name, int quality);
	bool Acquire();
	bool CanWrite { get; }
	void Spend(string name, int quality, int amount);
}

// A short-lived, synchronous plan. Collect all costs before asking for any
// ownership transfers. An asynchronous handoff requires a new attempt.
internal sealed class MaterialPlan<T>(MaterialCosts requirements = null) where T : IMaterialSource
{
	private readonly MaterialCosts costs = requirements ?? new();
	private readonly List<(T Source, string Name, int Quality, int Amount)> debits = new();
	private bool prepared;
	internal bool AwaitingHandoff { get; private set; }
	internal bool Paid { get; private set; }
	internal IReadOnlyList<(T Source, string Name, int Quality, int Amount)> Debits => debits;

	internal void Require(string name, int amount, int maxQuality)
	{
		Paid = prepared = false;
		costs.Add(name, amount, maxQuality);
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

	internal bool PayPersonal(T personal) => Prepare(new List<T>(1) { personal }, -1) && Commit();

	internal bool Prepare(List<T> sources, int itemQuality) => Quote(sources, itemQuality) && prepared;

	// Read-only sources can quote a cost for an asynchronous request.
	// Commit still requires every source to be writable at both checks.
	internal bool Quote(List<T> sources, int itemQuality)
	{
		Paid = prepared = AwaitingHandoff = false;
		debits.Clear();
		if (costs.Invalid) return false;
		foreach (var cost in costs.Items)
		{
			int offset = debits.Count;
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
				for (int i = offset; i < debits.Count; ++i)
					if (ReferenceEquals(debits[i].Source.Identity, source.Identity)) return false;
				debits.Add((source, cost.Key, quality, take));
				remaining -= take;
				if (remaining == 0) break;
			}
			if (remaining != 0) return false;
		}
		foreach (var debit in debits)
			if (!debit.Source.Acquire()) AwaitingHandoff = true;
		prepared = !AwaitingHandoff && Valid();
		return !AwaitingHandoff;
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
		Paid = true;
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
