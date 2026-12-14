// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using AllInOne;

namespace QuickStackStore;

internal class QuickStackModule
{
	private static bool ShouldQuickStackItem(ItemDrop.ItemData item, UserConfig playerConfig, int inventoryHeight, int inventoryWidth, bool includeHotbar)
	{
		return !item.m_equipped && !item.m_shared.m_questItem && item.m_shared.m_maxStackSize > 1 &&
			(item.m_gridPos.y > 0 || includeHotbar) && !playerConfig.IsItemNameOrSlotFavorited(item) &&
			!CompatibilitySupport.IsEquipOrQuickSlot(inventoryHeight, inventoryWidth, item.m_gridPos);
	}

	private static bool ShouldAreaQuickStack(Container currentContainer)
	{
		return QSSConfig.QuickStackConfig.QuickStackToNearbyRange.Value > 0f && (currentContainer == null || QSSConfig.QuickStackConfig.QuickStackHotkeyBehaviorWhenContainerOpen.Value != QSSConfig.QuickStackBehavior.QuickStackOnlyToCurrentContainer) && CompatibilitySupport.AllowAreaStackingRestocking();
	}

	internal static void DoQuickStack(Player player, bool onlyQuickStackToCurrentContainer = false, Container currentContainerOverride = null, bool resumed = false)
	{
		if (!AllInOne.Settings.Ready || !player || player.IsTeleporting() || !InventoryGui.instance || !InventoryGui.instance.m_container)
		{
			return;
		}
		if (!resumed && !onlyQuickStackToCurrentContainer && ShouldAreaQuickStack(InventoryGui.instance.m_currentContainer) &&
			AreaStackRestockHelper.WaitForOwner(player, QSSConfig.QuickStackConfig.QuickStackToNearbyRange.Value,
				() => DoQuickStack(player, resumed: true))) return;
		InventoryGui.instance.SetupDragItem((ItemDrop.ItemData)null, (Inventory)null, 0);
		UserConfig playerConfig = UserConfig.GetPlayerConfig(player.GetPlayerID());
		bool includeHotbar = QSSConfig.GeneralConfig.OverrideHotkeyBarBehavior.Value != QSSConfig.OverrideHotkeyBarBehavior.NeverAffectHotkeyBar && QSSConfig.QuickStackConfig.QuickStackIncludesHotkeyBar.Value;
		List<ItemDrop.ItemData> list = player.GetInventory().m_inventory.Where((ItemDrop.ItemData itm) => ShouldQuickStackItem(itm, playerConfig, player.GetInventory().GetHeight(), player.GetInventory().GetWidth(), includeHotbar)).ToList();
		if (list.Count == 0 && QSSConfig.QuickStackConfig.ShowQuickStackResultMessage.Value)
		{
			player.Message(MessageHud.MessageType.Center, LocalizationConfig.GetRelevantTranslation(LocalizationConfig.QuickStackResultMessageNothing, "QuickStackResultMessageNothing"), 0, (Sprite)null, false);
			return;
		}
		list.Sort((ItemDrop.ItemData a, ItemDrop.ItemData b) => -1 * Helper.CompareSlotOrder(a.m_gridPos, b.m_gridPos));
		List<ItemDrop.ItemData> list2 = null;
		if (QSSConfig.QuickStackConfig.QuickStackTrophiesIntoSameContainer.Value)
		{
			list2 = new List<ItemDrop.ItemData>();
			for (int num = list.Count - 1; num >= 0; num--)
			{
				ItemDrop.ItemData itemData = list[num];
				if (itemData.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy)
				{
					list.RemoveAt(num);
					list2.Insert(0, itemData);
				}
			}
		}
		int num2 = 0;
		Container container = (currentContainerOverride ? currentContainerOverride : InventoryGui.instance.m_currentContainer);
		if (AreaStackRestockHelper.CanAccess(container, player) && !AllInOne.Logistics.StoragePreferences.IsSkipped(container))
		{
			num2 = QuickStackIntoThisContainer(list2, list, player.GetInventory(), container);
		}
		if (onlyQuickStackToCurrentContainer || !ShouldAreaQuickStack(container))
		{
			ReportQuickStackResult(player, num2);
			return;
		}
		List<Container> list3 = ContainerFinder.FindContainersInRange(player.transform.position, QSSConfig.QuickStackConfig.QuickStackToNearbyRange.Value);
		var stopwatch = Helper.Logging(QSSConfig.DebugSeverity.AlsoSpeedTests) ? Stopwatch.StartNew() : null;
		if (list3.Count > 0)
		{
			num2 += QuickStackIntoMultipleContainers(list2, list, player, list3);
		}
		if (stopwatch != null) Helper.Log($"Quick stacking time: {stopwatch.Elapsed}", QSSConfig.DebugSeverity.AlsoSpeedTests);
		ReportQuickStackResult(player, num2);
	}

	private static int QuickStackIntoThisContainer(List<ItemDrop.ItemData> trophies, List<ItemDrop.ItemData> nonTrophies, Inventory playerInventory, Container box, bool callPlayerInvChanged = true)
	{
		var container = box.m_inventory;
		var record = box.m_nview.GetZDO();
		int num = 0;
		bool trace = Helper.Logging(QSSConfig.DebugSeverity.Everything);
		if (trace) Helper.Log($"Starting quick stack: inventory count: {playerInventory.m_inventory.Count}, container count: {container.m_inventory.Count}", QSSConfig.DebugSeverity.Everything);
		if (QSSConfig.QuickStackConfig.QuickStackTrophiesIntoSameContainer.Value && trophies != null && trophies.Count > 0)
		{
			for (int num2 = container.m_inventory.Count - 1; num2 >= 0; num2--)
			{
				ItemDrop.ItemData itemData = container.m_inventory[num2];
				if (itemData.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy)
				{
					for (int num3 = trophies.Count - 1; num3 >= 0; num3--)
					{
						ItemDrop.ItemData item = trophies[num3];
						if (AllInOne.Logistics.GroundStorage.Allows(record, item) && container.AddItem(item))
						{
							playerInventory.RemoveItem(item);
							trophies.RemoveAt(num3);
							num++;
						}
					}
					break;
				}
			}
		}
		if (nonTrophies != null && nonTrophies.Count > 0)
		{
			if (container.m_inventory.Count == 0)
			{
				if (CompatibilitySupport.TryGetRestrictedContainer(container.m_name, out var allowedItem))
				{
					num = GetQuickStackCountIntoThisContainer(nonTrophies, playerInventory, container, record, num, allowedItem, checkDropPrefabName: true);
				}
			}
			else
			{
				for (int num4 = container.m_inventory.Count - 1; num4 >= 0; num4--)
				{
					string name = container.m_inventory[num4].m_shared.m_name;
					num = GetQuickStackCountIntoThisContainer(nonTrophies, playerInventory, container, record, num, name, checkDropPrefabName: false);
				}
			}
		}
		if (num > 0) ResourceTurn.Manual(box);
		if (trace) Helper.Log($"Finished quick stack: Removed {num} stacks (remember that these merge with non full stacks in the container first). Inventory count: {playerInventory.m_inventory.Count}, container count: {container.m_inventory.Count}", QSSConfig.DebugSeverity.Everything);
		if (callPlayerInvChanged)
		{
			playerInventory.Changed(false, false);
		}
		return num;
	}

	private static int GetQuickStackCountIntoThisContainer(List<ItemDrop.ItemData> nonTrophies, Inventory playerInventory, Inventory container, ZDO record, int movedStackCount, string containerItemName, bool checkDropPrefabName)
	{
		for (int num = nonTrophies.Count - 1; num >= 0; num--)
		{
			ItemDrop.ItemData itemData = nonTrophies[num];
			bool flag = ((!checkDropPrefabName || !itemData.m_dropPrefab) ? (containerItemName == itemData.m_shared.m_name) : (containerItemName == itemData.m_dropPrefab.name));
			if (flag && AllInOne.Logistics.GroundStorage.Allows(record, itemData) && container.AddItem(itemData))
			{
				playerInventory.RemoveItem(itemData);
				nonTrophies.RemoveAt(num);
				movedStackCount++;
			}
		}
		return movedStackCount;
	}

	private static int QuickStackIntoMultipleContainers(List<ItemDrop.ItemData> trophies, List<ItemDrop.ItemData> nonTrophies, Player player, List<Container> containers)
	{
		return AreaStackRestockHelper.Visit(player, containers, box =>
			QuickStackIntoThisContainer(trophies, nonTrophies, player.GetInventory(), box, callPlayerInvChanged: false));
	}

	public static void ReportQuickStackResult(Player player, int movedCount)
	{
		if (QSSConfig.QuickStackConfig.ShowQuickStackResultMessage.Value)
		{
			player.Message(MessageHud.MessageType.Center, movedCount switch
			{
				0 => LocalizationConfig.GetRelevantTranslation(LocalizationConfig.QuickStackResultMessageNone, "QuickStackResultMessageNone"),
				1 => LocalizationConfig.GetRelevantTranslation(LocalizationConfig.QuickStackResultMessageOne, "QuickStackResultMessageOne"),
				_ => string.Format(LocalizationConfig.GetRelevantTranslation(LocalizationConfig.QuickStackResultMessageMore, "QuickStackResultMessageMore"), movedCount),
			}, 0, (Sprite)null, false);
		}
	}
}

[HarmonyPatch(typeof(Container))]
public static class StackAllPatch
{
	[HarmonyPatch("RPC_StackResponse")]
	[HarmonyPrefix]
	public static bool ContainerStackAllPatch(Container __instance, bool granted)
	{
		if (ChestHandoff.OnStackResponse(__instance, granted)) return false;
		if (!AllInOne.Settings.Ready || !QSSConfig.QuickStackConfig.ChangeHoldToStackFeatureToUseModdedQuickStackingLogic.Value)
		{
			return true;
		}
		if (!Player.m_localPlayer)
		{
			return false;
		}
		if (granted)
		{
			QuickStackModule.DoQuickStack(Player.m_localPlayer, onlyQuickStackToCurrentContainer: true, __instance);
		}
		else
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$msg_inuse", 0, (Sprite)null, false);
		}
		return false;
	}
}
