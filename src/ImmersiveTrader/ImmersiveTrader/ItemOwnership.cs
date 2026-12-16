using System.Globalization;

namespace ImmersiveTrader;

internal static class ItemOwnership
{
	private const string OwnerKey = "ImmersiveTrader.Owner";

	private const string OwnerNameKey = "ImmersiveTrader.OwnerName";

	internal static void Stamp(ItemDrop.ItemData item, Player owner)
	{
		if (item != null && !(owner == null))
		{
			item.m_customData["ImmersiveTrader.Owner"] = owner.GetPlayerID().ToString(CultureInfo.InvariantCulture);
			item.m_customData["ImmersiveTrader.OwnerName"] = owner.GetPlayerName() ?? string.Empty;
		}
	}

	internal static long Owner(ItemDrop.ItemData item)
	{
		if (item?.m_customData == null || !item.m_customData.TryGetValue("ImmersiveTrader.Owner", out var value) || !long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return 0L;
		}
		return result;
	}

	internal static string OwnerName(ItemDrop.ItemData item)
	{
		if (item?.m_customData == null || !item.m_customData.TryGetValue("ImmersiveTrader.OwnerName", out var value) || string.IsNullOrEmpty(value))
		{
			return Tr.T("another player");
		}
		return value;
	}

	internal static bool IsOwnedBySomeoneElse(ItemDrop.ItemData item, Player player)
	{
		long num = Owner(item);
		if (num != 0L && player != null)
		{
			return num != player.GetPlayerID();
		}
		return false;
	}

	internal static bool IsContractOwner(ItemDrop.ItemData item, Player player)
	{
		if (player != null && Owner(item) != 0L)
		{
			return Owner(item) == player.GetPlayerID();
		}
		return false;
	}
}
