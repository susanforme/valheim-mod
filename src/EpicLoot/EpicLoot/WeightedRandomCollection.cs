using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EpicLoot;

public class WeightedRandomCollection<T>
{
	private List<T> _list;

	private Func<T, float> _weightSelector;

	private bool _removeOnSelect;

	public float TotalWeight { get; private set; }

	public WeightedRandomCollection()
	{
	}

	public WeightedRandomCollection(IEnumerable<T> collection, Func<T, float> weightSelector, bool removeOnSelect = false)
	{
		Setup(collection, weightSelector, removeOnSelect);
	}

	public void Setup(IEnumerable<T> collection, Func<T, float> weightSelector, bool removeOnSelect = false)
	{
		_list = collection.ToList();
		_weightSelector = weightSelector;
		_removeOnSelect = removeOnSelect;
		TotalWeight = _list.Sum(_weightSelector);
	}

	public T Roll()
	{
		if (_list == null)
		{
			return default;
		}
		float num = UnityEngine.Random.value * TotalWeight;
		float num2 = 0f;
		T val = default;
		foreach (var item in _list.Select((T weightedItem) => new
		{
			Value = weightedItem,
			Weight = _weightSelector(weightedItem)
		}))
		{
			num2 += item.Weight;
			if (num2 >= num)
			{
				val = item.Value;
				break;
			}
		}
		if (_removeOnSelect)
		{
			_list.Remove(val);
			TotalWeight = _list.Sum(_weightSelector);
		}
		return val;
	}

	public List<T> Roll(int numberOfRolls)
	{
		if (_list == null)
		{
			return null;
		}
		List<T> list = new List<T>();
		for (int i = 0; i < numberOfRolls; i++)
		{
			T val = Roll();
			if (!EqualityComparer<T>.Default.Equals(val, default))
			{
				list.Add(val);
			}
		}
		return list;
	}

	public void Reset()
	{
		_list = null;
		_weightSelector = null;
		_removeOnSelect = false;
		TotalWeight = 0f;
	}
}
