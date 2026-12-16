using System;

namespace ImmersiveTrader.Roots;

internal static class PanMachine
{
	internal static bool Is(Smelter smelter)
	{
		if ((bool)smelter)
		{
			return smelter.GetComponent<RnrSaltPan>();
		}
		return false;
	}

	internal static bool IsFuel(string prefab)
	{
		return Array.IndexOf(Processing.PanFuel, prefab) >= 0;
	}
}
