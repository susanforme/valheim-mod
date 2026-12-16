using System;

namespace ImmersiveTrader.Armor;

internal static class ArmorIds
{
	internal static string Prefab(string assetId)
	{
		if (string.IsNullOrEmpty(assetId))
		{
			return assetId;
		}
		if (assetId.StartsWith("IT_", StringComparison.Ordinal))
		{
			return assetId;
		}
		if (assetId.StartsWith("TDG_", StringComparison.Ordinal))
		{
			return "IT_" + assetId.Substring(4);
		}
		if (assetId.StartsWith("TD_", StringComparison.Ordinal))
		{
			return "IT_" + assetId.Substring(3);
		}
		return "IT_" + assetId;
	}
}
