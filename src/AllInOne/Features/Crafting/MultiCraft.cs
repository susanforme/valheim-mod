// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using UnityEngine;

namespace AllInOne;

internal static class MultiCraft
{
	internal static void Apply()
	{
		if (AllInOnePlugin.MultiCraftAmount == null)
		{
			return;
		}
		InventoryGui instance = InventoryGui.instance;
		if (!(instance == null))
		{
			int num = Mathf.Clamp(AllInOnePlugin.MultiCraftAmount.Value, 2, 50);
			if (instance.m_multiCraftAmount != num)
			{
				instance.m_multiCraftAmount = num;
			}
		}
	}
}
