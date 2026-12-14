using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

internal class EquipmentAndQuickSlotsCompat
{
	[HarmonyPatch(typeof(Player), "Load")]
	public static class Player_Load_MigrateEaQSData
	{
		[HarmonyPriority(0)]
		public static void Postfix(Player __instance)
		{
			if (__instance == null || (!FejdStartup.instance && !Slots.IsValidPlayer(__instance)))
			{
				return;
			}
			playerToLoad = __instance;
			try
			{
				if (ApplyCurrentInventoryMetadata(__instance))
				{
					PlayerInventoryOperations.ReconcileLoadedTopology();
				}
				if (HasLegacyData(__instance, AllInOne.SaveKeys.LegacyEquipmentSlotInventory) || HasLegacyData(__instance, AllInOne.SaveKeys.LegacyQuickSlotInventory))
				{
					Load();
				}
				ImportCurrentBackup(__instance);
			}
			finally
			{
				playerToLoad = null;
			}
		}
	}

	public const int QuickSlotCount = 3;

	public const int EquipSlotCount = 5;

	public static Inventory QuickSlotInventory = new Inventory(AllInOne.SaveKeys.LegacyQuickSlotInventory, null, 3, 1);

	public static Inventory EquipmentSlotInventory = new Inventory(AllInOne.SaveKeys.LegacyEquipmentSlotInventory, null, 5, 1);

	internal static Player playerToLoad;

	public const string Sentinel = "<|>";

	private const string EaQSPlayerKey = AllInOne.SaveKeys.LegacyEaQsPlayer;

	private const string EaQSSlotKey = AllInOne.SaveKeys.LegacyEaQsSlot;

	private const string EaQSBackupKey = AllInOne.SaveKeys.LegacyEaQsBackup;

	private const string EaQSBackupMigrationKey = AllInOne.SaveKeys.ExtraSlotsMigrationEaQSBackup;

	internal static bool ApplyCurrentSlotMetadata(Player player, ItemDrop.ItemData item)
	{
		if (player == null || item == null || item.m_customData.ContainsKey(AllInOne.SaveKeys.ExtraSlotsEquippedSlot))
		{
			return false;
		}
		if (!item.m_customData.TryGetValue(AllInOne.SaveKeys.LegacyEaQsSlot, out var value) || string.IsNullOrEmpty(value))
		{
			return false;
		}
		if (item.m_customData.TryGetValue(AllInOne.SaveKeys.LegacyEaQsPlayer, out var value2) && !string.IsNullOrEmpty(value2) && value2 != player.GetPlayerID().ToString())
		{
			return false;
		}
		string value3 = MapCurrentSlotId(value);
		if (string.IsNullOrEmpty(value3))
		{
			return false;
		}
		item.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedBy] = player.GetPlayerID().ToString();
		item.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedSlot] = value3;
		return true;
	}

	private static string MapCurrentSlotId(string eaqsSlotId)
	{
		if (string.IsNullOrEmpty(eaqsSlotId))
		{
			return null;
		}
		if (eaqsSlotId.Equals("Helmet", StringComparison.OrdinalIgnoreCase))
		{
			return "Helmet";
		}
		if (eaqsSlotId.Equals("Chest", StringComparison.OrdinalIgnoreCase))
		{
			return "Chest";
		}
		if (eaqsSlotId.Equals("Legs", StringComparison.OrdinalIgnoreCase))
		{
			return "Legs";
		}
		if (eaqsSlotId.Equals("Shoulder", StringComparison.OrdinalIgnoreCase))
		{
			return "Shoulder";
		}
		if (eaqsSlotId.Equals("Utility", StringComparison.OrdinalIgnoreCase))
		{
			return "Utility";
		}
		if (eaqsSlotId.Equals("Trinket", StringComparison.OrdinalIgnoreCase))
		{
			return "Trinket";
		}
		if (eaqsSlotId.Equals("Utility2", StringComparison.OrdinalIgnoreCase))
		{
			return "ExtraUtility1";
		}
		if (eaqsSlotId.Equals("Utility3", StringComparison.OrdinalIgnoreCase))
		{
			return "ExtraUtility2";
		}
		for (int i = 1; i <= 6; i++)
		{
			if (eaqsSlotId.Equals($"Quick{i}", StringComparison.OrdinalIgnoreCase))
			{
				return string.Format("{0}{1}", "Quick", i);
			}
		}
		return API.FindSlot(eaqsSlotId)?.ID;
	}

	private static string GetLegacyPreferredSlot(string inventoryName, ItemDrop.ItemData item)
	{
		int num = item?.m_gridPos.x ?? (-1);
		if (inventoryName == AllInOne.SaveKeys.LegacyQuickSlotInventory && num >= 0 && num < 3)
		{
			return string.Format("{0}{1}", "Quick", num + 1);
		}
		if (inventoryName != AllInOne.SaveKeys.LegacyEquipmentSlotInventory)
		{
			return null;
		}
		string result = num switch
		{
			0 => "Helmet",
			1 => "Chest",
			2 => "Legs",
			3 => "Shoulder",
			4 => "Utility",
			_ => null,
		};
		return result;
	}

	private static void ApplyPreferredSlotMetadata(Player player, ItemDrop.ItemData item, string slotId)
	{
		if (!(player == null) && item != null && !string.IsNullOrEmpty(slotId))
		{
			item.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedBy] = player.GetPlayerID().ToString();
			item.m_customData[AllInOne.SaveKeys.ExtraSlotsEquippedSlot] = slotId;
		}
	}

	public static void Load()
	{
		if (!(playerToLoad == null))
		{
			MigrateLegacyInventory(AllInOne.SaveKeys.LegacyEquipmentSlotInventory, 5, equipItems: true);
			MigrateLegacyInventory(AllInOne.SaveKeys.LegacyQuickSlotInventory, 3, equipItems: false);
		}
	}

	private static bool MigrateLegacyInventory(string key, int slotCount, bool equipItems)
	{
		if (!LoadValue(playerToLoad, key, out var value) || string.IsNullOrEmpty(value))
		{
			return true;
		}
		Inventory inventory = new Inventory(key, null, slotCount, 1);
		int num;
		try
		{
			ZPackage header = new ZPackage(value);
			num = InventorySerialization.ReadItemCount(header);
			InventorySerialization.Load(inventory, new ZPackage(value));
		}
		catch (Exception arg)
		{
			SlotSettings.LogWarning($"Failed to parse legacy EaQS {key}. Source data will be left untouched:\n{arg}");
			return false;
		}
		List<ItemDrop.ItemData> list = (from item in inventory.GetAllItemsInGridOrder()
			where item != null
			select item).ToList();
		if (Player.m_localPlayer == null)
		{
			foreach (ItemDrop.ItemData item in list)
			{
				ItemDrop.ItemData itemData = item.Clone();
				bool flag = equipItems || item.m_equipped;
				itemData.m_equipped = false;
				string legacyPreferredSlot = GetLegacyPreferredSlot(key, item);
				ApplyPreferredSlotMetadata(playerToLoad, itemData, legacyPreferredSlot);
				if (PlayerInventoryOperations.TryInsertDetachedToBestAvailable(itemData, legacyPreferredSlot, flag, out var placedItem, out var fullyInserted, out var _) && fullyInserted && flag && placedItem != null && placedItem.IsEquipable())
				{
					playerToLoad.EquipItem(placedItem, triggerEquipEffects: false);
				}
			}
			ItemsSlotsValidation.ValidateItems();
			ItemsSlotsValidation.ValidateSlots();
			return false;
		}
		if (list.Count != num)
		{
			SlotSettings.LogWarning($"Legacy EaQS {key} materialized {list.Count}/{num} item(s). Source data will remain intact so unavailable-prefab items can be recovered later.");
			return false;
		}
		int num2 = 0;
		bool flag2 = true;
		foreach (ItemDrop.ItemData item2 in list)
		{
			string legacyPreferredSlot2 = GetLegacyPreferredSlot(key, item2);
			bool restoreEquipped = equipItems || item2.m_equipped;
			if (!DeferredInventory.EnqueueDetached(playerToLoad, item2, legacyPreferredSlot2, restoreEquipped, "legacy EaQS " + key))
			{
				flag2 = false;
				break;
			}
			num2++;
		}
		if (flag2)
		{
			RemoveLegacyKey(playerToLoad, key);
			SlotSettings.LogMessage($"Legacy EaQS {key} was fully adopted by ExtraSlots ({list.Count} authoritative item(s) deferred for placement).");
		}
		else
		{
			SlotSettings.LogWarning($"Legacy EaQS {key} could not be fully adopted after {num2}/{list.Count} item(s). Source data will remain intact for a later retry.");
		}
		if (num2 > 0)
		{
			ItemsSlotsValidation.ValidateItems();
			ItemsSlotsValidation.ValidateSlots();
		}
		return flag2;
	}

	private static bool LoadValue(Player player, string key, out string value)
	{
		if (player.m_customData.TryGetValue(key, out value))
		{
			return true;
		}
		if (player.m_knownTexts.TryGetValue(key, out value))
		{
			return true;
		}
		return player.m_knownTexts.TryGetValue("<|>" + key, out value);
	}

	private static bool HasLegacyData(Player player, string key)
	{
		return player.m_customData.ContainsKey(key) || player.m_knownTexts.ContainsKey(key) || player.m_knownTexts.ContainsKey("<|>" + key);
	}

	private static void RemoveLegacyKey(Player player, string key)
	{
		player.m_customData.Remove(key);
		player.m_knownTexts.Remove(key);
		player.m_knownTexts.Remove("<|>" + key);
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

	private static void ImportCurrentBackup(Player player)
	{
		if (player == null || !player.m_customData.TryGetValue(AllInOne.SaveKeys.LegacyEaQsBackup, out var value) || string.IsNullOrWhiteSpace(value))
		{
			return;
		}
		string text = $"{value.Length}:{value.GetStableHashCode()}";
		if (player.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsMigrationEaQSBackup, out var value2) && value2 == text)
		{
			return;
		}
		try
		{
			ZPackage zPackage = new ZPackage(value);
			int num = zPackage.ReadInt();
			if (num != 1)
			{
				SlotSettings.LogWarning($"Unsupported EaQS backup envelope version {num}. Backup will be left untouched.");
				return;
			}
			string text2 = zPackage.ReadString();
			string text3 = zPackage.ReadString();
			int num2 = zPackage.ReadInt();
			int w = zPackage.ReadInt();
			int h = zPackage.ReadInt();
			zPackage.ReadInt();
			ZPackage package = zPackage.ReadCompressedPackage();
			Inventory inventory = new Inventory(AllInOne.SaveKeys.LegacyEaQsBackup, null, w, h);
			InventorySerialization.Load(inventory, package);
			List<ItemDrop.ItemData> list = (from item in inventory.GetAllItemsInGridOrder()
				where item != null
				select item).ToList();
			foreach (ItemDrop.ItemData item in list)
			{
				ApplyCurrentSlotMetadata(player, item);
			}
			bool allRepresented;
			int num3 = InventoryMigration.ImportMissingItemsToDeferred(player, list, "EaQS 3.x backup (" + text2 + ", " + text3 + ")", (ItemDrop.ItemData item) => item.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsEquippedSlot, out var value3) ? value3 : null, (ItemDrop.ItemData item) => item.m_equipped, out allRepresented);
			if (list.Count == num2 && allRepresented)
			{
				player.m_customData[AllInOne.SaveKeys.ExtraSlotsMigrationEaQSBackup] = text;
			}
			else if (list.Count != num2)
			{
				SlotSettings.LogWarning($"EaQS backup materialized {list.Count}/{num2} item(s). Source will remain eligible for retry so unavailable-prefab items are not forgotten.");
			}
			else
			{
				SlotSettings.LogWarning("EaQS backup could not be fully adopted. Source will remain eligible for retry.");
			}
			if (num3 > 0)
			{
				ItemsSlotsValidation.ValidateItems();
				ItemsSlotsValidation.ValidateSlots();
			}
		}
		catch (Exception arg)
		{
			SlotSettings.LogWarning($"Failed to read EaQS 3.x backup. Source data will be left untouched:\n{arg}");
		}
	}
}
