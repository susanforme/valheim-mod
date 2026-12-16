using System;

namespace ImmersiveTrader;

internal static class EnhancementStock
{
	private static EnhancementStockMode? _serverMode;

	internal static EnhancementStockMode Mode
	{
		get
		{
			if (!(ZNet.instance == null) && !ZNet.instance.IsServer())
			{
				return _serverMode ?? EnhancementStockMode.None;
			}
			return Plugin.EnhancementOffers.Value;
		}
	}

	internal static void SetServerMode(int value)
	{
		_serverMode = (Enum.IsDefined(typeof(EnhancementStockMode), value) ? ((EnhancementStockMode)value) : EnhancementStockMode.None);
	}

	internal static void ResetServerMode()
	{
		_serverMode = null;
	}

	internal static bool Allows(string prefab)
	{
		return Allows(Mode, prefab);
	}

	internal static bool Allows(EnhancementStockMode mode, string prefab)
	{
		if (!prefab.StartsWith("ImmersiveTrader_EnhancementScroll_", StringComparison.Ordinal))
		{
			return true;
		}
		bool flag = prefab.StartsWith("ImmersiveTrader_EnhancementScroll_ward_", StringComparison.Ordinal);
		if (mode != EnhancementStockMode.ScrollsAndWards && (mode != EnhancementStockMode.ScrollsOnly || flag))
		{
			return (mode == EnhancementStockMode.WardsOnly) & flag;
		}
		return true;
	}
}
