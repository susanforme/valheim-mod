using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System.Linq;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

internal static class DebugLogging
{
	[HarmonyPatch(typeof(Player), "CreateTombStone")]
	internal static class Player_CreateTombstone_LoggingItems
	{
		[HarmonyPriority(800)]
		private static void Prefix(Player __instance)
		{
			if (IsDebugEnabled && Slots.IsValidPlayer(__instance))
			{
				SlotSettings.LogDebug("Player.CreateTombStone:Prefix Player Item List:");
				__instance.GetInventory().LogInventory();
			}
		}

		[HarmonyPriority(0)]
		private static void Finalizer(Player __instance)
		{
			if (IsDebugEnabled && Slots.IsValidPlayer(__instance))
			{
				SlotSettings.LogDebug("Player.CreateTombStone:Finalizer Player Item List:");
				__instance.GetInventory().LogInventory();
			}
		}
	}

	[HarmonyPatch(typeof(Inventory), "MoveInventoryToGrave")]
	internal static class Inventory_MoveInventoryToGrave_LoggingItems
	{
		[HarmonyPriority(800)]
		private static void Prefix(Inventory __instance, Inventory original)
		{
			if (IsDebugEnabled)
			{
				SlotSettings.LogDebug("Inventory.MoveInventoryToGrave:Prefix");
				SlotSettings.LogDebug("From inventory " + GetInventoryState(original));
				original.LogInventory();
				SlotSettings.LogDebug("To inventory " + GetInventoryState(__instance));
				__instance.LogInventory();
			}
		}

		[HarmonyPriority(0)]
		private static void Finalizer(Inventory __instance, Inventory original)
		{
			if (IsDebugEnabled)
			{
				SlotSettings.LogDebug("Inventory.MoveInventoryToGrave:Finalizer");
				SlotSettings.LogDebug("From inventory " + GetInventoryState(original));
				original.LogInventory();
				SlotSettings.LogDebug("To inventory " + GetInventoryState(__instance));
				__instance.LogInventory();
			}
		}
	}

	internal static bool IsDebugEnabled => SlotSettings.loggingEnabled.Value && SlotSettings.loggingDebugEnabled.Value;

	internal static void LogItem(ItemDrop.ItemData item)
	{
		if (!IsDebugEnabled)
		{
			return;
		}
		if (item == null)
		{
			SlotSettings.LogDebug("<null item>");
			return;
		}
		string text = item.m_shared?.m_name ?? item.m_dropPrefab?.name ?? "<unmaterialized item>";
		var itemSlot = item.m_shared == null ? null : Slots.GetItemSlot(item);
		var text2 = itemSlot == null ? "" : $"slot: {itemSlot} {itemSlot.GridPosition}";
		SlotSettings.LogDebug(string.Format("{0} {1} stack:{2} {3}", new object[4] { text, item.m_gridPos, item.m_stack, text2 }));
	}

	internal static string GetInventoryState(Inventory inventory)
	{
		return (inventory == null) ? "<null inventory>" : string.Format("name:{0} temporary:{1} isPlayer:{2} size:{3}x{4} weight:{5} items:{6}", new object[7]
		{
			inventory.m_name,
			inventory.m_temoraryInventory,
			Player.m_localPlayer?.GetInventory() == inventory,
			inventory.m_width,
			inventory.m_height,
			inventory.m_totalWeight,
			inventory.m_inventory?.Count ?? 0
		});
	}

	internal static void LogInventory(this Inventory inventory)
	{
		if (!IsDebugEnabled || inventory?.m_inventory == null)
		{
			return;
		}
		foreach (ItemDrop.ItemData item in from item in inventory.m_inventory
			orderby item?.m_gridPos.y ?? int.MaxValue, item?.m_gridPos.x ?? int.MaxValue
			select item)
		{
			LogItem(item);
		}
	}
}
