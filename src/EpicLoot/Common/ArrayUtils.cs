using System.Linq;

namespace Common;

public static class ArrayUtils
{
	public static bool IsNullOrEmpty<T>(T[] a)
	{
		if (a != null)
		{
			return a.Length == 0;
		}
		return true;
	}

	public static T[] Copy<T>(T[] other)
	{
		return other?.ToArray();
	}
}
