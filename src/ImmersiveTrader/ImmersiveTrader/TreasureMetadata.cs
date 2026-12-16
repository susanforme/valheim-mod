using System;
using System.Globalization;

namespace ImmersiveTrader;

public static class TreasureMetadata
{
	public sealed record Snapshot(string SourceTraderId, int SourceBiomeTier, string ShipmentId, string SourceX, string SourceZ);

	private const string SourceTraderKey = "ImmersiveTrader.SourceTrader";

	private const string SourceTierKey = "ImmersiveTrader.SourceTier";

	private const string ShipmentIdKey = "ImmersiveTrader.ShipmentId";

	private const string SourceXKey = "ImmersiveTrader.SourceX";

	private const string SourceZKey = "ImmersiveTrader.SourceZ";

	private const string AuthorityTokenKey = "ImmersiveTrader.AuthorityToken";

	public static void Stamp(ItemDrop.ItemData item, string sourceTraderId, int sourceBiomeTier, float sourceX = 0f, float sourceZ = 0f)
	{
		item.m_customData["ImmersiveTrader.SourceTrader"] = sourceTraderId;
		item.m_customData["ImmersiveTrader.SourceTier"] = sourceBiomeTier.ToString(CultureInfo.InvariantCulture);
		item.m_customData["ImmersiveTrader.ShipmentId"] = Guid.NewGuid().ToString("N");
		item.m_customData["ImmersiveTrader.SourceX"] = sourceX.ToString(CultureInfo.InvariantCulture);
		item.m_customData["ImmersiveTrader.SourceZ"] = sourceZ.ToString(CultureInfo.InvariantCulture);
		OrderStash.StampNew(item);
	}

	public static bool TryGetSourcePosition(ItemDrop.ItemData item, out float x, out float z)
	{
		x = 0f;
		z = 0f;
		if (item.m_customData.TryGetValue("ImmersiveTrader.SourceX", out var value) && item.m_customData.TryGetValue("ImmersiveTrader.SourceZ", out var value2) && float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out x))
		{
			return float.TryParse(value2, NumberStyles.Float, CultureInfo.InvariantCulture, out z);
		}
		return false;
	}

	public static string GetShipmentId(ItemDrop.ItemData item)
	{
		if (!item.m_customData.TryGetValue("ImmersiveTrader.ShipmentId", out var value))
		{
			return string.Empty;
		}
		return value;
	}

	public static void SetAuthorityToken(ItemDrop.ItemData item, string token)
	{
		item.m_customData["ImmersiveTrader.AuthorityToken"] = token;
	}

	public static string GetAuthorityToken(ItemDrop.ItemData item)
	{
		if (!item.m_customData.TryGetValue("ImmersiveTrader.AuthorityToken", out var value))
		{
			return string.Empty;
		}
		return value;
	}

	public static bool TryRead(ItemDrop.ItemData item, out string sourceTraderId, out int sourceBiomeTier)
	{
		sourceTraderId = string.Empty;
		sourceBiomeTier = 0;
		if (item.m_customData.TryGetValue("ImmersiveTrader.SourceTrader", out sourceTraderId) && item.m_customData.TryGetValue("ImmersiveTrader.SourceTier", out var value))
		{
			return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out sourceBiomeTier);
		}
		return false;
	}

	public static Snapshot Capture(ItemDrop.ItemData item)
	{
		string value;
		string value2;
		int result;
		string value3;
		string value4;
		string value5;
		return new Snapshot(item.m_customData.TryGetValue("ImmersiveTrader.SourceTrader", out value) ? value : string.Empty, (item.m_customData.TryGetValue("ImmersiveTrader.SourceTier", out value2) && int.TryParse(value2, NumberStyles.Integer, CultureInfo.InvariantCulture, out result)) ? result : 0, item.m_customData.TryGetValue("ImmersiveTrader.ShipmentId", out value3) ? value3 : string.Empty, item.m_customData.TryGetValue("ImmersiveTrader.SourceX", out value4) ? value4 : "0", item.m_customData.TryGetValue("ImmersiveTrader.SourceZ", out value5) ? value5 : "0");
	}

	public static void Restore(ItemDrop.ItemData item, Snapshot snapshot)
	{
		item.m_customData["ImmersiveTrader.SourceTrader"] = snapshot.SourceTraderId;
		item.m_customData["ImmersiveTrader.SourceTier"] = snapshot.SourceBiomeTier.ToString(CultureInfo.InvariantCulture);
		item.m_customData["ImmersiveTrader.ShipmentId"] = snapshot.ShipmentId;
		item.m_customData["ImmersiveTrader.SourceX"] = snapshot.SourceX;
		item.m_customData["ImmersiveTrader.SourceZ"] = snapshot.SourceZ;
	}
}
