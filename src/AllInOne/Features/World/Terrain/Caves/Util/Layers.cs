using UnityEngine;

namespace AllInOne.Terrain.Caves.Util;

internal static class Layers
{
	private static int _terrain;

	public static int Terrain
	{
		get
		{
			if (_terrain == 0)
			{
				return _terrain = LayerMask.GetMask("terrain");
			}
			return _terrain;
		}
	}
}
