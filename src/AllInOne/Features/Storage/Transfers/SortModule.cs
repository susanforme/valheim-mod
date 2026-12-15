// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using System;
using System.Collections.Generic;
using AllInOne.Logistics;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using AllInOne;

namespace AllInOne.Storage;

public static class SortModule
{
	// The standalone package sorts newer or modded types by their own numeric values.
	private static readonly int[] TypeToCategory =
	{
		0, 2, 4, 7, 7, 8, 10, 10, 0, 6,
		0, 10, 10, 1, 7, 7, 0, 10, 9, 7,
		7, 3, 7, 5
	};

	private static bool ShouldSortItem(ItemDrop.ItemData item, UserConfig playerConfig, int inventoryHeight, int inventoryWidth, bool includeHotbar)
	{
		return !item.m_equipped && !item.m_shared.m_questItem && !playerConfig.IsItemNameFavorited(item.m_shared) && ShouldSortSlot(item.m_gridPos, playerConfig, inventoryHeight, inventoryWidth, includeHotbar);
	}

	private static bool ShouldSortSlot(Vector2i slot, UserConfig playerConfig, int playerInventoryHeight, int playerInventoryWidth, bool includeHotbar)
	{
		return (slot.y > 0 || includeHotbar) && !playerConfig.IsSlotFavorited(slot) && !CompatibilitySupport.IsEquipOrQuickSlot(playerInventoryHeight, playerInventoryWidth, slot);
	}

	public static void DoSort(Player player)
	{
		Container currentContainer = InventoryGui.instance.m_currentContainer;
		UserConfig playerConfig = UserConfig.GetPlayerConfig(player.GetPlayerID());
		if (currentContainer != null)
		{
			switch (StorageSettings.SortConfig.SortHotkeyBehaviorWhenContainerOpen.Value)
			{
			case StorageSettings.SortBehavior.OnlySortContainer:
				SortContainer(InventoryGui.instance.m_currentContainer);
				break;
			case StorageSettings.SortBehavior.SortBoth:
				SortContainer(InventoryGui.instance.m_currentContainer);
				SortPlayerInv(player.GetInventory(), playerConfig);
				break;
			}
		}
		else
		{
			SortPlayerInv(player.GetInventory(), playerConfig);
		}
	}

	public static IComparable SortByGetter(ItemDrop.ItemData item)
	{
		switch (StorageSettings.SortConfig.SortCriteria.Value)
		{
		case StorageSettings.SortCriteriaEnum.TranslatedName:
			return Loc.GameText(item.m_shared.m_name);
		case StorageSettings.SortCriteriaEnum.Value:
			return item.m_shared.m_value;
		case StorageSettings.SortCriteriaEnum.Weight:
			return item.GetNonStackedWeight();
		case StorageSettings.SortCriteriaEnum.Type:
		{
			int itemType = (int)item.m_shared.m_itemType;
			if (itemType < 0 || itemType >= TypeToCategory.Length)
			{
				return itemType;
			}
			return TypeToCategory[itemType];
		}
		default:
			return item.m_shared.m_name;
		}
	}

	public static int SortCompare(ItemDrop.ItemData a, ItemDrop.ItemData b)
	{
		int num = SortByGetter(a).CompareTo(SortByGetter(b));
		if (!StorageSettings.SortConfig.SortInAscendingOrder.Value)
		{
			num *= -1;
		}
		if (num == 0)
		{
			num = a.m_shared.m_name.CompareTo(b.m_shared.m_name);
		}
		if (num == 0)
		{
			num = -a.m_quality.CompareTo(b.m_quality);
		}
		if (num == 0)
		{
			num = -a.m_stack.CompareTo(b.m_stack);
		}
		return num;
	}

	public static void SortContainer(Container container)
	{
		if (!StorageTransfers.CanAccess(container, Player.m_localPlayer)) return;
		if (container.m_nview.IsOwner())
		{
			SortInternal(container.m_inventory);
		}
		else
		{
			container.m_nview.InvokeRPC(NetworkProtocol.StackSort, NetworkProtocol.CreatePacket());
		}
	}

	public static void SortPlayerInv(Inventory inventory, UserConfig playerConfig)
	{
		SortInternal(inventory, playerConfig);
	}

	internal static int SortInternal(Inventory inventory, UserConfig playerConfig = null, bool protectBar = false)
	{
		if (!Settings.Ready || playerConfig != null && (MultiUser.Client.ChestTransfers.Busy ||
			StorageTransfers.WaitingForOwner || InventoryGui.instance && (InventoryGui.instance.m_dragItem != null ||
			InventoryGui.instance.m_splitDialog.IsActive))) return -1;
		bool includeHotbar = playerConfig == null || (!protectBar && !NearbyStorageWindow.IsOpen &&
			StorageSettings.GeneralConfig.OverrideHotkeyBarBehavior.Value != StorageSettings.OverrideHotkeyBarBehavior.NeverAffectHotkeyBar &&
			StorageSettings.SortConfig.SortIncludesHotkeyBar.Value);
		var slots = GetAllowedSlots(inventory, includeHotbar, playerConfig);
		var items = playerConfig == null ? new List<ItemDrop.ItemData>(inventory.m_inventory) :
			inventory.m_inventory.Where(item => ShouldSortItem(item, playerConfig, inventory.GetHeight(), inventory.GetWidth(), includeHotbar)).ToList();
		if (slots.Count < items.Count) return -1;
		var before = items.Select(item => (item, item.m_gridPos, item.m_stack)).ToArray();
		if (StorageSettings.SortConfig.SortMergesStacks.Value) MergeStacks(items, inventory);
		items.Sort(SortCompare);
		for (int i = 0; i < items.Count; i++) items[i].m_gridPos = slots[i];
		int moved = before.Count(old => old.item.m_gridPos != old.m_gridPos || old.item.m_stack != old.m_stack);
		if (moved > 0) inventory.Changed();
		return moved;
	}

	private static List<Vector2i> GetAllowedSlots(Inventory inventory, bool includeHotbar, UserConfig playerConfig)
	{
		int width = inventory.GetWidth(), height = inventory.GetHeight();
		int firstRow = includeHotbar ? 0 : 1;
		// Keep sorted bag items visible below the hotbar, even when pickups fill from the bottom.
		bool bottomUp = playerConfig == null && !StorageSettings.GeneralConfig.UseTopDownLogicForEverything.Value;
		var slots = new List<Vector2i>();
		var reserved = new HashSet<Vector2i>();
		if (playerConfig != null)
		{
			foreach (ItemDrop.ItemData item in inventory.m_inventory)
			{
				if (item.m_equipped || item.m_shared.m_questItem || playerConfig.IsItemNameOrSlotFavorited(item))
				{
					reserved.Add(item.m_gridPos);
				}
			}
		}
		for (int y = bottomUp ? height - 1 : firstRow; y >= firstRow && y < height; y += bottomUp ? -1 : 1)
		{
			for (int x = 0; x < width; x++)
			{
				var slot = new Vector2i(x, y);
				if (playerConfig != null && (reserved.Contains(slot) ||
					StorageSettings.SortConfig.SortLeavesEmptyFavoritedSlotsEmpty.Value && playerConfig.IsSlotFavorited(slot) ||
					CompatibilitySupport.IsEquipOrQuickSlot(height, width, slot))) continue;
				slots.Add(slot);
			}
		}
		return slots;
	}

	internal static void MergeStacks(List<ItemDrop.ItemData> toMerge, Inventory inventory)
	{
		List<List<ItemDrop.ItemData>> list = (from itm in toMerge
			where itm.m_stack < itm.m_shared.m_maxStackSize && (itm.m_customData == null || itm.m_customData.Count == 0)
			group itm by new
			{
				itm.m_shared.m_name,
				itm.m_shared.m_maxStackSize,
				itm.m_dropPrefab,
				itm.m_quality,
				itm.m_variant,
				itm.m_worldLevel,
				itm.m_cheated,
				itm.m_crafterID,
				crafterName = itm.m_crafterID == 0 ? null : itm.m_crafterName,
				itm.m_durability
			} into grouping
			select grouping.ToList()).ToList();
		foreach (List<ItemDrop.ItemData> item in list)
		{
			if (item.Count <= 1)
			{
				continue;
			}
			int num = 0;
			foreach (ItemDrop.ItemData item2 in item)
			{
				num += item2.m_stack;
			}
			int maxStackSize = item.First().m_shared.m_maxStackSize;
			int num2 = num;
			foreach (ItemDrop.ItemData item3 in item)
			{
				if (num2 <= 0)
				{
					item3.m_stack = 0;
					inventory.m_inventory.Remove(item3);
					toMerge.Remove(item3);
				}
				else
				{
					item3.m_stack = Math.Min(maxStackSize, num2);
					num2 -= item3.m_stack;
				}
			}
		}
	}
}

[HarmonyPatch(typeof(Container))]
public static class ContainerPatch
{
	[HarmonyPatch("Awake")]
	[HarmonyPostfix]
	public static void ContainerAwakePatch(Container __instance)
	{
		if (!__instance.m_nview)
		{
			__instance.m_nview = (__instance.m_rootObjectOverride ? __instance.m_rootObjectOverride.GetComponent<ZNetView>() : __instance.GetComponent<ZNetView>());
		}
		if ((bool)__instance.m_nview)
		{
			var view = __instance.m_nview;
			view.Unregister(NetworkProtocol.StackSort);
			view.Register<ZPackage>(NetworkProtocol.StackSort, (sender, packet) =>
			{
				if (!AllInOne.Settings.Ready || !__instance || !view.IsValid() || !view.IsOwner() ||
					packet == null || packet.Size() != sizeof(int) || !NetworkProtocol.TryReadHeader(packet)) return;
				foreach (var player in Player.GetAllPlayers())
				{
					if (!player || player.IsDead() || !player.m_nview || !player.m_nview.IsValid() ||
						player.m_nview.GetZDO().GetOwner() != sender) continue;
					if (!WorldAccess.Within(player.transform.position, __instance.transform.position,
						player.m_maxInteractDistance + 1f + Mathf.Max(0f, __instance.m_hoverOffset)) ||
						!ContainerScanner.CanAccess(__instance, player.GetPlayerID())) return;
					ResourceTurn.Manual(__instance);
					SortModule.SortInternal(__instance.m_inventory);
					return;
				}
			});
		}
	}
}
