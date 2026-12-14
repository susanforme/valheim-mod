// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class StationFeed
{
	private static readonly Dictionary<string, float> LastNote = new Dictionary<string, float>();

	private static readonly HashSet<string> RareWood = new HashSet<string> { "FineWood", "RoundLog", "YggdrasilWood", "Blackwood" };

	internal static bool Cooking
	{
		get
		{
			if (Enabled)
			{
				if (AllInOnePlugin.FeedCookingStations != null)
				{
					return AllInOnePlugin.FeedCookingStations.Value;
				}
				return true;
			}
			return false;
		}
	}

	internal static bool Enabled
	{
		get
		{
			if (AllInOnePlugin.FeedFromContainers != null)
			{
				return AllInOnePlugin.FeedFromContainers.Value;
			}
			return false;
		}
	}

	internal static void Note(string text)
	{
		if (!LastNote.TryGetValue(text, out var value) || !(Time.time - value < 10f))
		{
			LastNote[text] = Time.time;
			AllInOnePlugin.Log.LogInfo(text);
		}
	}

	private static List<Container> Nearby()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return new List<Container>();
		}
		return ContainerScanner.GetNearby(localPlayer.transform.position, AllInOnePlugin.CraftRange.Value, force: true);
	}

	internal static bool IsRareWoodPrefab(string prefab)
	{
		if (AllInOnePlugin.ProtectRareWood == null || !AllInOnePlugin.ProtectRareWood.Value)
		{
			return false;
		}
		if (prefab != null)
		{
			return RareWood.Contains(prefab);
		}
		return false;
	}

	private static bool IsProtected(ItemDrop.ItemData item)
	{
		if (AllInOnePlugin.ProtectRareWood == null || !AllInOnePlugin.ProtectRareWood.Value)
		{
			return false;
		}
		if (item.m_dropPrefab != null)
		{
			return RareWood.Contains(item.m_dropPrefab.name);
		}
		return false;
	}

	internal static bool PullOne(Inventory playerInv, Func<ItemDrop.ItemData, bool> match)
	{
		if (playerInv == null)
		{
			return false;
		}
		List<Container> list = Nearby();
		if (list.Count == 0)
		{
			Note("Station feed: no chests within " + AllInOnePlugin.CraftRange.Value.ToString("0") + "m");
			return false;
		}
		for (int i = 0; i < list.Count; i++)
		{
			Container container = list[i];
			Inventory inventory = container.GetInventory();
			if (inventory == null)
			{
				continue;
			}
			List<ItemDrop.ItemData> allItems = inventory.GetAllItems();
			for (int j = 0; j < allItems.Count; j++)
			{
				ItemDrop.ItemData itemData = allItems[j];
				if (itemData != null && itemData.m_shared != null && !IsProtected(itemData) && match(itemData))
				{
					Vector2i vector2i = EquipmentRow.FindFreeNormal(playerInv);
					if (vector2i.x < 0)
					{
						Note("Station feed: inventory has no free slot");
						return false;
					}
					if (!ChestHandoff.Acquire(container))
					{
						break;
					}
					if (playerInv.MoveItemToThis(inventory, itemData, 1, vector2i.x, vector2i.y))
					{
						ContainerScanner.Save(container);
						ContainerScanner.Invalidate();
						Note("Station feed: took " + itemData.m_shared.m_name + " from " + container.gameObject.name);
						return true;
					}
				}
			}
		}
		Note("Station feed: nothing usable in " + list.Count + " chests");
		return false;
	}

	internal static void RefillAndRetry(object station, Type type, Inventory inv, ref ItemDrop.ItemData result, Func<ItemDrop.ItemData, bool> allowed)
	{
		if (!Enabled || result != null || inv == null)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || inv != localPlayer.GetInventory())
		{
			return;
		}
		Note("Station feed: " + type.Name + " has nothing to add, checking chests");
		if (!PullOne(inv, allowed))
		{
			return;
		}
		List<ItemDrop.ItemData> allItems = inv.GetAllItems();
		for (int i = 0; i < allItems.Count; i++)
		{
			if (allItems[i] != null && allowed(allItems[i]))
			{
				result = allItems[i];
				break;
			}
		}
	}

	internal static Func<ItemDrop.ItemData, bool> AllowedBy(object station, Type type)
	{
		MethodInfo byItem = AccessTools.Method(type, "IsItemAllowed", new Type[1] { typeof(ItemDrop.ItemData) });
		MethodInfo byName = AccessTools.Method(type, "IsItemAllowed", new Type[1] { typeof(string) });
		return delegate(ItemDrop.ItemData candidate)
		{
			if (candidate == null || candidate.m_shared == null)
			{
				return false;
			}
			if (candidate.m_dropPrefab == null)
			{
				return false;
			}
			try
			{
				if (byItem != null)
				{
					object obj = byItem.Invoke(station, new object[1] { candidate });
					return obj is bool && (bool)obj;
				}
				if (byName != null)
				{
					object obj2 = byName.Invoke(station, new object[1] { candidate.m_dropPrefab.name });
					return obj2 is bool && (bool)obj2;
				}
			}
			catch (Exception ex)
			{
				AllInOnePlugin.Log.LogWarning("Station check failed for " + candidate.m_dropPrefab.name + ": " + ex.Message);
			}
			return false;
		};
	}

	internal static void EnsureFuel(Humanoid user, string fuelName)
	{
		if (!Enabled || string.IsNullOrEmpty(fuelName) || (object)user != Player.m_localPlayer)
		{
			return;
		}
		Inventory inventory = user.GetInventory();
		if (inventory != null && !inventory.HaveItem(fuelName))
		{
			Note("Station feed: no " + fuelName + " on you, checking chests");
			PullOne(inventory, (ItemDrop.ItemData item) => item.m_shared.m_name == fuelName);
		}
	}
}

[HarmonyPatch(typeof(Fireplace), "Interact")]
internal static class Patch_Fireplace_Interact
{
	private static void Prefix(Fireplace __instance, Humanoid user)
	{
		if (__instance.m_canRefill && !__instance.m_infiniteFuel && !(__instance.m_fuelItem == null))
		{
			StationFeed.EnsureFuel(user, __instance.m_fuelItem.m_itemData.m_shared.m_name);
		}
	}
}

[HarmonyPatch(typeof(Smelter), "OnAddFuel")]
internal static class Patch_Smelter_OnAddFuel
{
	private static void Prefix(Smelter __instance, Humanoid user)
	{
		if (StationFeed.Enabled && (object)user == Player.m_localPlayer && !(__instance.m_fuelItem == null))
		{
			StationFeed.EnsureFuel(user, __instance.m_fuelItem.m_itemData.m_shared.m_name);
		}
	}
}

[HarmonyPatch(typeof(Smelter), "FindCookableItem")]
internal static class Patch_Smelter_FindCookableItem
{
	private static void Postfix(Smelter __instance, Inventory inventory, ref ItemDrop.ItemData __result)
	{
		StationFeed.RefillAndRetry(__instance, typeof(Smelter), inventory, ref __result, StationFeed.AllowedBy(__instance, typeof(Smelter)));
	}
}

[HarmonyPatch(typeof(CookingStation), "FindCookableItem")]
internal static class Patch_CookingStation_FindCookableItem
{
	private static void Postfix(CookingStation __instance, Inventory inventory, ref ItemDrop.ItemData __result)
	{
		if (Patch_CookingStation_OnInteract.Active && StationFeed.Cooking)
		{
			StationFeed.RefillAndRetry(__instance, typeof(CookingStation), inventory, ref __result, StationFeed.AllowedBy(__instance, typeof(CookingStation)));
		}
	}
}

[HarmonyPatch(typeof(CookingStation), "OnInteract")]
internal static class Patch_CookingStation_OnInteract
{
	internal static bool Active;

	private static void Prefix()
	{
		Active = true;
	}

	private static void Finalizer()
	{
		Active = false;
	}
}

[HarmonyPatch(typeof(CookingStation), "OnAddFuelSwitch")]
internal static class Patch_CookingStation_OnAddFuelSwitch
{
	private static void Prefix(CookingStation __instance, Humanoid user)
	{
		if (!(__instance.m_fuelItem == null) && StationFeed.Cooking)
		{
			StationFeed.EnsureFuel(user, __instance.m_fuelItem.m_itemData.m_shared.m_name);
		}
	}
}

[HarmonyPatch(typeof(Fermenter), "FindCookableItem")]
internal static class Patch_Fermenter_FindCookableItem
{
	private static void Postfix(Fermenter __instance, Inventory inventory, ref ItemDrop.ItemData __result)
	{
		StationFeed.RefillAndRetry(__instance, typeof(Fermenter), inventory, ref __result, StationFeed.AllowedBy(__instance, typeof(Fermenter)));
	}
}

[HarmonyPatch(typeof(Turret), "UseItem")]
internal static class Patch_Turret_UseItem
{
	internal static bool Active;

	private static void Prefix()
	{
		Active = true;
	}

	private static void Finalizer()
	{
		Active = false;
	}
}

[HarmonyPatch(typeof(Turret), "FindAmmoItem")]
internal static class Patch_Turret_FindAmmoItem
{
	private static void Postfix(Turret __instance, Inventory inventory, ref ItemDrop.ItemData __result)
	{
		if (Patch_Turret_UseItem.Active)
		{
			StationFeed.RefillAndRetry(__instance, typeof(Turret), inventory, ref __result, StationFeed.AllowedBy(__instance, typeof(Turret)));
		}
	}
}

[HarmonyPatch(typeof(ShieldGenerator), "OnAddFuel")]
internal static class Patch_ShieldGenerator_OnAddFuel
{
	private static void Prefix(ShieldGenerator __instance, Humanoid user)
	{
		if (!StationFeed.Enabled || (object)user != Player.m_localPlayer || __instance.m_fuelItems == null)
		{
			return;
		}
		Inventory inventory = user.GetInventory();
		if (inventory == null)
		{
			return;
		}
		for (int i = 0; i < __instance.m_fuelItems.Count; i++)
		{
			ItemDrop itemDrop = __instance.m_fuelItems[i];
			if (!(itemDrop == null) && inventory.HaveItem(itemDrop.m_itemData.m_shared.m_name))
			{
				return;
			}
		}
		for (int j = 0; j < __instance.m_fuelItems.Count; j++)
		{
			ItemDrop itemDrop2 = __instance.m_fuelItems[j];
			if (!(itemDrop2 == null))
			{
				string name = itemDrop2.m_itemData.m_shared.m_name;
				if (StationFeed.PullOne(inventory, (ItemDrop.ItemData candidate) => candidate.m_shared.m_name == name))
				{
					break;
				}
			}
		}
	}
}
