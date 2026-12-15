using System;
using System.Collections.Generic;

namespace AllInOne.Logistics;

// A broad search can match many different prefabs. Prefer an exact match
// (e.g. Stone over StoneAxe), otherwise total only an unambiguous item.
internal sealed class StorageTotals
{
	private readonly Dictionary<int, long> counts = new();
	private string key;
	private bool exact, ambiguous;

	internal string Name { get; private set; }
	internal long Total { get; private set; }
	internal int Containers => counts.Count;
	internal bool Visible => !ambiguous && Total > 0;
	internal long InBox(int index) => Visible && counts.TryGetValue(index, out long value) ? value : 0;

	internal void Clear()
	{
		counts.Clear();
		Name = key = null;
		Total = 0;
		exact = ambiguous = false;
	}

	internal void Add(string query, int index, string name, string prefab, int count)
	{
		bool match = string.Equals(name, query, StringComparison.OrdinalIgnoreCase) ||
			string.Equals(prefab, query, StringComparison.OrdinalIgnoreCase);
		if (exact && !match) return;
		if (match && !exact)
		{
			exact = true;
			ambiguous = false;
			key = null;
			Total = 0;
			counts.Clear();
		}
		string id = string.IsNullOrEmpty(prefab) ? name : prefab;
		key ??= id;
		if (key != id) ambiguous = true;
		if (ambiguous) return;
		Name = name;
		Total += count;
		counts.TryGetValue(index, out long previous);
		counts[index] = previous + count;
	}
}
