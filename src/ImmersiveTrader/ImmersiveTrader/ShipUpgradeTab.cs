using System;
using System.Collections.Generic;
using HarmonyLib;
using HypnoCode.Crafting;

namespace ImmersiveTrader;

internal static class ShipUpgradeTab
{
	[HarmonyPatch(typeof(Inventory), "GetAllItems", new Type[]
	{
		typeof(string),
		typeof(List<ItemDrop.ItemData>)
	})]
	internal static class PackPatch
	{
		private static void Postfix(Inventory __instance, List<ItemDrop.ItemData> items)
		{
			Player localPlayer = Player.m_localPlayer;
			InventoryGui instance = InventoryGui.instance;
			if (items.Count != 0 && !(localPlayer == null) && !(instance == null) && __instance == localPlayer.GetInventory() && InventoryGui.IsVisible() && instance.InUpradeTab() && Stations.Ours(localPlayer, out var _))
			{
				items.RemoveAll((ItemDrop.ItemData i) => i.m_dropPrefab != null && ShipUpgrades.Find(i.m_dropPrefab.name) != null);
			}
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "AddRecipeToList")]
	internal static class ListPatch
	{
		private static bool Prefix(ItemDrop.ItemData item)
		{
			if (item != null && !(item.m_dropPrefab == null))
			{
				return ShipUpgrades.Find(item.m_dropPrefab.name) == null;
			}
			return true;
		}
	}
}
