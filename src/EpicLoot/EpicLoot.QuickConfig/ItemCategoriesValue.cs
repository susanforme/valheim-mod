using System;
using System.Collections.Generic;
using System.Linq;

namespace EpicLoot.QuickConfig;

internal sealed class ItemCategoriesValue
{
	internal readonly List<string> Categories = new List<string>();

	internal readonly Dictionary<string, List<ItemByBossEntry>> Entries = new Dictionary<string, List<ItemByBossEntry>>(StringComparer.Ordinal);

	internal List<ItemByBossEntry> Get(string category)
	{
		if (category == null || !Entries.TryGetValue(category, out var value))
		{
			return null;
		}
		return value;
	}

	internal ItemCategoriesValue Clone()
	{
		ItemCategoriesValue itemCategoriesValue = new ItemCategoriesValue();
		itemCategoriesValue.Categories.AddRange(Categories);
		foreach (KeyValuePair<string, List<ItemByBossEntry>> entry in Entries)
		{
			itemCategoriesValue.Entries[entry.Key] = entry.Value.Select((ItemByBossEntry entry) => entry.Clone()).ToList();
		}
		return itemCategoriesValue;
	}

	internal static bool SameList(List<ItemByBossEntry> a, List<ItemByBossEntry> b)
	{
		if (a == b)
		{
			return true;
		}
		if (a == null || b == null || a.Count != b.Count)
		{
			return false;
		}
		for (int i = 0; i < a.Count; i++)
		{
			if (a[i].Boss != b[i].Boss || a[i].Item != b[i].Item)
			{
				return false;
			}
		}
		return true;
	}

	internal static bool Same(ItemCategoriesValue a, ItemCategoriesValue b)
	{
		if (a == b)
		{
			return true;
		}
		if (a == null || b == null || a.Categories.Count != b.Categories.Count)
		{
			return false;
		}
		for (int i = 0; i < a.Categories.Count; i++)
		{
			string text = a.Categories[i];
			if (text != b.Categories[i] || !SameList(a.Get(text), b.Get(text)))
			{
				return false;
			}
		}
		return true;
	}
}
