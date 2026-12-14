using SlotSettings = ExtraSlots.ExtraSlots;
using ExtraSlots;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.InventoryFeatures;

public static class InventoryBackup
{
	[Serializable]
	public class ExtraSlotsBackup
	{
		public string date;

		public string worldName;

		public int nrOfItems;

		public int width;

		public int height;

		public int extraRows;

		public string inventoryBase64;

		public int recoveryVersion;

		public int[] consumedRecordIndices;
	}

	[HarmonyPatch(typeof(Player), "Save")]
	public static class Player_Save_CheckRegularInventoryAndQuickSlots
	{
		[HarmonyPriority(0)]
		public static void Prefix(Player __instance)
		{
			if (!SlotSettings.backupEnabled.Value || __instance != Slots.CurrentPlayer || __instance.m_isLoading || recoveringPlayers.Contains(__instance))
			{
				return;
			}
			try
			{
				ExtraSlotsBackup extraSlotsBackup = GetExtraSlotsBackup(__instance.GetInventory());
				string value = JsonUtility.ToJson(extraSlotsBackup);
				__instance.m_customData[AllInOne.SaveKeys.ExtraSlotsInventoryBackup] = value;
			}
			catch (Exception arg)
			{
				SlotSettings.LogWarning($"ExtraSlots could not save a new backup snapshot. The previous snapshot is unchanged: {arg}");
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Load")]
	public static class Player_Load_TryLoadBackup
	{
		[HarmonyPriority(500)]
		public static void Postfix(Player __instance)
		{
			if (SlotSettings.backupEnabled.Value && PlayerCanRestoreBackup(__instance, out var extraSlotsBackup))
			{
				TryRestoreBackup(__instance, extraSlotsBackup);
			}
		}
	}

	public const string customKeyBackupID = AllInOne.SaveKeys.ExtraSlotsInventoryBackup;

	private const int RecoveryVersion = 2;

	private static readonly HashSet<Player> recoveringPlayers = new HashSet<Player>();

	internal static bool IsRecovering(Player player)
	{
		return player != null && recoveringPlayers.Contains(player);
	}

	private static ExtraSlotsBackup GetExtraSlotsBackup(Inventory inventory)
	{
		int inventoryWidth = Slots.InventoryWidth;
		int num = Slots.InventoryHeightFull - Slots.InventoryHeightPlayer;
		Inventory inventory2 = new Inventory(AllInOne.SaveKeys.ExtraSlotsInventoryBackup, null, inventoryWidth, num);
		foreach (ItemDrop.ItemData item in from item in inventory.GetAllItemsInGridOrder()
			where item.m_gridPos.y >= Slots.InventoryHeightPlayer
			select item)
		{
			ItemDrop.ItemData itemData = item.Clone();
			itemData.m_gridPos = new Vector2i(itemData.m_gridPos.x, itemData.m_gridPos.y - Slots.InventoryHeightPlayer);
			inventory2.m_inventory.Add(itemData);
		}
		ZPackage zPackage = new ZPackage();
		inventory2.Save(zPackage);
		ZPackage zPackage2 = new ZPackage();
		zPackage2.WriteCompressed(zPackage);
		ExtraSlotsBackup extraSlotsBackup = new ExtraSlotsBackup
		{
			date = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
			worldName = ZNet.instance?.GetWorldName(),
			nrOfItems = inventory2.NrOfItems(),
			width = inventoryWidth,
			height = num,
			extraRows = Slots.ExtraRowsPlayer,
			inventoryBase64 = zPackage2.GetBase64(),
			recoveryVersion = 2,
			consumedRecordIndices = Array.Empty<int>()
		};
		SlotSettings.LogMessage(string.Format("Extra slots backup saved {0}, world {1}, items {2}, size {3:f1} kb, compressed {4:f1} kb", new object[5]
		{
			extraSlotsBackup.date,
			extraSlotsBackup.worldName,
			extraSlotsBackup.nrOfItems,
			(float)zPackage.Size() / 1000f,
			(float)zPackage2.Size() / 1000f
		}));
		return extraSlotsBackup;
	}

	private static bool TryGetBackup(Player player, out ExtraSlotsBackup extraSlotsBackup)
	{
		extraSlotsBackup = null;
		if (!player.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsInventoryBackup, out var value))
		{
			return false;
		}
		try
		{
			extraSlotsBackup = JsonUtility.FromJson<ExtraSlotsBackup>(value);
		}
		catch (Exception arg)
		{
			SlotSettings.LogWarning($"Error while checking inventory backup:\n{arg}");
			return false;
		}
		if (extraSlotsBackup == null || extraSlotsBackup.recoveryVersion < 0 || extraSlotsBackup.recoveryVersion > 2 || string.IsNullOrEmpty(extraSlotsBackup.inventoryBase64))
		{
			SlotSettings.LogWarning("ExtraSlots cannot read the latest backup snapshot or its recovery metadata. Older backup packages will not be loaded.");
			return false;
		}
		if (extraSlotsBackup.recoveryVersion < 2)
		{
			extraSlotsBackup.consumedRecordIndices = Array.Empty<int>();
		}
		return true;
	}

	private static bool PlayerCanRestoreBackup(Player player, out ExtraSlotsBackup extraSlotsBackup)
	{
		extraSlotsBackup = null;
		if (SlotSettings.HasServerCharactersActive || ServerManagerCompat.IsAuthoritativeProfile || player == null || !player.m_customData.ContainsKey(AllInOne.SaveKeys.ExtraSlotsInventoryBackup))
		{
			return false;
		}
		return TryGetBackup(player, out extraSlotsBackup);
	}

	private static bool IsCharacterPreview()
	{
		return FejdStartup.instance != null && Player.m_localPlayer == null;
	}

	private static string GetSourceSlotId(ItemDrop.ItemData item)
	{
		if (item?.m_customData != null && item.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsEquippedSlot, out var value) && !string.IsNullOrEmpty(value))
		{
			return value;
		}
		return null;
	}

	private static string GetPersistedSlotId(ItemDrop.ItemData item)
	{
		if (item?.m_customData == null)
		{
			return null;
		}
		if (item.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsEquippedBy, out var value) && item.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsEquippedSlot, out var value2) && !string.IsNullOrEmpty(value2) && value == Slots.CurrentPlayerProfile?.GetPlayerID().ToString())
		{
			return value2;
		}
		return null;
	}

	private static bool SlotBackedRepresentationMatchesSource(ItemDrop.ItemData sourceItem, ItemDrop.ItemData playerItem, string deferredPreferredSlotId)
	{
		string sourceSlotId = GetSourceSlotId(sourceItem);
		if (string.IsNullOrEmpty(sourceSlotId))
		{
			return (playerItem != null) ? (!string.IsNullOrEmpty(GetPersistedSlotId(playerItem))) : (!string.IsNullOrEmpty(deferredPreferredSlotId));
		}
		if (playerItem != null)
		{
			return string.Equals(GetPersistedSlotId(playerItem), sourceSlotId, StringComparison.Ordinal);
		}
		return string.Equals(deferredPreferredSlotId, sourceSlotId, StringComparison.Ordinal);
	}

	private static int ProjectBackupToCharacterPreview(Player player, Inventory inventory, IReadOnlyList<ItemDrop.ItemData> backupItems)
	{
		if (player == null || inventory?.m_inventory == null || backupItems == null || !IsCharacterPreview())
		{
			return 0;
		}
		List<ItemDrop.ItemData> list = inventory.m_inventory.Where((ItemDrop.ItemData existing) => !string.IsNullOrEmpty(GetPersistedSlotId(existing))).ToList();
		List<ItemDrop.ItemData> list2 = new List<ItemDrop.ItemData>();
		int num = 0;
		foreach (ItemDrop.ItemData backupItem in backupItems)
		{
			if (backupItem == null)
			{
				continue;
			}
			string key = DeferredInventory.GetMigrationKey(backupItem);
			string storedKey = DeferredInventory.GetMigrationKey(InventorySerialization.GetSavedRepresentation(backupItem));
			int num2 = list.FindIndex((ItemDrop.ItemData existing) => (string.Equals(DeferredInventory.GetMigrationKey(existing), key, StringComparison.Ordinal) || string.Equals(DeferredInventory.GetMigrationKey(existing), storedKey, StringComparison.Ordinal)) && SlotBackedRepresentationMatchesSource(backupItem, existing, null));
			if (num2 >= 0)
			{
				list.RemoveAt(num2);
				continue;
			}
			ItemDrop.ItemData itemData = backupItem.Clone();
			bool equipped = itemData.m_equipped;
			itemData.m_equipped = false;
			Vector2i previewTarget = GetPreviewTarget(inventory, itemData, backupItem.m_gridPos);
			itemData.m_gridPos = previewTarget;
			inventory.m_inventory.Add(itemData);
			num++;
			if (equipped && itemData.IsEquipable())
			{
				list2.Add(itemData);
			}
		}
		if (num == 0)
		{
			return 0;
		}
		inventory.Changed();
		foreach (ItemDrop.ItemData item in list2)
		{
			try
			{
				if (!player.EquipItem(item, triggerEquipEffects: false))
				{
					item.m_equipped = false;
				}
			}
			catch (Exception arg)
			{
				item.m_equipped = false;
				SlotSettings.LogWarning(string.Format("Backup preview item {0} could not be equipped:\n{1}", item.m_shared?.m_name ?? item.m_dropPrefab?.name ?? "<unknown>", arg));
			}
		}
		return num;
	}

	private static Vector2i GetPreviewTarget(Inventory inventory, ItemDrop.ItemData item, Vector2i backupPosition)
	{
		Vector2i vector2i = new Vector2i(backupPosition.x, backupPosition.y + Slots.InventoryHeightPlayer);
		if (item.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsEquippedSlot, out var value))
		{
			Slots.Slot slot = API.FindSlot(value);
			if (slot != null)
			{
				vector2i = slot.GridPosition;
			}
		}
		EnsurePreviewCellExists(inventory, vector2i);
		if (inventory.GetItemAt(vector2i.x, vector2i.y) == null)
		{
			return vector2i;
		}
		for (int i = 0; i < inventory.m_height; i++)
		{
			for (int j = 0; j < inventory.m_width; j++)
			{
				if (inventory.GetItemAt(j, i) == null)
				{
					return new Vector2i(j, i);
				}
			}
		}
		int height = inventory.m_height;
		inventory.m_height++;
		return new Vector2i(0, height);
	}

	private static void EnsurePreviewCellExists(Inventory inventory, Vector2i target)
	{
		if (target.x >= 0 && target.x < inventory.m_width && target.y >= 0)
		{
			inventory.m_height = Math.Max(inventory.m_height, target.y + 1);
		}
	}

	private static List<InventorySerialization.RecoveryRecord> ReadRecoveryRecords(ExtraSlotsBackup backup)
	{
		try
		{
			return InventorySerialization.ReadRecoveryRecords(backup.inventoryBase64);
		}
		catch (Exception ex)
		{
			SlotSettings.LogWarning("ExtraSlots could not read the latest backup snapshot. It is retained until the next successful backup save; older snapshots will not be loaded: " + ex.Message);
			return null;
		}
	}

	private static HashSet<int> ReadConsumedRecordIndices(ExtraSlotsBackup backup, int recordCount)
	{
		HashSet<int> hashSet = new HashSet<int>();
		int[] array = backup.consumedRecordIndices ?? Array.Empty<int>();
		foreach (int num in array)
		{
			if (num < 0 || num >= recordCount || !hashSet.Add(num))
			{
				throw new InvalidDataException($"Invalid consumed backup record index {num} for {recordCount} records.");
			}
		}
		return hashSet;
	}

	private static ItemDrop.ItemData MaterializeBackupRecord(InventorySerialization.RecoveryRecord record)
	{
		if (!record.IsReadable)
		{
			return null;
		}
		try
		{
			ItemDrop.ItemData itemData = record.Materialize(AllInOne.SaveKeys.ExtraSlotsInventoryBackup);
			if (itemData != null)
			{
				return itemData;
			}
			SlotSettings.LogWarning("ExtraSlots backup record " + record.Description + " could not be materialized with its original stack. This record remains in the latest snapshot until the next successful backup save.");
		}
		catch (Exception arg)
		{
			SlotSettings.LogWarning($"ExtraSlots backup record {record.Description} failed to load. Other records in this snapshot can still recover: {arg}");
		}
		return null;
	}

	private static void TryRestoreBackup(Player player, ExtraSlotsBackup backup)
	{
		Inventory inventory = player.GetInventory();
		if (inventory == null || !recoveringPlayers.Add(player))
		{
			return;
		}
		try
		{
			bool flag = IsCharacterPreview();
			if (!flag)
			{
				backup.recoveryVersion = 2;
				if (backup.consumedRecordIndices == null)
				{
					backup.consumedRecordIndices = Array.Empty<int>();
				}
				player.m_customData[AllInOne.SaveKeys.ExtraSlotsInventoryBackup] = JsonUtility.ToJson(backup);
			}
			List<InventorySerialization.RecoveryRecord> list = ReadRecoveryRecords(backup);
			if (list == null)
			{
				return;
			}
			HashSet<int> consumed = ReadConsumedRecordIndices(backup, list.Count);
			if (flag)
			{
				List<ItemDrop.ItemData> backupItems = (from item in list.Where((InventorySerialization.RecoveryRecord record, int index) => !consumed.Contains(index)).Select(MaterializeBackupRecord)
					where item != null
					select item).ToList();
				int num = ProjectBackupToCharacterPreview(player, inventory, backupItems);
				SlotSettings.LogMessage($"Extra slots backup preview checked. Backup date {backup.date}, world {backup.worldName}, projected {num}");
				return;
			}
			InventoryMigration.RecoveryMatcher recoveryMatcher = new InventoryMigration.RecoveryMatcher(player);
			int num2 = 0;
			int num3 = 0;
			for (int num4 = 0; num4 < list.Count; num4++)
			{
				if (consumed.Contains(num4))
				{
					continue;
				}
				ItemDrop.ItemData itemData = MaterializeBackupRecord(list[num4]);
				if (itemData == null)
				{
					continue;
				}
				int num5;
				try
				{
					num5 = recoveryMatcher.Find(itemData, SlotBackedRepresentationMatchesSource);
				}
				catch (Exception arg)
				{
					SlotSettings.LogWarning($"ExtraSlots backup record {list[num4].Description} could not be matched and remains in the latest snapshot: {arg}");
					continue;
				}
				if (CommitRecoveredRecord(player, backup, num4, itemData, num5 >= 0))
				{
					consumed.Add(num4);
					if (num5 >= 0)
					{
						recoveryMatcher.Consume(num5);
						num3++;
					}
					else
					{
						num2++;
					}
				}
			}
			if (num2 > 0)
			{
				ItemsSlotsValidation.ValidateItems();
				ItemsSlotsValidation.ValidateSlots();
			}
			SlotSettings.LogMessage($"Extra slots latest backup recovery committed. Newly deferred {num2}, already present {num3}, remaining records {list.Count - consumed.Count}.");
		}
		catch (Exception arg2)
		{
			SlotSettings.LogWarning($"ExtraSlots latest backup recovery was interrupted. Committed records remain consumed; unresolved data stays in this snapshot until the next successful backup save: {arg2}");
		}
		finally
		{
			recoveringPlayers.Remove(player);
		}
	}

	private static bool CommitRecoveredRecord(Player player, ExtraSlotsBackup backup, int index, ItemDrop.ItemData item, bool alreadyPresent)
	{
		string value = player.m_customData[AllInOne.SaveKeys.ExtraSlotsInventoryBackup];
		int[] consumedRecordIndices = backup.consumedRecordIndices;
		string value2;
		bool flag = player.m_customData.TryGetValue(AllInOne.SaveKeys.ExtraSlotsDeferredInventory, out value2);
		DeferredInventory.DeferredEntry handle = null;
		try
		{
			int[] array = new int[((consumedRecordIndices != null) ? consumedRecordIndices.Length : 0) + 1];
			if (consumedRecordIndices != null)
			{
				Array.Copy(consumedRecordIndices, array, consumedRecordIndices.Length);
			}
			array[array.Length - 1] = index;
			backup.consumedRecordIndices = array;
			string value3 = JsonUtility.ToJson(backup);
			if (!alreadyPresent && !DeferredInventory.EnqueueDetached(player, item, out handle, GetSourceSlotId(item), item.m_equipped, "imported from ExtraSlots backup", pendingFinalization: true))
			{
				throw new InvalidOperationException("Deferred inventory did not accept the backup record.");
			}
			player.m_customData[AllInOne.SaveKeys.ExtraSlotsInventoryBackup] = value3;
			if (handle != null)
			{
				handle.PendingFinalization = false;
				DeferredInventory.InvalidateRestorationOpportunity();
			}
			return true;
		}
		catch (Exception arg)
		{
			backup.consumedRecordIndices = consumedRecordIndices;
			player.m_customData[AllInOne.SaveKeys.ExtraSlotsInventoryBackup] = value;
			if (!alreadyPresent)
			{
				if (flag)
				{
					player.m_customData[AllInOne.SaveKeys.ExtraSlotsDeferredInventory] = value2;
				}
				else
				{
					player.m_customData.Remove(AllInOne.SaveKeys.ExtraSlotsDeferredInventory);
				}
				DeferredInventory.EnsureLoaded(player);
			}
			SlotSettings.LogWarning(string.Format("ExtraSlots backup record {0} could not be committed and remains in the latest snapshot: {1}", item.m_dropPrefab?.name ?? "<unknown>", arg));
			return false;
		}
	}
}
