using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

internal static class InventorySlotsCompat
{
	[HarmonyPatch(typeof(Player), "Load")]
	private static class Player_Load_ImportInventorySlotsState
	{
		[HarmonyPriority(0)]
		private static void Postfix(Player __instance)
		{
			if (!(__instance == null) && ((bool)FejdStartup.instance || Slots.IsValidPlayer(__instance)))
			{
				if (ApplyCurrentInventoryMetadata(__instance))
				{
					PlayerInventoryOperations.ReconcileLoadedTopology();
				}
				ImportBackup(__instance);
			}
		}
	}

	private const string SlotIdKey = AllInOne.SaveKeys.LegacyInventorySlotsSlotId;

	private const string EquippedByKey = AllInOne.SaveKeys.LegacyInventorySlotsEquippedBy;

	private const string BackupKey = AllInOne.SaveKeys.LegacyInventorySlotsBackup;

	private const string BackupMigrationKey = AllInOne.SaveKeys.ExtraSlotsMigrationInventorySlotsBackup;

	internal static bool ApplyCurrentSlotMetadata(Player player, ItemDrop.ItemData item)
	{
		if (player == null || item == null || item.m_customData.ContainsKey(AllInOne.SaveKeys.ExtraSlotsEquippedSlot))
		{
			return false;
		}
		if (!item.m_customData.TryGetValue(AllInOne.SaveKeys.LegacyInventorySlotsSlotId, out var value) || string.IsNullOrWhiteSpace(value))
		{
			return false;
		}
		if (item.m_customData.TryGetValue(AllInOne.SaveKeys.LegacyInventorySlotsEquippedBy, out var value2) && !string.IsNullOrEmpty(value2) && value2 != player.GetPlayerID().ToString())
		{
			return false;
		}
		string value3 = MapSlotId(value);
		if (string.IsNullOrEmpty(value3))
		{
			return false;
		}
		item.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedBy] = player.GetPlayerID().ToString();
		item.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedSlot] = value3;
		return true;
	}

	private static string MapSlotId(string sourceSlotId)
	{
		if (sourceSlotId.Equals("helmet", StringComparison.OrdinalIgnoreCase))
		{
			return "Helmet";
		}
		if (sourceSlotId.Equals("chest", StringComparison.OrdinalIgnoreCase))
		{
			return "Chest";
		}
		if (sourceSlotId.Equals("legs", StringComparison.OrdinalIgnoreCase))
		{
			return "Legs";
		}
		if (sourceSlotId.Equals("cape", StringComparison.OrdinalIgnoreCase))
		{
			return "Shoulder";
		}
		if (sourceSlotId.Equals("utility", StringComparison.OrdinalIgnoreCase))
		{
			return "Utility";
		}
		if (sourceSlotId.Equals("trinket", StringComparison.OrdinalIgnoreCase))
		{
			return "Trinket";
		}
		return API.FindSlot(sourceSlotId)?.ID;
	}

	private static bool TryGetYamlScalar(string yaml, string key, out string value)
	{
		value = null;
		if (string.IsNullOrWhiteSpace(yaml))
		{
			return false;
		}
		string text = key + ":";
		string[] array = yaml.Replace("\r", "").Split('\n');
		foreach (string text2 in array)
		{
			string text3 = text2.Trim();
			if (text3.StartsWith(text, StringComparison.Ordinal))
			{
				value = text3.Substring(text.Length).Trim();
				if (value.Length >= 2 && ((value[0] == '"' && value[value.Length - 1] == '"') || (value[0] == '\'' && value[value.Length - 1] == '\'')))
				{
					value = value.Substring(1, value.Length - 2);
				}
				return true;
			}
		}
		return false;
	}

	private static bool TryGetYamlInt(string yaml, string key, out int value)
	{
		value = 0;
		string value2;
		return TryGetYamlScalar(yaml, key, out value2) && int.TryParse(value2, out value);
	}

	private static bool ApplyCurrentInventoryMetadata(Player player)
	{
		if (player?.GetInventory()?.m_inventory == null)
		{
			return false;
		}
		bool flag = false;
		foreach (ItemDrop.ItemData item in player.GetInventory().m_inventory)
		{
			flag |= ApplyCurrentSlotMetadata(player, item);
		}
		return flag;
	}

	private static void ImportBackup(Player player)
	{
		if (player == null || !player.m_customData.TryGetValue(AllInOne.SaveKeys.LegacyInventorySlotsBackup, out var value) || string.IsNullOrWhiteSpace(value))
		{
			return;
		}
		string text = $"{value.Length}:{value.GetStableHashCode()}";
		if (player.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsMigrationInventorySlotsBackup, out var value2) && value2 == text)
		{
			return;
		}
		if (!TryGetYamlInt(value, "version", out var value3) || value3 != 1 || !TryGetYamlInt(value, "nrOfItems", out var value4) || !TryGetYamlInt(value, "width", out var value5) || !TryGetYamlInt(value, "height", out var value6) || !TryGetYamlScalar(value, "inventoryBase64", out var value7))
		{
			SlotSettings.LogWarning("InventorySlots backup metadata could not be parsed. Source data will be left untouched.");
		}
		else
		{
			if (!InventoryMigration.TryLoadInventoryPackage(value7, AllInOne.SaveKeys.LegacyInventorySlotsBackup, value5, value6, out var inventory))
			{
				return;
			}
			List<ItemDrop.ItemData> list = (from item in inventory.GetAllItemsInGridOrder()
				where item != null
				select item).ToList();
			foreach (ItemDrop.ItemData item in list)
			{
				ApplyCurrentSlotMetadata(player, item);
			}
			bool allRepresented;
			int num = InventoryMigration.ImportMissingItemsToDeferred(player, list, "InventorySlots backup", (ItemDrop.ItemData item) => item.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsEquippedSlot, out var value8) ? value8 : null, (ItemDrop.ItemData item) => item.m_equipped, out allRepresented);
			if (list.Count == value4 && allRepresented)
			{
				player.m_customData[AllInOne.SaveKeys.ExtraSlotsMigrationInventorySlotsBackup] = text;
			}
			else if (list.Count != value4)
			{
				SlotSettings.LogWarning($"InventorySlots backup materialized {list.Count}/{value4} item(s). Source will remain eligible for retry so unavailable-prefab items are not forgotten.");
			}
			else
			{
				SlotSettings.LogWarning("InventorySlots backup could not be fully adopted. Source will remain eligible for retry.");
			}
			if (num > 0)
			{
				ItemsSlotsValidation.ValidateItems();
				ItemsSlotsValidation.ValidateSlots();
			}
		}
	}
}
