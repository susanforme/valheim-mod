using System;
using System.Collections.Generic;

namespace Common;

public static class ListExtensions
{
	public static bool TryFind<T>(this List<T> list, Predicate<T> predicate, out T result)
	{
		int num = list.FindIndex(predicate);
		if (num != -1)
		{
			result = list[num];
			return true;
		}
		result = default;
		return false;
	}
}
