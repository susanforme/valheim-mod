// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using HarmonyLib;

namespace AllInOne;

internal static class CraftFromContainers
{
	internal static bool Suppress;

	internal static bool IsLocalPlayerInventory(Inventory inventory)
	{
		if (!AllInOnePlugin.CraftFromContainers.Value)
		{
			return false;
		}
		if (Suppress)
		{
			return false;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return false;
		}
		return localPlayer.GetInventory() == inventory;
	}

	internal static List<Container> Nearby(bool force = false)
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return new List<Container>();
		}
		return ContainerScanner.GetNearby(localPlayer.transform.position, AllInOnePlugin.CraftRange.Value, force);
	}
}

[HarmonyPatch(typeof(Inventory), "CountItems", new Type[]
{
	typeof(string),
	typeof(int),
	typeof(bool)
})]
internal static class Patch_Inventory_CountItems
{
	private static void Postfix(Inventory __instance, string name, int quality, bool matchWorldLevel, ref int __result)
	{
		if (!CraftFromContainers.IsLocalPlayerInventory(__instance))
		{
			return;
		}
		List<Container> list = CraftFromContainers.Nearby();
		for (int i = 0; i < list.Count; i++)
		{
			Inventory inventory = list[i].GetInventory();
			if (inventory != null)
			{
				int num = inventory.CountItems(name, quality, matchWorldLevel);
				if (num > 0)
				{
					__result += num;
					ChestHandoff.Prefetch(list[i]);
				}
			}
		}
	}
}

[HarmonyPatch(typeof(Inventory), "RemoveItem", new Type[]
{
	typeof(string),
	typeof(int),
	typeof(int),
	typeof(bool)
})]
internal static class Patch_Inventory_RemoveItem
{
	private static void Prefix(Inventory __instance, string name, int amount, int itemQuality, bool worldLevelBased, out int __state)
	{
		__state = -1;
		if (!CraftFromContainers.IsLocalPlayerInventory(__instance))
		{
			return;
		}
		CraftFromContainers.Suppress = true;
		try
		{
			__state = __instance.CountItems(name, itemQuality, worldLevelBased);
		}
		finally
		{
			CraftFromContainers.Suppress = false;
		}
	}

	private static void Postfix(Inventory __instance, string name, int amount, int itemQuality, bool worldLevelBased, int __state)
	{
		if (__state < 0)
		{
			return;
		}
		int num = amount - Math.Min(__state, amount);
		if (num <= 0)
		{
			return;
		}
		List<Container> list = CraftFromContainers.Nearby(force: true);
		for (int i = 0; i < list.Count; i++)
		{
			if (num <= 0)
			{
				break;
			}
			Container container = list[i];
			Inventory inventory = container.GetInventory();
			if (inventory == null)
			{
				continue;
			}
			int num2 = inventory.CountItems(name, itemQuality, worldLevelBased);
			if (num2 > 0 && ChestHandoff.Acquire(container))
			{
				num2 = inventory.CountItems(name, itemQuality, worldLevelBased);
				if (num2 > 0)
				{
					int num3 = Math.Min(num2, num);
					inventory.RemoveItem(name, num3, itemQuality, worldLevelBased);
					ContainerScanner.Save(container);
					num -= num3;
				}
			}
		}
		if (num > 0)
		{
			AllInOnePlugin.Log.LogWarning("Craft from containers: " + name + " " + num + " could not be supplied.");
		}
		ContainerScanner.Invalidate();
	}
}

[HarmonyPatch(typeof(Player), "GetFirstRequiredItem")]
internal static class Patch_Player_GetFirstRequiredItem
{
	private static void Postfix(Player __instance, Inventory inventory, Recipe recipe, int qualityLevel, int craftMultiplier, ref ItemDrop.ItemData __result)
	{
		if (__result != null || recipe == null || recipe.m_resources == null || !CraftFromContainers.IsLocalPlayerInventory(inventory))
		{
			return;
		}
		CraftingStation currentCraftingStation = __instance.GetCurrentCraftingStation();
		Piece.Requirement[] resources = recipe.m_resources;
		foreach (Piece.Requirement requirement in resources)
		{
			if ((currentCraftingStation != null && currentCraftingStation.m_upgrader != requirement.m_upgraderResource) || (currentCraftingStation == null && requirement.m_upgraderResource) || !requirement.m_resItem)
			{
				continue;
			}
			string name = requirement.m_resItem.m_itemData.m_shared.m_name;
			int num = requirement.GetAmount(qualityLevel) * craftMultiplier;
			for (int j = 0; j <= requirement.m_resItem.m_itemData.m_shared.m_maxQuality; j++)
			{
				if (inventory.CountItems(name, j) < num)
				{
					continue;
				}
				List<Container> list = CraftFromContainers.Nearby();
				for (int k = 0; k < list.Count; k++)
				{
					ItemDrop.ItemData itemData = list[k].GetInventory()?.GetItem(name, j);
					if (itemData != null)
					{
						__result = itemData;
						break;
					}
				}
				return;
			}
		}
	}
}
