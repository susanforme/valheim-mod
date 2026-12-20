// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class StationFeed
{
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
			if (Settings.Ready && AllInOnePlugin.FeedFromContainers != null)
			{
				return AllInOnePlugin.FeedFromContainers.Value;
			}
			return false;
		}
	}

	private static List<Container> Nearby()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return new List<Container>();
		}
		return CraftFromContainers.Enabled
			? CraftFromContainers.GetNearbyContainers(localPlayer.transform.position, ordered: true, use: MaterialUse.Feed)
			: ContainerScanner.GetNearby(localPlayer.transform.position, ResourceRules.CraftRange);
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
		if (Storage.KeptItems.Contains(item.m_shared.m_name)) return true;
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
		if (!Enabled || playerInv == null || !Player.m_localPlayer || playerInv != Player.m_localPlayer.GetInventory() ||
			CraftFromContainers.Enabled && !CraftFromContainers.AllowByKey())
		{
			return false;
		}
		List<Container> list = Nearby();
		if (list.Count == 0)
		{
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
				if (itemData != null && itemData.m_shared != null && !IsProtected(itemData) && match(itemData) &&
					CraftFromContainers.GetPullAmount(inventory, itemData.m_shared.m_name, 1) == 1)
				{
					Vector2i vector2i = EquipmentRow.FindFreeNormal(playerInv);
					if (vector2i.x < 0)
					{
						return false;
					}
					if (CraftFromContainers.Enabled)
					{
						if (!CraftFromContainers.TryAcquire(container, Player.m_localPlayer.transform.position, MaterialUse.Feed)) break;
					}
					else
					{
						ResourceTurn.Manual(container);
						if (!ChestHandoff.Acquire(container, HandoffUse.Feed) || !container.IsOwner() ||
							!ContainerScanner.CanAccess(container, Player.m_localPlayer.GetPlayerID()) ||
							ContainerScanner.IsOpen(container)) break;
					}
					var player = Player.m_localPlayer;
					if (!Enabled || !player || player.GetInventory() != playerInv || !container ||
						!WorldAccess.Within(player.transform.position, container.transform.position, ResourceRules.CraftRange) ||
						inventory != container.GetInventory() || !inventory.GetAllItems().Contains(itemData) ||
						IsProtected(itemData) || CraftFromContainers.GetPullAmount(inventory, itemData.m_shared.m_name, 1) != 1) break;
					if (playerInv.MoveItemToThis(inventory, itemData, 1, vector2i.x, vector2i.y))
					{
						ContainerScanner.Save(container);
						return true;
					}
				}
			}
		}
		return false;
	}

	internal static void RefillAndRetry(object station, Type type, Inventory inv, ref ItemDrop.ItemData result)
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
		var allowed = AllowedBy(station, type);
		if (!PullOne(inv, allowed))
		{
			return;
		}
		List<ItemDrop.ItemData> allItems = inv.GetAllItems();
		for (int i = 0; i < allItems.Count; i++)
		{
			if (allItems[i] != null && !Storage.KeptItems.Protects(inv, allItems[i]) && allowed(allItems[i]))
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
			PullOne(inventory, (ItemDrop.ItemData item) => item.m_shared.m_name == fuelName);
		}
	}
}

[HarmonyPatch(typeof(Fireplace), "Interact")]
internal static class Patch_Fireplace_Interact
{
	private static void Prefix(Fireplace __instance, Humanoid user, bool __runOriginal)
	{
		if (__runOriginal && ReferenceEquals(user, Player.m_localPlayer)) ResourceTurn.ManualStation(__instance);
		if (!__runOriginal || CraftFromContainers.HandlesFuel || !StationFeed.Enabled ||
			!__instance.m_nview || !__instance.m_nview.IsValid() ||
			!(__instance.m_nview.GetZDO().GetFloat(ZDOVars.s_fuel) + 1f <= __instance.m_maxFuel)) return;
		if (__instance.m_canRefill && !__instance.m_infiniteFuel && !(__instance.m_fuelItem == null))
		{
			StationFeed.EnsureFuel(user, __instance.m_fuelItem.m_itemData.m_shared.m_name);
		}
	}
}

[HarmonyPatch(typeof(Smelter), "OnAddFuel")]
internal static class Patch_Smelter_OnAddFuel
{
	private static void Prefix(Smelter __instance, Humanoid user, ItemDrop.ItemData item, bool __runOriginal)
	{
		if (__runOriginal && ReferenceEquals(user, Player.m_localPlayer)) ResourceTurn.ManualStation(__instance);
		if (!__runOriginal || item != null || CraftFromContainers.HandlesFuel || !StationFeed.Enabled ||
			!__instance.m_nview || !__instance.m_nview.IsValid() ||
			!(__instance.GetFuel() + 1f <= __instance.m_maxFuel)) return;
		if ((object)user == Player.m_localPlayer && !(__instance.m_fuelItem == null))
		{
			StationFeed.EnsureFuel(user, __instance.m_fuelItem.m_itemData.m_shared.m_name);
		}
	}
}

// Only an actual interaction may turn a missing ingredient into a transfer.
// Hover text, recipe previews and automation also call FindCookableItem.
[HarmonyPatch]
internal static class ManualStationInteraction
{
	internal static object Current { get; private set; }

	[HarmonyTargetMethods]
	private static IEnumerable<MethodBase> Targets()
	{
		yield return AccessTools.Method(typeof(Smelter), "OnAddOre");
		yield return AccessTools.Method(typeof(Fermenter), nameof(Fermenter.Interact));
	}

	private static void Prefix(object __instance, out object __state, bool __runOriginal)
	{
		__state = Current;
		if (!__runOriginal) return;
		ResourceTurn.ManualStation(__instance as Component);
		Current = __instance;
	}

	private static void Finalizer(object __state) => Current = __state;
}

[HarmonyPatch(typeof(Smelter), "FindCookableItem")]
internal static class Patch_Smelter_FindCookableItem
{
	private static void Postfix(Smelter __instance, Inventory inventory, ref ItemDrop.ItemData __result)
	{
		if (!ReferenceEquals(ManualStationInteraction.Current, __instance) || CraftFromContainers.HandlesOre) return;
		StationFeed.RefillAndRetry(__instance, typeof(Smelter), inventory, ref __result);
	}
}

[HarmonyPatch(typeof(CookingStation), "FindCookableItem")]
internal static class Patch_CookingStation_FindCookableItem
{
	private static void Postfix(CookingStation __instance, Inventory inventory, ref ItemDrop.ItemData __result)
	{
		if (Patch_CookingStation_OnInteract.Active && StationFeed.Cooking && !CraftFromContainers.HandlesCooking)
		{
			StationFeed.RefillAndRetry(__instance, typeof(CookingStation), inventory, ref __result);
		}
	}
}

[HarmonyPatch(typeof(CookingStation), "OnInteract")]
internal static class Patch_CookingStation_OnInteract
{
	internal static bool Active;

	private static void Prefix(CookingStation __instance, bool __runOriginal, out bool __state)
	{
		__state = Active;
		Active = __runOriginal;
		if (__runOriginal) ResourceTurn.ManualStation(__instance);
	}

	private static void Finalizer(bool __state) => Active = __state;
}

[HarmonyPatch(typeof(CookingStation), "OnAddFuelSwitch")]
internal static class Patch_CookingStation_OnAddFuelSwitch
{
	private static void Prefix(CookingStation __instance, Humanoid user, ItemDrop.ItemData item, bool __runOriginal)
	{
		if (__runOriginal && ReferenceEquals(user, Player.m_localPlayer)) ResourceTurn.ManualStation(__instance);
		if (!__runOriginal || item != null || CraftFromContainers.HandlesFuel || !StationFeed.Enabled ||
			!__instance.m_nview || !__instance.m_nview.IsValid() ||
			!(__instance.GetFuel() + 1f <= __instance.m_maxFuel)) return;
		if (__instance.m_useFuel && __instance.m_fuelItem && StationFeed.Cooking)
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
		if (!ReferenceEquals(ManualStationInteraction.Current, __instance)) return;
		StationFeed.RefillAndRetry(__instance, typeof(Fermenter), inventory, ref __result);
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
			StationFeed.RefillAndRetry(__instance, typeof(Turret), inventory, ref __result);
		}
	}
}

[HarmonyPatch(typeof(ShieldGenerator), "OnAddFuel")]
internal static class Patch_ShieldGenerator_OnAddFuel
{
	private static void Prefix(ShieldGenerator __instance, Humanoid user, bool __runOriginal)
	{
		if (!__runOriginal || !StationFeed.Enabled || (object)user != Player.m_localPlayer || __instance.m_fuelItems == null)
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
