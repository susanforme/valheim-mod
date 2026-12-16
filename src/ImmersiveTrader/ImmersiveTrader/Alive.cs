using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader;

internal static class Alive<T> where T : Component
{
	private static readonly List<T> Items = new List<T>();

	private static int _limit = 64;

	internal static void Add(T item)
	{
		if (Items.Count >= _limit)
		{
			Items.RemoveAll((T x) => x == null);
			_limit = Math.Max(64, Items.Count * 2);
		}
		Items.Add(item);
	}

	internal static IEnumerable<T> All()
	{
		for (int i = 0; i < Items.Count; i++)
		{
			T val = Items[i];
			if (val != null && val.gameObject.activeInHierarchy)
			{
				yield return val;
			}
		}
	}
}
