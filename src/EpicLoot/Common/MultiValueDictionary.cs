using System.Collections.Generic;

namespace Common;

public class MultiValueDictionary<TKey, TValue> : Dictionary<TKey, List<TValue>>
{
	public void Add(TKey key, TValue value)
	{
		if (!TryGetValue(key, out var value2))
		{
			value2 = new List<TValue>();
			Add(key, value2);
		}
		value2.Add(value);
	}

	public bool ContainsValue(TKey key, TValue value)
	{
		if (TryGetValue(key, out var value2))
		{
			return value2.Contains(value);
		}
		return false;
	}

	public void Remove(TKey key, TValue value)
	{
		if (TryGetValue(key, out var value2))
		{
			value2.Remove(value);
			if (value2.Count <= 0)
			{
				Remove(key);
			}
		}
	}

	public void Merge(MultiValueDictionary<TKey, TValue> toMergeWith)
	{
		if (toMergeWith == null)
		{
			return;
		}
		foreach (KeyValuePair<TKey, List<TValue>> item in toMergeWith)
		{
			foreach (TValue item2 in item.Value)
			{
				Add(item.Key, item2);
			}
		}
	}

	public List<TValue> GetValues(TKey key, bool returnEmptySet = false)
	{
		if (!TryGetValue(key, out var value) & returnEmptySet)
		{
			return new List<TValue>();
		}
		return value;
	}
}
