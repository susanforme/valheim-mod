using System.Collections.Generic;

namespace AllInOne;

// A server answer covers one group of direct placements. Each actual payment
// can use less chest stock, never more or a different chest/owner revision.
internal sealed class PlantBudget<T>(int serial, int count, float deadline)
{
	private readonly Dictionary<T, int> available = new();
	private int remaining = count;
	private bool granted;
	private readonly CraftPermit permit = new(serial, deadline);
	internal bool Waiting(float now) => permit.Waiting(now);

	internal bool Add(T source, int amount)
	{
		if (amount < 1 || permit.Answered || available.ContainsKey(source)) return false;
		available.Add(source, amount);
		return true;
	}

	internal bool Reply(int id, bool allowed, float now)
	{
		if (!permit.Reply(id, allowed, now)) return false;
		granted = permit.Use(now);
		return true;
	}

	internal bool Use(List<(T Key, int Amount)> charges, float now)
	{
		if (!granted || now >= deadline || remaining <= 0 || charges.Count == 0) return false;
		for (int i = 0; i < charges.Count; i++)
		{
			var (key, amount) = charges[i];
			if (amount <= 0 || !available.TryGetValue(key, out int stock) || amount > stock)
			{
				for (int j = 0; j < i; j++) available[charges[j].Key] += charges[j].Amount;
				return false;
			}
			available[key] = stock - amount;
		}
		--remaining;
		return true;
	}
}
