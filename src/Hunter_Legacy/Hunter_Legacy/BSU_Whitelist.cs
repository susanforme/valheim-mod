using System;
using System.Collections.Generic;

namespace Hunter_Legacy;

internal static class BSU_Whitelist
{
	private static readonly HashSet<string> Names = new HashSet<string>(StringComparer.Ordinal)
	{
		"BowEvoCoreBlackforest_DO", "BowEvoCoreSwamp_DO", "BowEvoCoreMountain_DO", "BowEvoCorePlains_DO", "BowEvoCoreMistlands_DO", "BowEvoCoreAshlandsLightning_DO", "BowEvoCoreAshlandsBlood_DO", "BowEvoCoreAshlandsNature_DO", "BowForestSentinel_DO", "BowFrostpeakHarrier_DO",
		"BowNocturneArrow_DO", "BowGoldenStrider_DO", "BowSapphireFalcon_DO", "BowAshenExile_DO"
	};
	public static bool Match(string prefabName)
	{
		if (!string.IsNullOrEmpty(prefabName))
		{
			return Names.Contains(prefabName);
		}
		return false;
	}
}
