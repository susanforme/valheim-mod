using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

internal static class ComfyQuickSlotsCompat
{
	[HarmonyPatch(typeof(Player), "Load")]
	private static class Player_Load_ImportComfyQuickSlotsSnapshot
	{
		[HarmonyPriority(0)]
		private static void Postfix(Player __instance)
		{
			if (!(__instance == null) && ((bool)FejdStartup.instance || Slots.IsValidPlayer(__instance)))
			{
				ImportSnapshot(__instance);
			}
		}
	}

	private const string SnapshotKey = AllInOne.SaveKeys.LegacyComfyQuickSlotsInventory;

	private const int Width = 8;

	private const int Height = 5;

	private const int SpecialRow = 4;

	private static string GetPreferredSlot(ItemDrop.ItemData item)
	{
		if (item == null || item.m_gridPos.y != 4)
		{
			return null;
		}
		int x = item.m_gridPos.x;
		string result = x switch
		{
			0 => "Helmet",
			1 => "Chest",
			2 => "Legs",
			3 => "Shoulder",
			4 => "Utility",
			5 => "Quick1",
			6 => "Quick2",
			7 => "Quick3",
			_ => null,
		};
		return result;
	}

	private static bool TryGetSnapshot(Player player, out string data)
	{
		data = null;
		if (player == null)
		{
			return false;
		}
		if (player.m_customData.TryGetValue(AllInOne.SaveKeys.LegacyComfyQuickSlotsInventory, out data) && !string.IsNullOrWhiteSpace(data))
		{
			return true;
		}
		return player.m_knownTexts.TryGetValue(AllInOne.SaveKeys.LegacyComfyQuickSlotsInventory, out data) && !string.IsNullOrWhiteSpace(data);
	}

	private static void ImportSnapshot(Player player)
	{
		if (!TryGetSnapshot(player, out var data))
		{
			return;
		}
		try
		{
			ZPackage header = new ZPackage(data);
			int num = InventorySerialization.ReadItemCount(header);
			Inventory inventory = new Inventory(AllInOne.SaveKeys.LegacyComfyQuickSlotsInventory, null, 8, 5);
			InventorySerialization.Load(inventory, new ZPackage(data));
			List<ItemDrop.ItemData> list = (from item in inventory.GetAllItemsInGridOrder()
				where item != null
				select item).ToList();
			bool allRepresented;
			int num2 = InventoryMigration.ImportMissingItemsToDeferred(player, list, "ComfyQuickSlots snapshot", GetPreferredSlot, (ItemDrop.ItemData item) => item.m_equipped, out allRepresented);
			bool flag = list.Count == num;
			if (flag && allRepresented)
			{
				player.m_knownTexts.Remove(AllInOne.SaveKeys.LegacyComfyQuickSlotsInventory);
				player.m_customData.Remove(AllInOne.SaveKeys.LegacyComfyQuickSlotsInventory);
				SlotSettings.LogMessage($"ComfyQuickSlots snapshot was fully adopted by ExtraSlots ({list.Count} item(s), {num2} newly deferred) and removed from the character.");
			}
			else if (!flag)
			{
				SlotSettings.LogWarning($"ComfyQuickSlots snapshot materialized {list.Count}/{num} item(s). Source data will remain intact so unavailable-prefab items can be recovered later.");
			}
			else
			{
				SlotSettings.LogWarning("ComfyQuickSlots snapshot could not be fully adopted. Source data will remain intact for a later retry.");
			}
			if (num2 > 0)
			{
				ItemsSlotsValidation.ValidateItems();
				ItemsSlotsValidation.ValidateSlots();
			}
		}
		catch (Exception arg)
		{
			SlotSettings.LogWarning($"Failed to read ComfyQuickSlots snapshot. Source data will be left untouched:\n{arg}");
		}
	}
}
