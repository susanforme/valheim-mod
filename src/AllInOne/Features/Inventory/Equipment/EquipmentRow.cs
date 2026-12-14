// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class EquipmentRow
{
	private const float SettleSeconds = 3f;

	private static float _spawnTime = float.MaxValue;

	internal static void Reset() => _spawnTime = float.MaxValue;

	private static bool Enabled => AllInOnePlugin.EquipmentRowEnabled?.Value == true;

	internal static InventoryLayout Layout(Inventory inventory)
	{
		int quick = AllInOnePlugin.QuickSlotsEnabled?.Value == true ? AllInOnePlugin.QuickSlotRowFromBottom.Value : 0;
		return new InventoryLayout(InvUtil.GridRows(inventory), quick,
			Enabled ? AllInOnePlugin.EquipmentRowFromBottom.Value : 0,
			Enabled ? AllInOnePlugin.EquipmentRowCount.Value : 0);
	}

	internal static void MarkSpawned() => _spawnTime = Time.time;

	// Never displace dedicated slots, locked items or the native hotbar.
	private static bool CanMove(Inventory inventory, ItemDrop.ItemData item)
	{
		return Enabled && item != null && Time.time - _spawnTime >= SettleSeconds &&
			global::ExtraSlots.API.IsReady() && !ServerSync.ConfigSync.ProcessingServerUpdate &&
			inventory == Player.m_localPlayer?.GetInventory() && inventory != null &&
			item.m_gridPos.y > 0 && !SlotLock.IsLocked(inventory, item);
	}

	private static Vector2i FindFree(Inventory inventory, InventoryLayout layout, bool gear)
	{
		for (int i = 0; i < layout.Rows; i++)
		{
			int y = gear ? layout.Rows - 1 - i : i;
			if (gear ? !layout.IsEquipment(y) : layout.IsReserved(y)) continue;
			for (int x = 0; x < inventory.GetWidth(); x++)
			{
				var cell = new Vector2i(x, y);
				if (inventory.GetItemAt(x, y) == null && !SlotLock.IsLocked(cell)) return cell;
			}
		}
		return new Vector2i(-1, -1);
	}

	internal static Vector2i FindFreeNormal(Inventory inventory) => FindFree(inventory, Layout(inventory), false);

	internal static void PreferNormal(Inventory inventory, ref Vector2i result)
	{
		if (result.x < 0 || inventory != Player.m_localPlayer?.GetInventory() || !global::ExtraSlots.API.IsReady()) return;
		var layout = Layout(inventory);
		if (result.y >= layout.Rows || (!layout.IsReserved(result.y) && !SlotLock.IsLocked(result))) return;
		var cell = FindFree(inventory, layout, false);
		if (cell.x >= 0) result = cell;
	}

	internal static void Move(Inventory inventory, ItemDrop.ItemData item, bool equipped)
	{
		if (!CanMove(inventory, item)) return;
		// Keep the original cell available for the previous resident when
		// ExtraSlots swaps a manually equipped item into its dedicated slot.
		if (equipped && global::ExtraSlots.Slots.IsEquipmentSlotItem(item)) return;
		var layout = Layout(inventory);
		int y = item.m_gridPos.y;
		if (y >= layout.Rows || y == layout.QuickRow || layout.IsEquipment(y) == equipped) return;
		var cell = FindFree(inventory, layout, equipped);
		if (cell.x < 0) return;
		item.m_gridPos = cell;
		inventory.Changed();
	}
}

[HarmonyPatch(typeof(Player), "OnSpawned")]
internal static class Patch_Player_OnSpawned_EquipmentRow
{
	private static void Postfix(Player __instance)
	{
		if ((object)__instance == Player.m_localPlayer)
		{
			EquipmentRow.MarkSpawned();
		}
	}
}

[HarmonyPatch(typeof(Humanoid), "EquipItem")]
internal static class Patch_Humanoid_EquipItem
{
	private static void Postfix(Humanoid __instance, ItemDrop.ItemData item, bool __result)
	{
		if (__result && (object)__instance == Player.m_localPlayer)
		{
			EquipmentRow.Move(__instance.GetInventory(), item, true);
		}
	}
}

[HarmonyPatch(typeof(Humanoid), "UnequipItem")]
internal static class Patch_Humanoid_UnequipItem
{
	private static void Postfix(Humanoid __instance, ItemDrop.ItemData item)
	{
		if ((object)__instance == Player.m_localPlayer)
		{
			EquipmentRow.Move(__instance.GetInventory(), item, false);
		}
	}
}
