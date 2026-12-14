// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;

namespace AllInOne;

internal static class InvUtil
{
	internal static int VanillaRows(Player p, Inventory inv)
	{
		int height = inv.GetHeight();
		if (p != null && p == Player.m_localPlayer && global::ExtraSlots.API.IsReady()) return global::ExtraSlots.Slots.NativeInventoryHeight;
		if (p != null && p.TryGetUniqueKeyValue("invrows", out var value) && int.TryParse(value, out var result) && result > 0 && result <= height)
		{
			return result;
		}
		return height;
	}

	internal static int GridRows(Inventory inv)
	{
		if (inv == null)
		{
			return 0;
		}
		int height = inv.GetHeight();
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.GetInventory() != inv)
		{
			return height;
		}
		if (global::ExtraSlots.API.IsReady()) return Math.Min(height, global::ExtraSlots.API.GetInventoryHeightPlayer());
		if (localPlayer.TryGetUniqueKeyValue("invrows", out var value) && int.TryParse(value, out var result) && result > 0 && result < height)
		{
			return result;
		}
		return height;
	}
}
